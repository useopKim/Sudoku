using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Game;

namespace Sudoku.UI
{
    /// <summary>[오늘의 도전] 카드: 오늘 난이도, 연속 일수, 완료 표시.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class DailyCard : MonoBehaviour
    {
        [SerializeField] TMP_Text info, streak; [SerializeField] GameObject doneMark, pulse;
        Button _btn;

        void Awake() { _btn = GetComponent<Button>(); _btn.onClick.AddListener(() => GameContext.Current.Flow.StartDaily()); }

        public void Refresh()
        {
            var ctx = GameContext.Current; if (ctx == null) return;
            var date = DailyChallenge.TodayDate(DateTime.UtcNow);
            bool done = ctx.Flow.IsDailyCleared;
            info.text = Loc.T("daily_title", "오늘의 도전") + " · " + Loc.T("diff_" + DailyChallenge.DifficultyFor(date).ToString().ToLowerInvariant(), DailyChallenge.DifficultyFor(date).ToString());
            streak.text = ctx.Progress.streakDays > 0 ? Loc.Fmt("streak_short", "연속 {0}일", ctx.Progress.streakDays) : "";
            doneMark.SetActive(done); pulse.SetActive(!done); _btn.interactable = !done;
        }
    }
}
