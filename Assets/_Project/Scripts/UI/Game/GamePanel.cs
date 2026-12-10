using UnityEngine;
using Sudoku.Game;

namespace Sudoku.UI
{
    /// <summary>게임 화면. 입력을 GameSession으로 전달하고 세션 이벤트를 View 갱신으로 연결한다.</summary>
    public sealed class GamePanel : PanelBase
    {
        [SerializeField] BoardView board;
        [SerializeField] KeypadView keypad;
        [SerializeField] ToolbarView toolbar;
        [SerializeField] HudView hud;
        [SerializeField] AutoCompleteButton autoComplete;
        [SerializeField] HintBubble hintBubble;            // 힌트 1단계 말풍선
        [SerializeField] GameObject pauseCover;            // 일시정지 시 보드 가림(타이머 꼼수 방지)
        [SerializeField] RectTransform contentRoot;        // 게임 UI 전체(전체 stretch). 하단 inset을 배너 높이만큼 올려 배너와 겹치지 않게 함
        [SerializeField] Canvas canvas;

        GameContext _ctx; GameFlow _flow; GameSession _s;
        int _activeNumber; bool _viewDirty;

        void Start()
        {
            _ctx = GameContext.Current; if (_ctx == null) return;
            _flow = _ctx.Flow;
            _flow.SessionStarted += Bind;
            board.CellClicked += OnCell;
            keypad.NumberClicked += OnNumber;
            hud.PauseClicked += _flow.PauseGame;
            autoComplete.Clicked += _flow.StartAutoComplete;
            toolbar.UndoClicked += () => { if (_s != null && _s.Undo()) _viewDirty = true; };
            toolbar.EraseClicked += () => { if (_s != null && board.Selected >= 0) _s.Erase(board.Selected); };
            toolbar.NoteClicked += () => { if (_s != null) { _s.NoteMode = !_s.NoteMode; toolbar.Refresh(_s); } };
            toolbar.HintClicked += OnHint;
            toolbar.AutoNotesClicked += OnAutoNotes;
            if (hintBubble != null) hintBubble.RevealClicked += OnHint;      // 안내 중 OnHint = 정답 공개
            if (_flow.Session != null) Bind(_flow.Session);
        }

        void OnDestroy()
        {
            if (_flow != null) _flow.SessionStarted -= Bind;
            Unsubscribe();
        }

        void Unsubscribe()
        {
            if (_s == null) return;
            _s.CellChanged -= OnCellChanged; _s.StateChanged -= OnState; _s.HintApplied -= OnHintApplied;
            _s.HintStarted -= OnHintStarted; _s.HintCleared -= OnHintCleared; _s = null;
        }

        void Bind(GameSession s)
        {
            Unsubscribe();
            _s = s; _activeNumber = 0;
            s.CellChanged += OnCellChanged; s.StateChanged += OnState; s.HintApplied += OnHintApplied;
            s.HintStarted += OnHintStarted; s.HintCleared += OnHintCleared;
            board.Bind(s, _ctx.Settings); if (hintBubble != null) hintBubble.Hide(); hud.Bind(s); keypad.SetActive(0);
            RefreshWidgets(); OnState(s.State);
        }

        protected override void OnShown() { _ctx?.Ads.SetBannerVisible(true); InvokeRepeating(nameof(UpdateBannerSpace), 0.5f, 0.5f); }
        protected override void OnHidden() { _ctx?.Ads.SetBannerVisible(false); CancelInvoke(nameof(UpdateBannerSpace)); }

        void UpdateBannerSpace()
        {
            if (contentRoot == null || canvas == null) return;
            float h = _ctx.Ads.BannerHeightPx / Mathf.Max(0.01f, canvas.scaleFactor);
            var min = contentRoot.offsetMin;
            if (min.y != h) contentRoot.offsetMin = new Vector2(min.x, h);
        }

        // ───────── 입력 ─────────
        void OnCell(int i)
        {
            if (_s == null) return;
            if (_ctx.Settings.numberFirstInput && _activeNumber > 0) _s.Input(i, _activeNumber);
            else { board.Select(i); _ctx.Feedback.Play(Sfx.Tap); }
        }

        void OnNumber(int n)
        {
            if (_s == null) return;
            if (_ctx.Settings.numberFirstInput)
            {
                _activeNumber = _activeNumber == n ? 0 : n;
                board.SetFocusNumber(_activeNumber); keypad.SetActive(_activeNumber);
                return;
            }
            if (board.Selected < 0) return;
            _ctx.Feedback.Play(Sfx.Tap);
            _s.Input(board.Selected, n);
        }

        void OnHint()
        {
            _flow.RequestHint(board.Selected, outcome =>
            {
                switch (outcome)
                {
                    case HintOutcome.AdNotReady: Toast.Show(Loc.T("toast_ad_not_ready", "광고를 불러오는 중이에요. 잠시 후 다시 시도해 주세요.")); break;
                    case HintOutcome.NoHint: Toast.Show(Loc.T("toast_no_hint", "지금은 힌트를 줄 수 없어요.")); break;
                }
            });
        }

        void OnAutoNotes()
        {
            _flow.RequestAutoNotes(outcome =>
            {
                switch (outcome)
                {
                    case AutoNotesOutcome.AlreadyUsed: Toast.Show(Loc.T("toast_notes_used", "자동 메모는 한 판에 한 번만 쓸 수 있어요.")); break;
                    case AutoNotesOutcome.AdNotReady: Toast.Show(Loc.T("toast_ad_not_ready", "광고를 불러오는 중이에요. 잠시 후 다시 시도해 주세요.")); break;
                    case AutoNotesOutcome.Applied: _ctx.Feedback.Play(Sfx.Hint); break;
                }
            });
        }

        // 힌트 1단계: 대상 칸(+Hidden Single이면 성립한 줄/박스) 강조 + 말풍선
        void OnHintStarted(Sudoku.Core.Hint h)
        {
            board.Select(h.Index);
            board.SetHintFocus(h.Index, h.Placement == Sudoku.Core.Technique.HiddenSingle ? h.Unit : -1);
            if (hintBubble != null) hintBubble.Show(h);
            RefreshWidgets();
        }

        void OnHintCleared() { board.ClearHintFocus(); if (hintBubble != null) hintBubble.Hide(); RefreshWidgets(); }

        void OnHintApplied(Sudoku.Core.Hint h) => board.Select(h.Index);

        // ───────── 세션 이벤트 ─────────
        void OnCellChanged(int i)
        {
            if (i == board.Selected) board.RefreshAll(); else board.RefreshCell(i);
            _viewDirty = true;                                  // 키패드/도구/자동완성은 프레임당 1회만 갱신
        }

        void OnState(SessionState st)
        {
            if (pauseCover != null) pauseCover.SetActive(st == SessionState.Paused);
            RefreshWidgets();
        }

        void LateUpdate() { if (_viewDirty) { _viewDirty = false; RefreshWidgets(); } }

        void RefreshWidgets()
        {
            if (_s == null) return;
            keypad.Refresh(_s.Board); toolbar.Refresh(_s);
            autoComplete.SetAvailable(_s.CanAutoComplete);       // 솔버 호출 → 입력 이벤트 후 프레임당 1회
        }

        public override bool OnBack() { _flow?.PauseGame(); return true; }
    }
}
