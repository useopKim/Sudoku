using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sudoku.UI
{
    public struct CellVisual
    {
        public int Value; public ushort Notes;
        public bool Given, Hint, Wrong, Selected, Region, SameNumber, ColorBlind, HintTarget, HintUnit;

        public int Key() =>
            Value | (Notes << 4) | ((Given ? 1 : 0) << 13) | ((Hint ? 1 : 0) << 14) | ((Wrong ? 1 : 0) << 15) |
            ((Selected ? 1 : 0) << 16) | ((Region ? 1 : 0) << 17) | ((SameNumber ? 1 : 0) << 18) | ((ColorBlind ? 1 : 0) << 19) |
            ((HintTarget ? 1 : 0) << 20) | ((HintUnit ? 1 : 0) << 21);
    }

    /// <summary>셀 1칸. TMP는 Value 1개 + Notes 1개(모노스페이스 3×3 문자열)만 사용한다. 값이 바뀐 때만 갱신.</summary>
    public sealed class CellView : MonoBehaviour, IPointerClickHandler
    {
        static readonly string[] Digits = { "", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        static readonly string[] NotesCache = new string[512];

        [SerializeField] Image bg; [SerializeField] TMP_Text value, notes;
        int _key = -1;

        public int Index { get; private set; }
        public event Action<int> Clicked;

        public void Init(int index) { Index = index; }
        public void OnPointerClick(PointerEventData e) => Clicked?.Invoke(Index);
        public void ForceRefresh() => _key = -1;

        public void Apply(in CellVisual v, ThemeData t)
        {
            int key = v.Key(); if (key == _key) return; _key = key;

            bg.color = v.Selected ? t.bgSelected : v.HintTarget ? t.bgHintTarget : v.Wrong ? t.bgError
                     : v.SameNumber ? t.bgSameNumber : v.HintUnit ? t.bgHintUnit : v.Region ? t.bgRegion : t.bg;

            if (v.Value == 0) { value.text = ""; }
            else
            {
                string d = Digits[v.Value];
                value.text = v.Wrong && v.ColorBlind ? "<u>" + d + "</u>" : d;           // 색약 모드: 오답은 밑줄 추가
                value.color = v.Wrong ? t.textError : v.Hint ? t.textHint : v.Given ? t.textGiven : t.textUser;
            }

            if (v.Value == 0 && v.Notes != 0) { notes.text = NotesText(v.Notes); notes.color = t.textNote; }
            else notes.text = "";
        }

        /// <summary>마스크 → "1 2 3\n4 5 6\n7 8 9" (없는 후보는 공백). TMP는 mspace로 폭 고정.</summary>
        static string NotesText(int mask)
        {
            var s = NotesCache[mask]; if (s != null) return s;
            var sb = new System.Text.StringBuilder(24);
            for (int n = 1; n <= 9; n++)
            {
                sb.Append((mask & (1 << (n - 1))) != 0 ? (char)('0' + n) : ' ');
                if (n % 3 != 0) sb.Append(' '); else if (n < 9) sb.Append('\n');
            }
            return NotesCache[mask] = "<mspace=0.6em>" + sb + "</mspace>";
        }
    }
}
