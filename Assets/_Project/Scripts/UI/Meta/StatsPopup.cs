using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Core;
using Sudoku.Game;

namespace Sudoku.UI
{
    public sealed class StatsPopup : PopupBase
    {
        [SerializeField] TMP_Text body; [SerializeField] Button close;

        protected override void Awake() { base.Awake(); close.onClick.AddListener(Close); }

        protected override void OnShown()
        {
            var p = GameContext.Current.Progress; var sb = new StringBuilder();
            var li = ExpCalculator.FromTotal(p.totalExp);
            sb.Append("Lv.").Append(li.Level).Append("  ").Append(li.Tier).Append("  (").Append(p.totalExp).Append(" EXP)\n");
            sb.Append(Loc.T("streak", "연속 접속")).Append(' ').Append(p.streakDays).Append("\n\n");
            for (int i = 0; i < 4; i++)
            {
                var s = p.stats[i]; var d = (Difficulty)i;
                string rate = s.played > 0 ? (100 * s.cleared / s.played) + "%" : "-";
                string best = s.bestTimeSec > 0 ? (s.bestTimeSec / 60).ToString("00") + ":" + (s.bestTimeSec % 60).ToString("00") : "--:--";
                string avg = s.cleared > 0 ? ((s.totalTimeSec / s.cleared) / 60).ToString("00") + ":" + ((s.totalTimeSec / s.cleared) % 60).ToString("00") : "--:--";
                sb.Append(Loc.T("diff_" + d.ToString().ToLowerInvariant(), d.ToString())).Append("  ")
                  .Append(s.cleared).Append('/').Append(s.played).Append(" (").Append(rate).Append(")  ")
                  .Append(Loc.T("best", "최고")).Append(' ').Append(best).Append("  ").Append(Loc.T("avg", "평균")).Append(' ').Append(avg).Append('\n');
            }
            body.text = sb.ToString();
        }
    }
}
