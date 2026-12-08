using System;
using System.Collections.Generic;
using Sudoku.Core;

namespace Sudoku.Game
{
    public enum SessionState { Playing, Paused, AutoCompleting, GameOver, Completed }

    /// <summary>한 판의 상태와 규칙. Unity 비의존(이벤트로 View에 통지).</summary>
    public sealed class GameSession
    {
        public readonly PlayBoard Board;
        public readonly Difficulty Difficulty;
        public readonly string Mode;
        public readonly int GeneratorVersion;
        readonly string _givens;
        readonly BalanceSettings _bal;
        readonly List<ICommand> _undo = new List<ICommand>();

        public int Mistakes { get; private set; }
        public int MaxMistakes { get; set; }               // 0 = 제한 없음
        public int HintsUsed { get; private set; }
        public int FreeHintsLeft { get; set; }
        public float Elapsed { get; private set; }
        public bool ReviveUsed { get; private set; }
        public bool AutoCompleted { get; private set; }
        public bool AutoNotesUsed { get; private set; }
        public Hint? PendingHint { get; private set; }
        public bool NoteMode { get; set; }
        public bool AutoRemoveNotes { get; set; } = true;
        public SessionState State { get; private set; } = SessionState.Playing;
        public bool IsDaily => DailyChallenge.IsDailyMode(Mode);
        public bool CanUndo => _undo.Count > 0 && State == SessionState.Playing;
        public int HeartsLeft => MaxMistakes <= 0 ? int.MaxValue : Math.Max(0, MaxMistakes - Mistakes);

        public event Action<int> CellChanged;
        public event Action<int> MistakeMade;              // 누적 실수 수
        public event Action<int> UnitCompleted;            // 0~8 행, 9~17 열, 18~26 박스
        public event Action<SessionState> StateChanged;
        public event Action<int> SecondTick;               // 경과 초(정수) 변경 시
        public event Action<Hint> HintApplied;            // 정답이 실제로 입력됨
        public event Action<Hint> HintStarted;            // 1단계: 위치/기법 안내 시작
        public event Action HintCleared;                  // 안내 종료(정답 공개 또는 직접 해결)

        public GameSession(Puzzle p, string mode, BalanceSettings bal, int freeHints)
        {
            _bal = bal; _givens = p.Givens; Mode = mode; Difficulty = p.Target; GeneratorVersion = SudokuGenerator.GeneratorVersion;
            Board = new PlayBoard(p); Board.CellChanged += i => CellChanged?.Invoke(i);
            MaxMistakes = bal.MaxMistakes; FreeHintsLeft = freeHints;
        }

        GameSession(GameSnapshot s, BalanceSettings bal)
        {
            _bal = bal; _givens = s.puzzle; Mode = s.mode; Difficulty = (Difficulty)s.difficulty; GeneratorVersion = s.generatorVersion;
            Board = new PlayBoard(s.puzzle, s.solution); Board.Restore(s.current, s.notes, s.hintFlags);
            Board.CellChanged += i => CellChanged?.Invoke(i);
            Mistakes = s.mistakes; HintsUsed = s.hintsUsed; FreeHintsLeft = s.freeHintsLeft;
            Elapsed = s.elapsedSec; ReviveUsed = s.reviveUsed; AutoNotesUsed = s.autoNotesUsed; MaxMistakes = bal.MaxMistakes;
            if (MaxMistakes > 0 && Mistakes >= MaxMistakes) State = SessionState.GameOver;
        }

        public static GameSession FromSnapshot(GameSnapshot s, BalanceSettings bal) => new GameSession(s, bal);

        public GameSnapshot ToSnapshot()
        {
            var notes = new int[Geo.Cells];
            for (int i = 0; i < Geo.Cells; i++) notes[i] = Board.Notes[i];
            return new GameSnapshot
            {
                mode = Mode, difficulty = (int)Difficulty, generatorVersion = GeneratorVersion,
                puzzle = _givens, solution = SolutionString(), current = Board.CurrentString(), notes = notes,
                hintFlags = Board.HintString(), mistakes = Mistakes, hintsUsed = HintsUsed, freeHintsLeft = FreeHintsLeft,
                elapsedSec = Elapsed, reviveUsed = ReviveUsed, autoNotesUsed = AutoNotesUsed, savedAtUtcTicks = DateTime.UtcNow.Ticks
            };
        }

        string SolutionString() { var c = new char[Geo.Cells]; for (int i = 0; i < Geo.Cells; i++) c[i] = (char)('0' + Board.Solution[i]); return new string(c); }

        // ───────── 입력 ─────────
        public void Input(int idx, int n)
        {
            if (State != SessionState.Playing || idx < 0 || idx >= Geo.Cells || n < 1 || n > 9) return;
            if (Board.IsLocked(idx)) return;

            if (NoteMode)
            {
                if (Board.IsEmpty(idx)) Execute(new ToggleNoteCommand(idx, n));
                return;
            }
            if (Board.Values[idx] == n) return;

            var cmd = new PlaceNumberCommand(idx, n, false, AutoRemoveNotes);
            Execute(cmd);
            if (cmd.IsCorrect) { ClearHintIfTarget(idx); AfterCorrect(idx); }
            else
            {
                Mistakes++; MistakeMade?.Invoke(Mistakes);
                if (MaxMistakes > 0 && Mistakes >= MaxMistakes) SetState(SessionState.GameOver);
            }
        }

        public void Erase(int idx)
        {
            if (State != SessionState.Playing || idx < 0 || Board.IsLocked(idx)) return;
            if (Board.IsEmpty(idx) && Board.Notes[idx] == 0) return;
            Execute(new EraseCommand(idx));
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            var c = _undo[_undo.Count - 1]; _undo.RemoveAt(_undo.Count - 1);
            c.Undo(Board); return true;
        }

        void Execute(ICommand c)
        {
            c.Do(Board); _undo.Add(c);
            if (_undo.Count > _bal.UndoLimit) _undo.RemoveAt(0);
        }

        void AfterCorrect(int idx)
        {
            foreach (int u in new[] { Geo.Row[idx], 9 + Geo.Col[idx], 18 + Geo.Box[idx] })
                if (Board.IsUnitCorrect(u)) UnitCompleted?.Invoke(u);
            if (Board.IsSolved) SetState(SessionState.Completed);
        }

        // ───────── 힌트 ─────────
        public Hint? FindHint(int selected) => State == SessionState.Playing ? HintFinder.Find(Board, selected) : null;

        /// <summary>1단계: 위치/기법 안내 시작. 힌트 1회(무료 또는 광고)가 여기서 소모된다.</summary>
        public bool StartHint(Hint h, bool free)
        {
            if (State != SessionState.Playing) return false;
            PendingHint = h; HintsUsed++;
            if (free && FreeHintsLeft > 0) FreeHintsLeft--;
            HintStarted?.Invoke(h);
            return true;
        }

        /// <summary>2단계: 안내 중이던 칸에 정답 입력(Undo 불가).</summary>
        public bool RevealPendingHint()
        {
            if (!PendingHint.HasValue || State != SessionState.Playing) return false;
            var h = PendingHint.Value; PendingHint = null;
            new PlaceNumberCommand(h.Index, h.Value, true, AutoRemoveNotes).Do(Board);
            HintApplied?.Invoke(h); HintCleared?.Invoke();
            AfterCorrect(h.Index);
            return true;
        }

        public void CancelPendingHint() { if (PendingHint.HasValue) { PendingHint = null; HintCleared?.Invoke(); } }

        void ClearHintIfTarget(int idx)
        {
            if (PendingHint.HasValue && PendingHint.Value.Index == idx) { PendingHint = null; HintCleared?.Invoke(); }
        }

        /// <summary>한 번에 처리(안내 없이 정답 입력). 1단계 힌트를 끈 설정/테스트용.</summary>
        public bool ApplyHint(Hint h, bool free) => StartHint(h, free) && RevealPendingHint();

        /// <summary>자동 메모: 빈 칸 전체를 후보로 채움. 판당 1회, Undo 가능.</summary>
        public bool FillAutoNotes()
        {
            if (State != SessionState.Playing || AutoNotesUsed) return false;
            Execute(new AutoNotesCommand()); AutoNotesUsed = true;
            return true;
        }

        // ───────── 부활 / 자동 완성 / 시간 ─────────
        public bool TryRevive()
        {
            if (State != SessionState.GameOver || ReviveUsed) return false;
            ReviveUsed = true; Mistakes = Math.Max(0, MaxMistakes - 1); SetState(SessionState.Playing);
            return true;
        }

        public bool CanAutoComplete => State == SessionState.Playing && AutoCompleteService.CanAutoComplete(Board, _bal.AutoCompleteThreshold);

        /// <summary>자동 완성 시작: 시간 확정, 입력 잠금. 이후 AutoFillStep을 순서대로 호출.</summary>
        public void BeginAutoComplete() { if (State == SessionState.Playing) { AutoCompleted = true; _undo.Clear(); SetState(SessionState.AutoCompleting); } }

        public void AutoFillStep(int idx)
        {
            if (State != SessionState.AutoCompleting) return;
            Board.SetValue(idx, Board.Solution[idx]); Board.SetNotes(idx, 0);
            foreach (int u in new[] { Geo.Row[idx], 9 + Geo.Col[idx], 18 + Geo.Box[idx] })
                if (Board.IsUnitCorrect(u)) UnitCompleted?.Invoke(u);
            if (Board.IsSolved) SetState(SessionState.Completed);
        }

        public void Tick(float dt)
        {
            if (State != SessionState.Playing) return;
            int before = (int)Elapsed; Elapsed += dt;
            if ((int)Elapsed != before) SecondTick?.Invoke((int)Elapsed);
        }

        public void Pause() { if (State == SessionState.Playing) SetState(SessionState.Paused); }
        public void Resume() { if (State == SessionState.Paused) SetState(SessionState.Playing); }

        void SetState(SessionState s) { if (State == s) return; State = s; StateChanged?.Invoke(s); }

        public GameResult BuildResult() => new GameResult
        {
            Difficulty = Difficulty, ElapsedSec = Elapsed, Mistakes = Mistakes, HintsUsed = HintsUsed,
            AutoCompleted = AutoCompleted, Daily = IsDaily
        };
    }
}
