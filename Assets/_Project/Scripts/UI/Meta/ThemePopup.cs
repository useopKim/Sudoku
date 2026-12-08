using UnityEngine;
using UnityEngine.UI;
using Sudoku.Game;

namespace Sudoku.UI
{
    /// <summary>테마 선택. 레벨 해금 테마는 장착, 미해금은 보상형 광고로 이번 실행 동안 체험.</summary>
    public sealed class ThemePopup : PopupBase
    {
        [SerializeField] RectTransform content;          // VerticalLayoutGroup 또는 GridLayoutGroup
        [SerializeField] ThemeItemView itemPrefab;
        [SerializeField] Button close;

        protected override void Awake() { base.Awake(); close.onClick.AddListener(Close); }
        protected override void OnShown() => Refresh();

        void Refresh()
        {
            var ctx = GameContext.Current; var tm = ThemeManager.Instance; if (ctx == null || tm == null) return;
            for (int i = content.childCount - 1; i >= 0; i--) { var go = content.GetChild(i).gameObject; go.SetActive(false); Destroy(go); }   // Destroy는 프레임 끝에 실행 → 먼저 숨겨 레이아웃 깜빡임 방지

            foreach (var t in tm.All)
            {
                string id = t.id;
                bool unlocked = ThemeRules.IsUnlocked(ctx.Progress, id);
                bool trial = tm.TrialId == id;
                bool equipped = unlocked ? (tm.TrialId == null && ctx.Progress.equippedTheme == id) : false;
                var item = Instantiate(itemPrefab, content);
                item.Bind(t, unlocked, equipped, trial,
                    onSelect: () => { if (unlocked) tm.Equip(id); else tm.Trial(id); Refresh(); },
                    onTrial: () => ctx.Ads.ShowRewarded("theme_trial", ok =>
                    {
                        if (ok) { tm.Trial(id); Toast.Show(Loc.T("toast_theme_trial", "이번 실행 동안 체험할 수 있어요.")); Refresh(); }
                        else Toast.Show(Loc.T("toast_ad_not_ready", "광고를 불러오는 중이에요. 잠시 후 다시 시도해 주세요."));
                    }));
            }
        }
    }
}
