using System;
using System.Globalization;
using Sudoku.Core;

namespace Sudoku.Game
{
    /// <summary>오늘의 도전: 기준일 → 시드 → 동일 퍼즐. 기준 시간대는 한 곳(ZoneOffset)에서 고정.</summary>
    public static class DailyChallenge
    {
        /// <summary>일일 갱신 기준 시간대 (기본 KST, UTC+9). 바꾸면 전 세계 기준 자정이 바뀐다.</summary>
        public static readonly TimeSpan ZoneOffset = TimeSpan.FromHours(9);
        const ulong Salt = 0x5D0C4A11UL;

        public static DateTime TodayDate(DateTime utcNow) => (utcNow + ZoneOffset).Date;
        public static string Key(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        public static string TodayKey(DateTime utcNow) => Key(TodayDate(utcNow));

        /// <summary>요일별 난이도: 월·화 Easy, 수·목 Normal, 금·토 Hard, 일 Expert.</summary>
        public static Difficulty DifficultyFor(DateTime date)
        {
            switch (date.DayOfWeek)
            {
                case DayOfWeek.Monday: case DayOfWeek.Tuesday: return Difficulty.Easy;
                case DayOfWeek.Wednesday: case DayOfWeek.Thursday: return Difficulty.Normal;
                case DayOfWeek.Friday: case DayOfWeek.Saturday: return Difficulty.Hard;
                default: return Difficulty.Expert;
            }
        }

        public static ulong SeedFor(DateTime date) =>
            (ulong)(date.Year * 10000 + date.Month * 100 + date.Day) * 1000003UL
            + (ulong)SudokuGenerator.GeneratorVersion * 7919UL + Salt;

        public static Puzzle Generate(DateTime date) =>
            SudokuGenerator.Generate(DifficultyFor(date), new DeterministicRng(SeedFor(date)), 100);

        public static string ModeFor(DateTime date) => "daily:" + Key(date);
        public static bool IsDailyMode(string mode) => mode != null && mode.StartsWith("daily:", StringComparison.Ordinal);
        public static DateTime ParseMode(string mode) => DateTime.ParseExact(mode.Substring(6), "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
