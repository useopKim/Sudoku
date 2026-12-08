using UnityEngine;
using UnityEngine.UI;
using Sudoku.Game;

namespace Sudoku.UI
{
    /// <summary>하트 소진 시 [광고 보고 부활] / [포기]. 부활은 판당 1회.</summary>
    public sealed class RevivePopup : PopupBase
    {
        [SerializeField] Button revive, giveUp;

        protected override void Awake()
        {
            base.Awake();
            revive.onClick.AddListener(() => GameContext.Current.Flow.TryRevive(ok =>
            {
                if (!ok) Toast.Show(Loc.T("toast_ad_not_ready", "광고를 불러오는 중이에요. 잠시 후 다시 시도해 주세요."));
            }));
            giveUp.onClick.AddListener(() => GameContext.Current.Flow.DeclineRevive());
        }

        protected override void OnShown()
        {
            var s = GameContext.Current.Flow.Session;
            revive.gameObject.SetActive(s != null && !s.ReviveUsed);
        }

        public override bool OnBack() { return true; }      // 실수로 닫히지 않게 뒤로가기 무시
    }
}
