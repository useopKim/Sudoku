using System;
using System.Linq;
using NUnit.Framework;
using Sudoku.Core;
using Sudoku.Game;
using Sudoku.Services;

namespace Sudoku.Tests
{
    public class SessionTests
    {
        static GameSession New(int seed = 7, Difficulty d = Difficulty.Normal) =>
            new GameSession(SudokuGenerator.Generate(d, new DeterministicRng((ulong)seed)), "normal", new BalanceSettings(), 1);
        static int FirstEmpty(GameSession s) => Enumerable.Range(0, 81).First(i => s.Board.IsEmpty(i));

        [Test] public void WrongInput_CostsHeart_StaysOnBoard_UndoKeepsMistake()
        {
            var s = New(); int e = FirstEmpty(s); int wrong = s.Board.Solution[e] % 9 + 1;
            s.Input(e, wrong);
            Assert.AreEqual(1, s.Mistakes); Assert.IsTrue(s.Board.IsWrong(e));
            Assert.IsTrue(s.Undo()); Assert.IsTrue(s.Board.IsEmpty(e)); Assert.AreEqual(1, s.Mistakes);
        }

        [Test] public void ThreeMistakes_GameOver_ThenReviveOnce()
        {
            var s = New(3, Difficulty.Easy); int e = FirstEmpty(s); int w = s.Board.Solution[e] % 9 + 1;
            for (int k = 0; k < 3; k++) { s.Input(e, w); if (k < 2) s.Erase(e); }
            Assert.AreEqual(SessionState.GameOver, s.State);
            Assert.IsTrue(s.TryRevive()); Assert.AreEqual(SessionState.Playing, s.State); Assert.AreEqual(2, s.Mistakes);
            Assert.IsFalse(s.TryRevive());
        }

        [Test] public void CorrectInput_RemovesPeerNotes_UndoRestores()
        {
            var s = New(); int e = FirstEmpty(s); int sol = s.Board.Solution[e];
            int peer = Geo.Peers[e].First(p => s.Board.IsEmpty(p));
            s.NoteMode = true; s.Input(peer, sol); s.NoteMode = false;
            s.Input(e, sol);
            Assert.AreEqual(0, s.Board.Notes[peer] & Bits.Bit(sol));
            s.Undo();
            Assert.AreNotEqual(0, s.Board.Notes[peer] & Bits.Bit(sol));
        }

        [Test] public void Snapshot_RoundTrip()
        {
            var s = New(); int e = FirstEmpty(s); s.Input(e, s.Board.Solution[e]);
            var s2 = GameSession.FromSnapshot(s.ToSnapshot(), new BalanceSettings());
            Assert.AreEqual(s.Board.CurrentString(), s2.Board.CurrentString());
            Assert.AreEqual(s.Mistakes, s2.Mistakes);
        }

        [Test] public void AutoComplete_FinishesGame()
        {
            var s = New();
            foreach (int i in Enumerable.Range(0, 81).Where(i => s.Board.IsEmpty(i)).ToList())
            { if (s.CanAutoComplete) break; s.Input(i, s.Board.Solution[i]); }
            Assert.IsTrue(s.CanAutoComplete);
            s.BeginAutoComplete();
            foreach (int i in AutoCompleteService.Plan(s.Board)) s.AutoFillStep(i);
            Assert.AreEqual(SessionState.Completed, s.State); Assert.IsTrue(s.Board.IsSolved);
        }

        [Test] public void AutoComplete_NotAvailable_WithWrongCell()
        {
            var s = New(); var order = Enumerable.Range(0, 81).Where(i => s.Board.IsEmpty(i)).ToList();
            for (int k = 0; k < order.Count - 1; k++) s.Input(order[k], s.Board.Solution[order[k]]);
            int last = order.Last(); s.Input(last, s.Board.Solution[last] % 9 + 1);
            Assert.IsFalse(AutoCompleteService.CanAutoComplete(s.Board, 15));
        }
    }

    public class ProgressTests
    {
        [Test] public void LevelCurve_MatchesDesignDoc()
        {
            Assert.AreEqual(102, ExpCalculator.ExpToNext(1)); Assert.AreEqual(530, ExpCalculator.ExpToNext(10)); Assert.AreEqual(2930, ExpCalculator.ExpToNext(30));
            Assert.AreEqual(2, ExpCalculator.FromTotal(102).Level); Assert.AreEqual(1, ExpCalculator.FromTotal(101).Level);
        }

        [Test] public void Tier_Boundaries()
        {
            Assert.AreEqual(Tier.Bronze, ExpCalculator.TierOf(5)); Assert.AreEqual(Tier.Silver, ExpCalculator.TierOf(6));
            Assert.AreEqual(Tier.Gold, ExpCalculator.TierOf(16)); Assert.AreEqual(Tier.Platinum, ExpCalculator.TierOf(31)); Assert.AreEqual(Tier.Diamond, ExpCalculator.TierOf(51));
        }

        [Test] public void Exp_NeverBelowMinimum_AndStreakDailyBoost()
        {
            var b = new BalanceSettings();
            var bad = new GameResult { Difficulty = Difficulty.Hard, ElapsedSec = 99999, Mistakes = 50, HintsUsed = 50 };
            Assert.GreaterOrEqual(ExpCalculator.Calc(bad, b, 0), (int)(b.BaseExp[2] * b.MinExpRatio));
            var good = new GameResult { Difficulty = Difficulty.Normal, ElapsedSec = 100 };
            Assert.Greater(ExpCalculator.Calc(good, b, 7), ExpCalculator.Calc(good, b, 0));
            good.Daily = true; Assert.Greater(ExpCalculator.Calc(good, b, 0), ExpCalculator.Calc(new GameResult { Difficulty = Difficulty.Normal, ElapsedSec = 100 }, b, 0));
        }

        [Test] public void Daily_SameDateSamePuzzle_KeyUsesZone()
        {
            var d = new DateTime(2026, 12, 7);
            Assert.AreEqual(DailyChallenge.Generate(d).Givens, DailyChallenge.Generate(d).Givens);
            Assert.AreEqual("2026-12-08", DailyChallenge.TodayKey(new DateTime(2026, 12, 7, 16, 0, 0, DateTimeKind.Utc)));   // UTC 16:00 = KST 다음날 01:00
        }
    }

    public class MergeAndAdTests
    {
        [Test] public void CloudMerge_Rules()
        {
            var a = new UserProgressData { totalExp = 500, streakDays = 3, lastPlayDate = "2026-12-05", adsRemoved = false }; a.EnsureDefaults();
            var b = new UserProgressData { totalExp = 900, streakDays = 8, lastPlayDate = "2026-12-07", adsRemoved = true }; b.EnsureDefaults();
            a.stats[0].cleared = 10; b.stats[0].cleared = 7; a.stats[0].bestTimeSec = 0; b.stats[0].bestTimeSec = 200; a.stats[1].bestTimeSec = 300; b.stats[1].bestTimeSec = 250;
            a.unlockedAchievements.Add("x"); b.unlockedAchievements.Add("y");
            var m = CloudMerge.Merge(a, b);
            Assert.AreEqual(900, m.totalExp); Assert.AreEqual(8, m.streakDays); Assert.IsTrue(m.adsRemoved);
            Assert.AreEqual(10, m.stats[0].cleared); Assert.AreEqual(200, m.stats[0].bestTimeSec); Assert.AreEqual(250, m.stats[1].bestTimeSec);
            CollectionAssert.AreEquivalent(new[] { "x", "y" }, m.unlockedAchievements);
        }

        [Test] public void AdPolicy_Rules()
        {
            var t0 = new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);
            var p = new AdPolicy(0);
            Assert.IsFalse(p.CanShowInterstitial(false, t0));                       // 첫 3판 보호
            for (int i = 0; i < 3; i++) p.NotifyGameFinished();
            Assert.IsTrue(p.CanShowInterstitial(false, t0));
            Assert.IsFalse(p.CanShowInterstitial(true, t0));                        // 광고 제거 구매자
            p.MarkInterstitialShown(t0);
            p.NotifyGameFinished(); p.NotifyGameFinished();
            Assert.IsFalse(p.CanShowInterstitial(false, t0.AddSeconds(60)));       // 쿨다운
            Assert.IsTrue(p.CanShowInterstitial(false, t0.AddSeconds(200)));
            p.MarkRewardedShown(t0.AddSeconds(200));
            Assert.IsFalse(p.CanShowInterstitial(false, t0.AddSeconds(230)));      // 보상형 직후 금지
        }
    }
}
