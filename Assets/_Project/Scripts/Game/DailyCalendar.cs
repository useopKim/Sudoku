using System;
using System.Globalization;

namespace Sudoku.Game
{
    /// <summary>오늘의 도전 월 달력 + 월간 보상. 날짜 키는 DailyChallenge.Key(yyyy-MM-dd) 형식.</summary>
    public static class DailyCalendar
    {
        public const int RewardDays = 15;       // 한 달에 이 일수 이상 클리어하면 보상 수령 가능
        public const int RewardExp = 300;

        public static int DaysInMonth(int year, int month) => DateTime.DaysInMonth(year, month);
        public static string MonthKey(int year, int month) => year.ToString("0000", CultureInfo.InvariantCulture) + "-" + month.ToString("00", CultureInfo.InvariantCulture);
        public static string DayKey(int year, int month, int day) => MonthKey(year, month) + "-" + day.ToString("00", CultureInfo.InvariantCulture);

        public static bool IsCleared(UserProgressData p, int year, int month, int day) => p.dailyClearedDates.Contains(DayKey(year, month, day));

        public static int ClearedCount(UserProgressData p, int year, int month)
        {
            int n = 0, days = DaysInMonth(year, month);
            for (int d = 1; d <= days; d++) if (IsCleared(p, year, month, d)) n++;
            return n;
        }

        public static bool IsClaimed(UserProgressData p, int year, int month) => p.claimedMonths.Contains(MonthKey(year, month));
        public static bool CanClaim(UserProgressData p, int year, int month) => !IsClaimed(p, year, month) && ClearedCount(p, year, month) >= RewardDays;

        /// <summary>보상 수령: 보너스 EXP 지급 + 수령 기록. 성공 시 true.</summary>
        public static bool Claim(UserProgressData p, int year, int month)
        {
            if (!CanClaim(p, year, month)) return false;
            p.claimedMonths.Add(MonthKey(year, month)); p.totalExp += RewardExp;
            return true;
        }

        /// <summary>해당 월 1일의 요일 (일=0 ... 토=6). 달력 첫 줄 오프셋 계산용.</summary>
        public static int FirstWeekday(int year, int month) => (int)new DateTime(year, month, 1).DayOfWeek;
    }
}
