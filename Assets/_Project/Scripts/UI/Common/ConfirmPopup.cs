using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sudoku.UI
{
    public sealed class ConfirmPopup : PopupBase
    {
        [SerializeField] TMP_Text title, message; [SerializeField] Button yes, no;
        Action _onYes;

        protected override void Awake() { base.Awake(); yes.onClick.AddListener(() => { var a = _onYes; Close(); a?.Invoke(); }); no.onClick.AddListener(Close); }

        public static void Ask(string title, string message, Action onYes)
        {
            var p = UIManager.Instance.ShowPopup<ConfirmPopup>();
            p.title.text = title; p.message.text = message; p._onYes = onYes;
        }
    }
}
