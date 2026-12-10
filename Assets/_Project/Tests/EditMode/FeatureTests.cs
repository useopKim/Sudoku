using System;
using System.Linq;
using NUnit.Framework;
using Sudoku.Core;
using Sudoku.Game;

namespace Sudoku.Tests
{
    public class AdvancedTechniqueTests
    {
        [Test] public void Expert_RequiresXYWingOrSwordfish_AndIsUnique()
        {
            int expert = 0;
            for (int k = 0; k < 12; k++)
            {
                var p = SudokuGenerator.Generate(Difficulty.Expert, new DeterministicRng((ulong)(500 + k)));
                var g = Grid.Parse(p.Givens);
                Assert.AreEqual(1, SudokuSolver.CountSolutions(g), "다중해");                 // 기법이 건전하지 않으면 유일해가 깨진다
                var r = TechniqueSolver.Solve(g, Technique.Swordfish);
                Assert.IsTrue(r.Solved);
                if (p.Actual == Difficulty.Expert) { expert++; Assert.IsTrue(r.Hardest >= Technique.XYWing, "Expert인데 고급 기법 불필요"); }
            }
            Assert.GreaterOrEqual(expert, 10, "Expert 적중률 저하");
        }

        [Test] public void Hard_DoesNotNeedXYWingOrSwordfish()
        {
            for (int k = 0; k < 10; k++)
            {
                var p = SudokuGenerator.Generate(Difficulty.Hard, new DeterministicRng((ulong)(700 + k)));
                var r = TechniqueSolver.Solve(Grid.Parse(p.Givens), Technique.Swordfish);
                if (p.Actual == Difficulty.Hard) Assert.LessOrEqual((int)r.Hardest, (int)Technique.XWing);
            }
        }
    }

    public class TwoStepHintTests
    {
        static GameSession New(int seed = 11) =>
            new GameSession(SudokuGenerator.Generate(Difficulty.Normal, new DeterministicRng((ulong)seed)), "normal", new BalanceSettings(), 1);

        [Test] public void Hint_HiddenSingle_ProvidesUnit_NakedSingle_DoesNot()
        {
            bool sawHidden = false, sawNaked = false;
            for (int seed = 1; seed <= 20 && !(sawHidden && sawNaked); seed++)
            {
                var b = new PlayBoard(SudokuGenerator.Generate(Difficulty.Easy, new DeterministicRng((ulong)seed)));
                var h = HintFinder.Find(b, -1).Value;
                Assert.AreEqual(b.Solution[h.Index], h.Value);
                if (h.Placement == Technique.HiddenSingle) { sawHidden = true; Assert.IsTrue(h.Unit >= 0 && h.Unit < 27); Assert.IsTrue(Geo.Units[h.Unit].Contains(h.Index)); }
                if (h.Placement == Technique.NakedSingle) { sawNaked = true; Assert.AreEqual(-1, h.Unit); }
            }
            Assert.IsTrue(sawHidden || sawNaked);
        }

        [Test] public void Hint_ForSelectedCell_TargetsThatCell()
        {
            var b = new PlayBoard(SudokuGenerator.Generate(Difficulty.Easy, new DeterministicRng(2)));
            int e = Enumerable.Range(0, 81).First(i => b.IsEmpty(i));
            var h = HintFinder.Find(b, e).Value;
            Assert.AreEqual(e, h.Index); Assert.AreEqual(b.Solution[e], h.Value);
            Assert.AreNotEqual(Technique.None, h.Placement);        // Easy는 싱글만으로 확정되므로 기법 안내 가능
        }

        [Test] public void TwoStep_CostsOnce_AndRevealPlacesHintCell()
        {
            var s = New(); var h = s.FindHint(-1).Value;
            Assert.IsTrue(s.StartHint(h, true));
            Assert.AreEqual(1, s.HintsUsed); Assert.AreEqual(0, s.FreeHintsLeft); Assert.IsTrue(s.PendingHint.HasValue);
            Assert.IsTrue(s.Board.IsEmpty(h.Index));                // 아직 입력되지 않음
            Assert.IsTrue(s.RevealPendingHint());
            Assert.AreEqual(1, s.HintsUsed); Assert.IsFalse(s.PendingHint.HasValue);
            Assert.AreEqual(h.Value, s.Board.Values[h.Index]); Assert.IsTrue(s.Board.IsHint[h.Index]);
        }

        [Test] public void SolvingTargetYourself_ClearsPendingHint()
        {
            var s = New(); var h = s.FindHint(-1).Value; bool cleared = false; s.HintCleared += () => cleared = true;
            s.StartHint(h, true);
            s.Input(h.Index, h.Value);
            Assert.IsFalse(s.PendingHint.HasValue); Assert.IsTrue(cleared);
            Assert.AreEqual(1, s.HintsUsed);                        // 안내는 이미 소모됨
        }
    }

    public class AutoNotesTests
    {
        static GameSession New() =>
            new GameSession(SudokuGenerator.Generate(Difficulty.Hard, new DeterministicRng(21)), "normal", new BalanceSettings(), 1);

        [Test] public void FillsValidCandidates_IncludingSolution_AndUndoRestores()
        {
            var s = New();
            int e = Enumerable.Range(0, 81).First(i => s.Board.IsEmpty(i));
            s.NoteMode = true; s.Input(e, 1); s.NoteMode = false;               // 사용자 메모 1개 존재
            ushort before = s.Board.Notes[e];
            Assert.IsTrue(s.FillAutoNotes());
            var g = s.Board.ToGrid(true);
            for (int i = 0; i < 81; i++)
                if (s.Board.IsEmpty(i))
                {
                    Assert.AreEqual(g.Candidates(i), s.Board.Notes[i]);
                    Assert.AreNotEqual(0, s.Board.Notes[i] & Bits.Bit(s.Board.Solution[i]), "정답 숫자가 후보에 없음");
                }
            Assert.IsTrue(s.Undo()); Assert.AreEqual(before, s.Board.Notes[e]);
        }

        [Test] public void OnlyOncePerGame()
        {
            var s = New(); Assert.IsTrue(s.FillAutoNotes()); Assert.IsFalse(s.FillAutoNotes());
            var s2 = GameSession.FromSnapshot(s.ToSnapshot(), new BalanceSettings()); Assert.IsTrue(s2.AutoNotesUsed);
        }
    }

    public class ThemeAndCalendarTests
    {
        [Test] public void Themes_UnlockByLevel_Once()
        {
            var p = new UserProgressData(); p.EnsureDefaults();
            Assert.IsEmpty(ThemeRules.UnlockByLevel(p, 5));
            CollectionAssert.AreEquivalent(new[] { "dark" }, ThemeRules.UnlockByLevel(p, 6));
            CollectionAssert.AreEquivalent(new[] { "pastel", "wood" }, ThemeRules.UnlockByLevel(p, 16));
            Assert.IsEmpty(ThemeRules.UnlockByLevel(p, 16));
            Assert.IsTrue(ThemeRules.IsUnlocked(p, "dark")); Assert.IsFalse(ThemeRules.IsUnlocked(p, "hanji"));
        }

        [Test] public void MonthlyReward_NeedsEnoughDays_ClaimedOnce()
        {
            var p = new UserProgressData(); p.EnsureDefaults();
            for (int d = 1; d < DailyCalendar.RewardDays; d++) p.dailyClearedDates.Add(DailyCalendar.DayKey(2026, 12, d));
            Assert.IsFalse(DailyCalendar.CanClaim(p, 2026, 12));
            p.dailyClearedDates.Add(DailyCalendar.DayKey(2026, 12, DailyCalendar.RewardDays));
            Assert.AreEqual(DailyCalendar.RewardDays, DailyCalendar.ClearedCount(p, 2026, 12));
            Assert.IsTrue(DailyCalendar.Claim(p, 2026, 12)); Assert.AreEqual(DailyCalendar.RewardExp, p.totalExp);
            Assert.IsFalse(DailyCalendar.Claim(p, 2026, 12)); Assert.AreEqual(DailyCalendar.RewardExp, p.totalExp);
            Assert.IsFalse(DailyCalendar.CanClaim(p, 2026, 11));
        }

        [Test] public void Calendar_Helpers()
        {
            Assert.AreEqual(31, DailyCalendar.DaysInMonth(2026, 12)); Assert.AreEqual("2026-03", DailyCalendar.MonthKey(2026, 3));
            Assert.AreEqual(2, DailyCalendar.FirstWeekday(2026, 12));       // 2026-12-01 = 화요일
        }

        [Test] public void CloudMerge_UnionsClaimedMonths()
        {
            var a = new UserProgressData(); a.EnsureDefaults(); a.claimedMonths.Add("2026-10");
            var b = new UserProgressData(); b.EnsureDefaults(); b.claimedMonths.Add("2026-11");
            CollectionAssert.AreEquivalent(new[] { "2026-10", "2026-11" }, CloudMerge.Merge(a, b).claimedMonths);
        }
    }
}
