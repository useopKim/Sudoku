using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Game;

namespace Sudoku.UI
{
    /// <summary>오늘의 도전 월 달력(스탬프) + 월간 보상. 7열 GridLayoutGroup(일~토)에 셀 42개를 풀링한다.</summary>
    public sealed class CalendarPopup : PopupBase
    {
        const int CellCount = 42, MaxMonthsBack = 12;

        [SerializeField] TMP_Text monthTitle, progress, claimLabel;
        [SerializeField] Button prev, next, claim, close;
        [SerializeField] RectTransform grid;
        [SerializeField] CalendarDayView dayPrefab;

        readonly List<CalendarDayView> _cells = new List<CalendarDayView>();
        int _year, _month, _curYear, _curMonth, _curDay;

        protected override void Awake()
        {
            base.Awake();
            prev.onClick.AddListener(() => Move(-1)); next.onClick.AddListener(() => Move(1));
            claim.onClick.AddListener(OnClaim); close.onClick.AddListener(Close);
        }

        protected override void OnShown()
        {
            var today = DailyChallenge.TodayDate(DateTime.UtcNow);
            _curYear = _year = today.Year; _curMonth = _month = today.Month; _curDay = today.Day;
            if (_cells.Count == 0) for (int i = 0; i < CellCount; i++) _cells.Add(Instantiate(dayPrefab, grid));
            Refresh();
        }

        void Move(int delta)
        {
            int idx = _year * 12 + (_month - 1) + delta, cur = _curYear * 12 + (_curMonth - 1);
            if (idx > cur || idx < cur - MaxMonthsBack) return;                // 미래 달 / 너무 오래된 달 제한
            _year = idx / 12; _month = idx % 12 + 1; Refresh();
        }

        void Refresh()
        {
            var ctx = GameContext.Current; if (ctx == null) return;
            monthTitle.text = _year + "." + _month.ToString("00");
            int first = DailyCalendar.FirstWeekday(_year, _month), days = DailyCalendar.DaysInMonth(_year, _month);
            bool isCurrent = _year == _curYear && _month == _curMonth;

            for (int i = 0; i < CellCount; i++)
            {
                int d = i - first + 1;
                if (d < 1 || d > days) _cells[i].Clear();
                else _cells[i].Set(d, DailyCalendar.IsCleared(ctx.Progress, _year, _month, d), isCurrent && d == _curDay);
            }

            int cleared = DailyCalendar.ClearedCount(ctx.Progress, _year, _month);
            progress.text = cleared + " / " + DailyCalendar.RewardDays;
            bool claimed = DailyCalendar.IsClaimed(ctx.Progress, _year, _month);
            claim.interactable = DailyCalendar.CanClaim(ctx.Progress, _year, _month);
            claimLabel.text = claimed ? Loc.T("calendar_claimed", "수령 완료")
                                      : Loc.Fmt("calendar_claim", "보상 받기 (+{0} EXP)", DailyCalendar.RewardExp);
            prev.interactable = _year * 12 + (_month - 1) > _curYear * 12 + (_curMonth - 1) - MaxMonthsBack;
            next.interactable = !isCurrent;
        }

        void OnClaim()
        {
            if (GameContext.Current.Flow.ClaimMonthlyReward(_year, _month))
            {
                GameContext.Current.Feedback.Play(Sfx.LevelUp);
                Toast.Show(Loc.Fmt("toast_reward", "+{0} EXP", DailyCalendar.RewardExp));
            }
            Refresh();
        }
    }
}
