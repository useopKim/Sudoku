using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Core;
using Sudoku.Game;

namespace Sudoku.UI
{
    /// <summary>난이도 4종 카드. buttons/labels 는 Easy → Expert 순서로 연결.</summary>
    public sealed class DifficultyPopup : PopupBase
    {
        [SerializeField] Button[] buttons = new Button[4];
        [SerializeField] TMP_Text[] labels = new TMP_Text[4];
        [SerializeField] Button close;

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < buttons.Length; i++)
            {
                var d = (Difficulty)i;
                buttons[i].onClick.AddListener(() => { Close(); GameContext.Current.Flow.StartNewGame(d); });
            }
            if (close != null) close.onClick.AddListener(Close);
        }

        protected override void OnShown()
        {
            var ctx = GameContext.Current; if (ctx == null) return;
            for (int i = 0; i < labels.Length; i++)
            {
                var d = (Difficulty)i; var st = ctx.Progress.stats[i];
                string best = st.bestTimeSec > 0 ? (st.bestTimeSec / 60).ToString("00") + ":" + (st.bestTimeSec % 60).ToString("00") : "--:--";
                labels[i].text = Loc.T("diff_" + d.ToString().ToLowerInvariant(), d.ToString()) + "\n"
                               + "+" + ctx.Balance.BaseExp[i] + " EXP · " + Loc.T("best", "최고") + " " + best;
            }
        }
    }
}
