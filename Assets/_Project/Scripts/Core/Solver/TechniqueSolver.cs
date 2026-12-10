namespace Sudoku.Core
{
    /// <summary>난이도 사다리. 값이 클수록 어려운 기법. 새 기법은 뒤에 추가하고 Next()의 적용 순서에도 넣는다.</summary>
    public enum Technique
    {
        None = 0,
        NakedSingle = 1,
        HiddenSingle = 2,
        NakedPair = 3,
        PointingClaiming = 4,
        HiddenPair = 5,
        XWing = 6,
        XYWing = 7,
        Swordfish = 8
    }

    public struct SolveStep
    {
        public Technique Tech;
        public int Index;     // 배치 셀, 후보 제거 단계면 -1
        public int Value;
        public int Unit;      // Hidden Single이 성립한 유닛(0~8 행, 9~17 열, 18~26 박스), 그 외 -1
    }

    public sealed class SolveResult
    {
        public bool Solved;
        public Technique Hardest;
        public int Steps;
    }

    /// <summary>사람 방식 풀이. 가장 쉬운 기법부터 적용하고, 사용한 최고 기법을 기록한다.</summary>
    public static class TechniqueSolver
    {
        public static SolveResult Solve(Grid puzzle, Technique max)
        {
            var g = puzzle.Clone(); var c = Candidates.From(g);
            var r = new SolveResult();
            while (!g.IsComplete)
            {
                if (!Next(g, c, max, out var s)) break;
                r.Steps++; if (s.Tech > r.Hardest) r.Hardest = s.Tech;
            }
            r.Solved = g.IsComplete;
            return r;
        }

        public static bool SolvableBySinglesOnly(Grid g) => Solve(g, Technique.HiddenSingle).Solved;

        /// <summary>한 단계 진행(배치 또는 후보 제거). g, c를 직접 변경한다. 진행 불가 시 false.</summary>
        public static bool Next(Grid g, Candidates c, Technique max, out SolveStep step)
        {
            step = default;
            for (int i = 0; i < Geo.Cells; i++)
                if (g.IsEmpty(i) && c.M[i] == 0) return false;       // 모순(후보 소진)

            if (max >= Technique.NakedSingle)
                for (int i = 0; i < Geo.Cells; i++)
                    if (g.IsEmpty(i) && Bits.PopCount(c.M[i]) == 1)
                    { int v = Bits.LowestDigit(c.M[i]); c.Place(g, i, v); step = new SolveStep { Tech = Technique.NakedSingle, Index = i, Value = v, Unit = -1 }; return true; }

            if (max >= Technique.HiddenSingle && HiddenSingle(g, c, out step)) return true;
            if (max >= Technique.NakedPair && NakedPair(c)) { step = Elim(Technique.NakedPair); return true; }
            if (max >= Technique.PointingClaiming && PointingClaiming(c)) { step = Elim(Technique.PointingClaiming); return true; }
            if (max >= Technique.HiddenPair && HiddenPair(c)) { step = Elim(Technique.HiddenPair); return true; }
            if (max >= Technique.XWing && XWing(c)) { step = Elim(Technique.XWing); return true; }
            if (max >= Technique.XYWing && XYWing(c)) { step = Elim(Technique.XYWing); return true; }
            if (max >= Technique.Swordfish && Swordfish(c)) { step = Elim(Technique.Swordfish); return true; }
            return false;
        }

        static SolveStep Elim(Technique t) => new SolveStep { Tech = t, Index = -1, Unit = -1 };

        static bool HiddenSingle(Grid g, Candidates c, out SolveStep step)
        {
            step = default;
            for (int u = 0; u < 27; u++)
                for (int d = 1; d <= 9; d++)
                {
                    int bit = Bits.Bit(d), count = 0, pos = -1;
                    foreach (int p in Geo.Units[u]) if ((c.M[p] & bit) != 0) { count++; pos = p; }
                    if (count == 1) { c.Place(g, pos, d); step = new SolveStep { Tech = Technique.HiddenSingle, Index = pos, Value = d, Unit = u }; return true; }
                }
            return false;
        }

        static bool NakedPair(Candidates c)
        {
            bool changed = false;
            for (int u = 0; u < 27; u++)
            {
                var cells = Geo.Units[u];
                for (int a = 0; a < 9; a++)
                {
                    int ma = c.M[cells[a]]; if (Bits.PopCount(ma) != 2) continue;
                    for (int b = a + 1; b < 9; b++)
                    {
                        if (c.M[cells[b]] != ma) continue;
                        for (int x = 0; x < 9; x++)
                        {
                            if (x == a || x == b) continue;
                            int cx = cells[x];
                            if ((c.M[cx] & ma) != 0) { c.M[cx] = (ushort)(c.M[cx] & ~ma); changed = true; }
                        }
                    }
                }
            }
            return changed;
        }

        static bool PointingClaiming(Candidates c)
        {
            bool changed = false;
            // Pointing: 박스 안 후보가 한 행/열에만 있으면 그 행/열의 박스 밖 후보 제거
            for (int bx = 18; bx < 27; bx++)
                for (int d = 1; d <= 9; d++)
                {
                    int bit = Bits.Bit(d), n = 0, row = -1, col = -1; bool sameRow = true, sameCol = true;
                    foreach (int p in Geo.Units[bx])
                    {
                        if ((c.M[p] & bit) == 0) continue;
                        n++;
                        if (row == -1) { row = Geo.Row[p]; col = Geo.Col[p]; }
                        else { if (Geo.Row[p] != row) sameRow = false; if (Geo.Col[p] != col) sameCol = false; }
                    }
                    if (n < 2) continue;
                    if (sameRow) changed |= EliminateOutsideBox(c, Geo.Units[row], bx - 18, d);
                    if (sameCol) changed |= EliminateOutsideBox(c, Geo.Units[9 + col], bx - 18, d);
                }
            // Claiming: 행/열 안 후보가 한 박스에만 있으면 그 박스의 행/열 밖 후보 제거
            for (int u = 0; u < 18; u++)
                for (int d = 1; d <= 9; d++)
                {
                    int bit = Bits.Bit(d), n = 0, box = -1; bool sameBox = true;
                    foreach (int p in Geo.Units[u])
                    {
                        if ((c.M[p] & bit) == 0) continue;
                        n++;
                        if (box == -1) box = Geo.Box[p]; else if (Geo.Box[p] != box) sameBox = false;
                    }
                    if (n < 2 || !sameBox) continue;
                    foreach (int p in Geo.Units[18 + box])
                    {
                        bool inLine = u < 9 ? Geo.Row[p] == u : Geo.Col[p] == u - 9;
                        if (!inLine && c.Remove(p, d)) changed = true;
                    }
                }
            return changed;
        }

        // line(행/열) 중 박스 box 바깥 셀에서 d 제거
        static bool EliminateOutsideBox(Candidates c, int[] line, int box, int d)
        {
            bool ch = false;
            foreach (int p in line) if (Geo.Box[p] != box && c.Remove(p, d)) ch = true;
            return ch;
        }

        static bool HiddenPair(Candidates c)
        {
            bool changed = false;
            for (int u = 0; u < 27; u++)
            {
                var cells = Geo.Units[u]; var pos = new int[10];
                for (int d = 1; d <= 9; d++)
                    for (int k = 0; k < 9; k++) if ((c.M[cells[k]] & Bits.Bit(d)) != 0) pos[d] |= 1 << k;
                for (int a = 1; a <= 9; a++)
                {
                    if (Bits.PopCount(pos[a]) != 2) continue;
                    for (int b = a + 1; b <= 9; b++)
                    {
                        if (pos[b] != pos[a]) continue;
                        int keep = Bits.Bit(a) | Bits.Bit(b);
                        for (int k = 0; k < 9; k++)
                        {
                            if ((pos[a] & (1 << k)) == 0) continue;
                            int cell = cells[k];
                            if ((c.M[cell] & ~keep) != 0) { c.M[cell] = (ushort)(c.M[cell] & keep); changed = true; }
                        }
                    }
                }
            }
            return changed;
        }

        static bool XWing(Candidates c)
        {
            bool changed = false;
            for (int d = 1; d <= 9; d++)
                for (int pass = 0; pass < 2; pass++)           // 0: 행 기준, 1: 열 기준
                {
                    int bit = Bits.Bit(d); var mask = new int[9];
                    for (int a = 0; a < 9; a++)
                        for (int b = 0; b < 9; b++)
                        {
                            int cell = pass == 0 ? a * 9 + b : b * 9 + a;
                            if ((c.M[cell] & bit) != 0) mask[a] |= 1 << b;
                        }
                    for (int a1 = 0; a1 < 9; a1++)
                    {
                        if (Bits.PopCount(mask[a1]) != 2) continue;
                        for (int a2 = a1 + 1; a2 < 9; a2++)
                        {
                            if (mask[a2] != mask[a1]) continue;
                            for (int b = 0; b < 9; b++)
                            {
                                if ((mask[a1] & (1 << b)) == 0) continue;
                                for (int a = 0; a < 9; a++)
                                {
                                    if (a == a1 || a == a2) continue;
                                    int cell = pass == 0 ? a * 9 + b : b * 9 + a;
                                    if (c.Remove(cell, d)) changed = true;
                                }
                            }
                        }
                    }
                }
            return changed;
        }

        /// <summary>XY-Wing: 피벗{x,y}, 날개A{x,z}·날개B{y,z}(모두 피벗의 이웃) → A와 B가 동시에 보는 칸에서 z 제거.</summary>
        static bool XYWing(Candidates c)
        {
            bool changed = false;
            for (int p = 0; p < Geo.Cells; p++)
            {
                int mp = c.M[p]; if (Bits.PopCount(mp) != 2) continue;
                foreach (int a in Geo.Peers[p])
                {
                    int ma = c.M[a]; if (Bits.PopCount(ma) != 2) continue;
                    int shared = ma & mp; if (Bits.PopCount(shared) != 1) continue;     // 정확히 1개 공유
                    int zBit = ma & ~mp;                                                  // 날개A만의 숫자 z
                    int mbWanted = (mp & ~shared) | zBit;                                 // 날개B = {피벗의 나머지, z}
                    foreach (int b in Geo.Peers[p])
                    {
                        if (b == a || c.M[b] != mbWanted) continue;
                        int z = Bits.LowestDigit(zBit);
                        foreach (int t in Geo.Peers[a])
                            if (t != b && t != p && Geo.AreFriends(t, b) && c.Remove(t, z)) changed = true;
                        if (changed) return true;
                    }
                }
            }
            return changed;
        }

        /// <summary>Swordfish: 숫자 d가 3개 행(열)에서 합쳐 정확히 3개 열(행)에만 있으면 그 열(행)의 다른 행(열) 후보 제거.</summary>
        static bool Swordfish(Candidates c)
        {
            bool changed = false;
            for (int d = 1; d <= 9; d++)
                for (int pass = 0; pass < 2; pass++)           // 0: 행 기준, 1: 열 기준
                {
                    int bit = Bits.Bit(d); var mask = new int[9];
                    for (int a = 0; a < 9; a++)
                        for (int b = 0; b < 9; b++)
                        {
                            int cell = pass == 0 ? a * 9 + b : b * 9 + a;
                            if ((c.M[cell] & bit) != 0) mask[a] |= 1 << b;
                        }
                    for (int a1 = 0; a1 < 9; a1++)
                    {
                        int n1 = Bits.PopCount(mask[a1]); if (n1 < 2 || n1 > 3) continue;
                        for (int a2 = a1 + 1; a2 < 9; a2++)
                        {
                            int n2 = Bits.PopCount(mask[a2]); if (n2 < 2 || n2 > 3) continue;
                            for (int a3 = a2 + 1; a3 < 9; a3++)
                            {
                                int n3 = Bits.PopCount(mask[a3]); if (n3 < 2 || n3 > 3) continue;
                                int union = mask[a1] | mask[a2] | mask[a3];
                                if (Bits.PopCount(union) != 3) continue;
                                for (int b = 0; b < 9; b++)
                                {
                                    if ((union & (1 << b)) == 0) continue;
                                    for (int a = 0; a < 9; a++)
                                    {
                                        if (a == a1 || a == a2 || a == a3) continue;
                                        int cell = pass == 0 ? a * 9 + b : b * 9 + a;
                                        if (c.Remove(cell, d)) changed = true;
                                    }
                                }
                            }
                        }
                    }
                }
            return changed;
        }
    }
}
