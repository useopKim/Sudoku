namespace Sudoku.Core
{
    /// <summary>백트래킹(MRV) 솔버. 유일해 검증(CountSolutions)과 랜덤 완성판 생성에 사용.</summary>
    public static class SudokuSolver
    {
        /// <summary>해를 최대 limit개까지 센다. 2 이상이면 다중해.</summary>
        public static int CountSolutions(Grid g, int limit = 2)
        {
            var w = g.Clone(); int count = 0; string first = null;
            Search(w, null, limit, ref count, ref first);
            return count;
        }

        /// <summary>첫 번째 해(81자 문자열). rng를 주면 후보 순서를 섞어 랜덤 해를 만든다. 해가 없으면 null.</summary>
        public static string SolveFirst(Grid g, DeterministicRng rng = null)
        {
            var w = g.Clone(); int count = 0; string first = null;
            Search(w, rng, 1, ref count, ref first);
            return first;
        }

        static void Search(Grid g, DeterministicRng rng, int limit, ref int count, ref string first)
        {
            int idx = -1, best = 10; ushort cand = 0;
            for (int i = 0; i < Geo.Cells; i++)
            {
                if (!g.IsEmpty(i)) continue;
                ushort c = g.Candidates(i); int n = Bits.PopCount(c);
                if (n == 0) return;                       // 모순
                if (n < best) { best = n; idx = i; cand = c; if (n == 1) break; }
            }
            if (idx < 0) { count++; if (first == null) first = g.ToString(); return; }

            var digits = new int[best]; int k = 0;
            for (int d = 1; d <= 9; d++) if ((cand & Bits.Bit(d)) != 0) digits[k++] = d;
            if (rng != null) rng.Shuffle(digits);

            foreach (int d in digits)
            {
                g.Set(idx, d);
                Search(g, rng, limit, ref count, ref first);
                g.Clear(idx);
                if (count >= limit) return;
            }
        }
    }
}
