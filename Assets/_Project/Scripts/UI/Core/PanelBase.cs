using UnityEngine;

namespace Sudoku.UI
{
    /// <summary>CanvasGroup 기반 패널. GameObject는 항상 활성 유지(이벤트 구독 보장), 보이기/숨기기는 알파·레이캐스트로 처리.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class PanelBase : MonoBehaviour
    {
        CanvasGroup _group;
        public bool IsVisible { get; private set; }

        protected virtual void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            Apply(false);
        }

        public void Show() { if (IsVisible) return; Apply(true); OnShown(); }
        public void Hide() { if (!IsVisible) return; Apply(false); OnHidden(); }

        void Apply(bool visible)
        {
            IsVisible = visible;
            if (_group == null) _group = GetComponent<CanvasGroup>();
            _group.alpha = visible ? 1f : 0f; _group.interactable = visible; _group.blocksRaycasts = visible;
            if (visible) transform.SetAsLastSibling();
        }

        protected virtual void OnShown() { }
        protected virtual void OnHidden() { }

        /// <summary>Android 뒤로가기. true를 반환하면 소비됨.</summary>
        public virtual bool OnBack() => false;
    }

    public abstract class PopupBase : PanelBase
    {
        public void Close() => Hide();
        public override bool OnBack() { Close(); return true; }
    }
}
