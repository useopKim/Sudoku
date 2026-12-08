using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Game;

namespace Sudoku.UI
{
    public sealed class LevelUpPopup : PopupBase
    {
        [SerializeField] TMP_Text title, body; [SerializeField] Button ok;

        protected override void Awake() { base.Awake(); ok.onClick.AddListener(Close); }

        public static void Show(ResultInfo info)
        {
            var p = UIManager.Instance.ShowPopup<LevelUpPopup>();
            p.title.text = info.TierUp ? Loc.T("tier_up", "등급 승급!") : Loc.T("level_up", "레벨 업!");
            string text = "Lv." + info.After.Level + " · " + Loc.T("tier_" + info.After.Tier.ToString().ToLowerInvariant(), info.After.Tier.ToString());
            if (info.NewThemes.Count > 0)
            {
                var names = new System.Collections.Generic.List<string>();
                foreach (var id in info.NewThemes) names.Add(Loc.T("theme_" + id, id));
                text += "\n" + Loc.Fmt("new_themes", "새 테마 해금: {0}", string.Join(", ", names));
            }
            p.body.text = text;
            GameContext.Current.Feedback.Vibrate(60);
        }
    }
}
