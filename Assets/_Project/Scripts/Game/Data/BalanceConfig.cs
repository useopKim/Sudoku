using System;

namespace Sudoku.Game
{
    /// <summary>밸런스 수치 POCO (테스트/Remote Config 용이). 에셋 래퍼는 BalanceConfigAsset.</summary>
    [Serializable]
    public class BalanceSettings
    {
        // 난이도 순서: Easy, Normal, Hard, Expert
        public int[] BaseExp = { 30, 60, 100, 160 };
        public int[] ParSeconds = { 270, 540, 1080, 1800 };       // 시간 보너스 기준(목표 시간)
        public float TimeBonusRatio = 0.5f;
        public float MistakePenaltyRatio = 0.1f;                  // 실수 1회당 기본점수 × 비율
        public int HintPenalty = 5, HintPenaltyMax = 20;
        public float MinExpRatio = 0.3f;
        public float StreakBonusMax = 0.5f; public int StreakDaysCap = 7;
        public float DailyBonus = 0.5f;

        public int MaxMistakes = 3;
        public int FreeHintsPerGame = 1;
        public int PlatinumBonusHints = 1;
        public int AutoCompleteThreshold = 15;
        public int AutoFillStepMs = 50;
        public int UndoLimit = 50;
    }
}
