using System;
using System.Text;

namespace Sudoku.Core
{
    /// <summary>값 배열 + 행/열/박스 사용 마스크. 후보 = ~(row|col|box) &amp; 0x1FF.</summary>
    public sealed class Grid
    {
        public readonly int[] Values = new int[Geo.Cells];
        readonly int[] _row = new int[9], _col = new int[9], _box = new int[9];
        public int Filled { get; private set; }

        public int this[int i] => Values[i];
        public bool IsEmpty(int i) => Values[i] == 0;
        public bool IsComplete => Filled == Geo.Cells;
        public int EmptyCount => Geo.Cells - Filled;

        public ushort Candidates(int i)
        {
            if (Values[i] != 0) return 0;
            return (ushort)(~(_row[Geo.Row[i]] | _col[Geo.Col[i]] | _box[Geo.Box[i]]) & Geo.AllDigits);
        }

        public void Set(int i, int n)
        {
            if (Values[i] != 0) Clear(i);
            if (n == 0) return;
            Values[i] = n; int b = Bits.Bit(n);
            _row[Geo.Row[i]] |= b; _col[Geo.Col[i]] |= b; _box[Geo.Box[i]] |= b; Filled++;
        }

        public void Clear(int i)
        {
            int n = Values[i]; if (n == 0) return;
            int b = ~Bits.Bit(n); Values[i] = 0;
            _row[Geo.Row[i]] &= b; _col[Geo.Col[i]] &= b; _box[Geo.Box[i]] &= b; Filled--;
        }

        public Grid Clone() { var g = new Grid(); for (int i = 0; i < Geo.Cells; i++) if (Values[i] != 0) g.Set(i, Values[i]); return g; }

        /// <summary>81자 문자열("0"=빈칸). 규칙 위반(중복) 입력은 FormatException.</summary>
        public static Grid Parse(string s)
        {
            if (s == null || s.Length != Geo.Cells) throw new FormatException("grid string must be 81 chars");
            var g = new Grid();
            for (int i = 0; i < Geo.Cells; i++)
            {
                int n = s[i] - '0';
                if (n < 0 || n > 9) throw new FormatException("invalid char at " + i);
                if (n == 0) continue;
                if ((g.Candidates(i) & Bits.Bit(n)) == 0) throw new FormatException("conflict at " + i);
                g.Set(i, n);
            }
            return g;
        }

        public override string ToString()
        {
            var sb = new StringBuilder(Geo.Cells);
            for (int i = 0; i < Geo.Cells; i++) sb.Append((char)('0' + Values[i]));
            return sb.ToString();
        }
    }

    /// <summary>셀별 후보 비트마스크(기법 풀이용). 값이 확정된 셀은 0.</summary>
    public sealed class Candidates
    {
        public readonly ushort[] M = new ushort[Geo.Cells];

        public static Candidates From(Grid g)
        {
            var c = new Candidates();
            for (int i = 0; i < Geo.Cells; i++) c.M[i] = g.Candidates(i);
            return c;
        }

        public Candidates Clone() { var c = new Candidates(); Array.Copy(M, c.M, M.Length); return c; }

        public bool Remove(int i, int digit)
        {
            int b = Bits.Bit(digit);
            if ((M[i] & b) == 0) return false;
            M[i] = (ushort)(M[i] & ~b); return true;
        }

        /// <summary>g에 값을 배치하고 이웃 후보에서 제거.</summary>
        public void Place(Grid g, int i, int n)
        {
            g.Set(i, n); M[i] = 0;
            foreach (int p in Geo.Peers[i]) Remove(p, n);
        }
    }
}
