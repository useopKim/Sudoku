using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Core;

namespace Sudoku.UI
{
    /// <summary>힌트 1단계 말풍선. [정답 보기]는 2단계(정답 입력), [닫기]는 말풍선만 숨김(강조는 유지).</summary>
    public sealed class HintBubble : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text message;
        [SerializeField] Button reveal, close;

        public event Action RevealClicked;

        void Awake()
        {
            reveal.onClick.AddListener(() => RevealClicked?.Invoke());
            if (close != null) close.onClick.AddListener(Hide);
            Hide();
        }

        public void Show(Hint h) { message.text = HintText.Build(h); root.SetActive(true); }
        public void Hide() => root.SetActive(false);
    }
}
