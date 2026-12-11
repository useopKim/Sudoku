using UnityEngine;

namespace Sudoku.UI
{
    /// <summary>광고/생성 중 입력 차단 + 스피너. GameFlow.Loading 이벤트와 연결.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class Blocker : MonoBehaviour
    {
        public static Blocker Instance { get; private set; }
        [SerializeField] RectTransform spinner;
        CanvasGroup _g;

        void Awake() { Instance = this; _g = GetComponent<CanvasGroup>(); Set(false); }
        void Start() { var f = Sudoku.Game.GameContext.Current?.Flow; if (f != null) f.Loading += Set; }
        void OnDestroy() { var f = Sudoku.Game.GameContext.Current?.Flow; if (f != null) f.Loading -= Set; if (Instance == this) Instance = null; }
        void Update() { if (_g.blocksRaycasts && spinner != null) spinner.Rotate(0, 0, -360f * Time.unscaledDeltaTime); }

        public static void SetVisible(bool v) { if (Instance != null) Instance.Set(v); }
        void Set(bool v) { _g.alpha = v ? 1 : 0; _g.blocksRaycasts = v; _g.interactable = v; }
    }
}
