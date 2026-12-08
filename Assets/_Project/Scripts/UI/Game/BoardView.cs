using System;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Core;
using Sudoku.Game;

namespace Sudoku.UI
{
    /// <summary>81셀 생성/갱신 + 3×3 구분선. 변경된 셀만 갱신한다.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        [SerializeField] RectTransform grid;            // GridLayoutGroup(FixedColumnCount 9) 부착
        [SerializeField] CellView cellPrefab;
        [SerializeField] ThemeData theme;
        [SerializeField] float thinLine = 2f, thickLine = 6f;

        CellView[] _cells; Image[] _lines; float[] _lineThickness;
        GameSession _s; SettingsData _set;
        int _selected = -1, _focusNumber, _hintTarget = -1;
        readonly bool[] _hintUnitMask = new bool[Geo.Cells];
        bool _themeSubscribed;

        public int Selected => _selected;
        public event Action<int> CellClicked;

        public void SetTheme(ThemeData t) { if (t == null) return; theme = t; ApplyThemeToLines(); RefreshAll(true); }
        void OnDestroy() { if (_themeSubscribed && ThemeManager.Instance != null) ThemeManager.Instance.ThemeChanged -= SetTheme; }

        /// <summary>힌트 1단계: 대상 칸 + (Hidden Single이면) 성립한 행/열/박스를 강조. unit &lt; 0 이면 칸만 강조.</summary>
        public void SetHintFocus(int target, int unit)
        {
            _hintTarget = target;
            System.Array.Clear(_hintUnitMask, 0, _hintUnitMask.Length);
            if (unit >= 0) foreach (int p in Geo.Units[unit]) _hintUnitMask[p] = true;
            RefreshAll();
        }

        public void ClearHintFocus() { if (_hintTarget < 0) return; SetHintFocus(-1, -1); }

        void Build()
        {
            if (_cells != null) return;
            Canvas.ForceUpdateCanvases();
            var gl = grid.GetComponent<GridLayoutGroup>();
            float size = grid.rect.width / 9f;
            gl.cellSize = new Vector2(size, size); gl.spacing = Vector2.zero;
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 9;

            _cells = new CellView[Geo.Cells];
            for (int i = 0; i < Geo.Cells; i++)
            {
                var c = Instantiate(cellPrefab, grid); c.name = "Cell_" + i; c.Init(i); c.Clicked += OnClicked; _cells[i] = c;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(grid);
            gl.enabled = false;                          // 이후 레이아웃 재계산 비용 제거

            BuildLines();
        }

        void BuildLines()
        {
            // 0..9 × (세로/가로) = 20개. 3의 배수 위치는 굵은 선(바깥 테두리 포함).
            _lines = new Image[20]; _lineThickness = new float[20];
            for (int k = 0; k <= 9; k++)
                for (int dir = 0; dir < 2; dir++)
                {
                    bool thick = k % 3 == 0; float th = thick ? thickLine : thinLine; float f = k / 9f;
                    var go = new GameObject((dir == 0 ? "V" : "H") + k, typeof(RectTransform), typeof(Image));
                    var rt = (RectTransform)go.transform; rt.SetParent(grid, false);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    if (dir == 0) { rt.anchorMin = new Vector2(f, 0); rt.anchorMax = new Vector2(f, 1); rt.sizeDelta = new Vector2(th, 0); }
                    else { rt.anchorMin = new Vector2(0, f); rt.anchorMax = new Vector2(1, f); rt.sizeDelta = new Vector2(0, th); }
                    rt.anchoredPosition = Vector2.zero;
                    var le = go.AddComponent<LayoutElement>(); le.ignoreLayout = true;    // 그리드 레이아웃에서 제외
                    var img = go.GetComponent<Image>(); img.raycastTarget = false;
                    int idx = k * 2 + dir; _lines[idx] = img; _lineThickness[idx] = thick ? 1 : 0;
                }
            ApplyThemeToLines();
        }

        void ApplyThemeToLines()
        {
            if (_lines == null) return;
            for (int i = 0; i < _lines.Length; i++) _lines[i].color = _lineThickness[i] > 0 ? theme.lineThick : theme.lineThin;
        }

        public void Bind(GameSession s, SettingsData set)
        {
            Build(); _s = s; _set = set; _selected = -1; _focusNumber = 0; _hintTarget = -1;
            System.Array.Clear(_hintUnitMask, 0, _hintUnitMask.Length);
            var tm = ThemeManager.Instance;
            if (tm != null)
            {
                if (tm.Current != null) { theme = tm.Current; ApplyThemeToLines(); }
                if (!_themeSubscribed) { tm.ThemeChanged += SetTheme; _themeSubscribed = true; }
            }
            RefreshAll(true);
        }

        void OnClicked(int i) => CellClicked?.Invoke(i);

        public void Select(int i) { _selected = i; RefreshAll(); }
        public void ClearSelection() { _selected = -1; RefreshAll(); }
        public void SetFocusNumber(int n) { _focusNumber = n; RefreshAll(); }

        public void RefreshAll(bool force = false)
        {
            if (_s == null) return;
            for (int i = 0; i < Geo.Cells; i++) { if (force) _cells[i].ForceRefresh(); RefreshCell(i); }
        }

        public void RefreshCell(int i)
        {
            if (_s == null) return;
            var b = _s.Board;
            int sv = _selected >= 0 ? b.Values[_selected] : 0;
            int focus = _focusNumber > 0 ? _focusNumber : sv;
            int v = b.Values[i];
            var cv = new CellVisual
            {
                Value = v, Notes = b.Notes[i], Given = b.IsGiven[i], Hint = b.IsHint[i], Wrong = b.IsWrong(i),
                Selected = i == _selected,
                Region = _set.highlightRegion && _selected >= 0 && i != _selected &&
                         (Geo.Row[i] == Geo.Row[_selected] || Geo.Col[i] == Geo.Col[_selected] || Geo.Box[i] == Geo.Box[_selected]),
                SameNumber = _set.highlightSameNumber && focus != 0 && v == focus && i != _selected,
                ColorBlind = _set.colorBlind,
                HintTarget = i == _hintTarget, HintUnit = _hintUnitMask[i]
            };
            _cells[i].Apply(cv, theme);
        }
    }
}
