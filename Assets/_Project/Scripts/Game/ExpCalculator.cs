using System;
using Sudoku.Core;

namespace Sudoku.Game
{
    public enum Tier { Bronze, Silver, Gold, Platinum, Diamond }

    public struct GameResult
    {
        public Difficulty Difficulty;
        public float ElapsedSec;
        public int Mistakes, HintsUsed;
        public bool AutoCompleted, Daily;
    }

    public struct LevelInfo
    {
        public int Level; public long ExpInto; public int ExpNeeded; public Tier Tier;
        public float Progress => ExpNeeded <= 0 ? 1f : (float)ExpInto / ExpNeeded;
    }

    /// <summary>EXP / 레벨 / 등급 순수 계산 (레벨은 저장하지 않고 totalExp에서 산출).</summary>
    public static class ExpCalculator
    {
        /// <summary>획득 EXP = max(최소, 기본 + 시간보너스 − 실수 − 힌트) × (1 + 연속접속 + 오늘의도전)</summary>
        public static int Calc(GameResult r, BalanceSettings b, int streakDays)
        {
            int d = (int)r.Difficulty; float basePt = b.BaseExp[d];
            float par = b.ParSeconds[d];
            float time = basePt * b.TimeBonusRatio * Clamp01((par - r.ElapsedSec) / par);
            float mistakes = basePt * b.MistakePenaltyRatio * r.Mistakes;
            float hints = Math.Min(b.HintPenalty * r.HintsUsed, b.HintPenaltyMax);
            float raw = Math.Max(basePt * b.MinExpRatio, basePt + time - mistakes - hints);
            float streak = b.StreakBonusMax * Math.Min(Math.Max(streakDays, 0), b.StreakDaysCap) / b.StreakDaysCap;
            float mult = 1f + streak + (r.Daily ? b.DailyBonus : 0f);
            return (int)Math.Round(raw * mult);
        }

        public static int Stars(GameResult r)
        {
            if (r.Mistakes == 0 && r.HintsUsed == 0) return 3;
            if (r.Mistakes <= 1 && r.HintsUsed <= 2) return 2;
            return 1;
        }

        /// <summary>Lv n → n+1 필요 EXP. Lv1=102, Lv10=530, Lv30=2930</summary>
        public static int ExpToNext(int lv) => (int)(80 + 20 * lv + 2.5 * lv * lv);

        public static LevelInfo FromTotal(long total)
        {
            int lv = 1; long rest = Math.Max(0, total);
            while (rest >= ExpToNext(lv)) { rest -= ExpToNext(lv); lv++; }
            return new LevelInfo { Level = lv, ExpInto = rest, ExpNeeded = ExpToNext(lv), Tier = TierOf(lv) };
        }

        public static Tier TierOf(int lv) =>
            lv <= 5 ? Tier.Bronze : lv <= 15 ? Tier.Silver : lv <= 30 ? Tier.Gold : lv <= 50 ? Tier.Platinum : Tier.Diamond;

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }
}
