using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Core;

namespace Sudoku.UI
{
    /// <summary>1~9 키패드. 정답으로 9개 채워진 숫자는 비활성, 남은 개수를 뱃지로 표시.</summary>
    public sealed class KeypadView : MonoBehaviour
    {
        [SerializeField] Button[] buttons = new Button[9];       // 0 → 숫자 1
        [SerializeField] TMP_Text[] remainLabels = new TMP_Text[9];
        [SerializeField] Image[] activeMarks = new Image[9];     // 숫자 우선 입력 모드 표시(선택)

        public event Action<int> NumberClicked;

        void Awake()
        {
            for (int i = 0; i < 9; i++) { int n = i + 1; buttons[i].onClick.AddListener(() => NumberClicked?.Invoke(n)); }
        }

        public void Refresh(PlayBoard b)
        {
            for (int d = 1; d <= 9; d++)
            {
                int remain = 9 - b.CorrectCountOf(d);
                buttons[d - 1].interactable = remain > 0;
                if (remainLabels[d - 1] != null) remainLabels[d - 1].text = remain > 0 ? remain.ToString() : "";
            }
        }

        public void SetActive(int number)
        {
            for (int i = 0; i < activeMarks.Length; i++) if (activeMarks[i] != null) activeMarks[i].enabled = i + 1 == number;
        }
    }
}
