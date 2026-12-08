using System.Collections;
using TMPro;
using UnityEngine;

namespace Sudoku.UI
{
    /// <summary>하단 토스트 + 입력 차단(Blocker). ToastLayer / BlockerLayer에 각각 부착.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class Toast : MonoBehaviour
    {
        public static Toast Instance { get; private set; }
        [SerializeField] TMP_Text label; [SerializeField] float seconds = 1.8f;
        CanvasGroup _g; Coroutine _co;

        void Awake() { Instance = this; _g = GetComponent<CanvasGroup>(); _g.alpha = 0; _g.blocksRaycasts = false; }

        public static void Show(string msg) { if (Instance != null) Instance.Display(msg); }

        void Display(string msg)
        {
            label.text = msg;
            if (_co != null) StopCoroutine(_co);
            _co = StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            _g.alpha = 1; yield return new WaitForSecondsRealtime(seconds);
            for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime) { _g.alpha = 1 - t / 0.25f; yield return null; }
            _g.alpha = 0;
        }
    }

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
