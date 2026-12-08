using System;
using UnityEngine;
using UnityEngine.UI;

namespace Sudoku.UI
{
    /// <summary>[⚡ 자동 완성] 버튼. 조건 충족 시에만 표시되고 반짝(펄스)한다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class AutoCompleteButton : MonoBehaviour
    {
        public event Action Clicked;
        Button _btn; RectTransform _rt;

        void Awake() { _btn = GetComponent<Button>(); _rt = (RectTransform)transform; _btn.onClick.AddListener(() => Clicked?.Invoke()); gameObject.SetActive(false); }

        public void SetAvailable(bool available)
        {
            if (gameObject.activeSelf != available) gameObject.SetActive(available);
        }

        void Update() { float s = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f); _rt.localScale = new Vector3(s, s, 1f); }
    }
}
