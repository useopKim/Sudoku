using System;

namespace Sudoku.Core
{
    /// <summary>플레이 중 보드 모델(값/메모/힌트 표시). Unity 비의존 → 이벤트로 View에 통지.</summary>
    public sealed class PlayBoard
    {
        public readonly int[] Solution = new int[Geo.Cells];
        public readonly int[] Values = new int[Geo.Cells];
        public readonly bool[] IsGiven = new bool[Geo.Cells];
        public readonly bool[] IsHint = new bool[Geo.Cells];
        public readonly ushort[] Notes = new ushort[Geo.Cells];

        public event Action<int> CellChanged;

        public PlayBoard(string givens, string solution)
        {
            if (givens.Length != Geo.Cells || solution.Length != Geo.Cells) throw new ArgumentException("81 chars required");
            for (int i = 0; i < Geo.Cells; i++)
            {
                Solution[i] = solution[i] - '0';
                Values[i] = givens[i] - '0';
                IsGiven[i] = Values[i] != 0;
            }
        }

        public PlayBoard(Puzzle p) : this(p.Givens, p.Solution) { }

        public bool IsLocked(int i) => IsGiven[i] || IsHint[i];
        public bool IsEmpty(int i) => Values[i] == 0;
        public bool IsWrong(int i) => Values[i] != 0 && Values[i] != Solution[i];
        public bool IsCorrect(int i) => Values[i] == Solution[i];

        public int EmptyCount { get { int n = 0; for (int i = 0; i < Geo.Cells; i++) if (Values[i] == 0) n++; return n; } }
        public int WrongCount { get { int n = 0; for (int i = 0; i < Geo.Cells; i++) if (IsWrong(i)) n++; return n; } }
        public bool IsSolved { get { for (int i = 0; i < Geo.Cells; i++) if (Values[i] != Solution[i]) return false; return true; } }

        /// <summary>숫자 d가 정답으로 배치된 개수(키패드 잔여/비활성 판정용).</summary>
        public int CorrectCountOf(int d) { int n = 0; for (int i = 0; i < Geo.Cells; i++) if (Values[i] == d && Solution[i] == d) n++; return n; }

        public int CompletedDigitCount { get { int n = 0; for (int d = 1; d <= 9; d++) if (CorrectCountOf(d) == 9) n++; return n; } }

        public bool IsUnitCorrect(int unit)
        {
            foreach (int p in Geo.Units[unit]) if (Values[p] != Solution[p]) return false;
            return true;
        }

        public void SetValue(int i, int v, bool hint = false)
        {
            Values[i] = v; IsHint[i] = hint && v != 0;
            CellChanged?.Invoke(i);
        }

        public void SetNotes(int i, ushort mask) { Notes[i] = mask; CellChanged?.Invoke(i); }

        /// <summary>스냅샷 복원. current: 81자, notes: 81개 마스크, hintFlags: 81자 '0'/'1'.</summary>
        public void Restore(string current, int[] notes, string hintFlags)
        {
            for (int i = 0; i < Geo.Cells; i++)
            {
                if (!IsGiven[i]) Values[i] = current[i] - '0';
                IsHint[i] = hintFlags != null && hintFlags.Length == Geo.Cells && hintFlags[i] == '1';
                Notes[i] = notes != null && notes.Length == Geo.Cells ? (ushort)notes[i] : (ushort)0;
            }
        }

        public Grid ToGrid(bool correctOnly)
        {
            var g = new Grid();
            for (int i = 0; i < Geo.Cells; i++)
                if (Values[i] != 0 && (!correctOnly || Values[i] == Solution[i])) g.Set(i, Values[i]);
            return g;
        }

        public string CurrentString() { var c = new char[Geo.Cells]; for (int i = 0; i < Geo.Cells; i++) c[i] = (char)('0' + Values[i]); return new string(c); }
        public string HintString() { var c = new char[Geo.Cells]; for (int i = 0; i < Geo.Cells; i++) c[i] = IsHint[i] ? '1' : '0'; return new string(c); }
    }
}
