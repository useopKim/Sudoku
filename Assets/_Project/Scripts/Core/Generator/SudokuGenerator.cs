namespace Sudoku.Core
{
    public sealed class Puzzle
    {
        public string Givens;          // 81자, 0 = 빈칸
        public string Solution;        // 81자
        public Difficulty Target;      // 요청 난이도
        public Difficulty Actual;      // 재판정된 실제 난이도
        public int GivenCount;
    }

    /// <summary>
    /// 퍼즐 생성: 랜덤 완성판 → 180° 대칭 쌍으로 칸 제거.
    /// 칸 제거는 "목표 난이도 기법 상한(cap) 내에서 풀리는 경우"에만 허용한다.
    /// 논리 풀이가 끝까지 되면 해가 유일함이 보장되므로 별도 유일해 검사가 필요 없다.
    /// </summary>
    public static class SudokuGenerator
    {
        /// <summary>생성 로직을 바꾸면 반드시 올릴 것 (오늘의 도전 결과가 달라지기 때문).</summary>
        public const int GeneratorVersion = 1;

        public static Puzzle Generate(Difficulty target, DeterministicRng rng, int maxAttempts = 60)
        {
            Puzzle best = null;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                var p = TryOnce(target, rng);
                if (best == null || p.Actual > best.Actual || (p.Actual == best.Actual && p.GivenCount < best.GivenCount)) best = p;
                if (p.Actual == target) return p;
            }
            return best;   // 목표 등급 미달 시 가장 근접한 퍼즐 (Expert는 Hard로 떨어질 수 있음)
        }

        static Puzzle TryOnce(Difficulty target, DeterministicRng rng)
        {
            string solution = SudokuSolver.SolveFirst(new Grid(), rng);
            var g = Grid.Parse(solution);
            var cap = DifficultyInfo.Cap(target);
            int goal = DifficultyInfo.MinGivens(target) + rng.Next(6);   // 목표 주어진 칸 수 (하한~하한+5)

            var order = new int[41]; for (int i = 0; i < 41; i++) order[i] = i;
            rng.Shuffle(order);

            foreach (int i in order)
            {
                if (g.Filled <= goal) break;
                int j = 80 - i, vi = g[i], vj = g[j];
                g.Clear(i); if (j != i) g.Clear(j);
                if (!TechniqueSolver.Solve(g, cap).Solved) { g.Set(i, vi); if (j != i) g.Set(j, vj); }
            }

            // 2차 패스: 대칭을 풀고 한 칸씩 더 제거 (Normal 이상에서 상위 기법이 실제로 필요해지도록)
            if (target != Difficulty.Easy)
            {
                var all = new int[Geo.Cells]; for (int i = 0; i < Geo.Cells; i++) all[i] = i;
                rng.Shuffle(all);
                foreach (int i in all)
                {
                    // 목표 칸 수에 도달한 뒤에는 목표 등급이 될 때까지만 추가 제거 (주어진 칸은 참고값, 등급이 우선)
                    if (g.Filled <= goal && (DifficultyGrader.Grade(g) ?? Difficulty.Easy) >= target) break;
                    if (g.IsEmpty(i)) continue;
                    int v = g[i]; g.Clear(i);
                    if (!TechniqueSolver.Solve(g, cap).Solved) g.Set(i, v);
                }
            }

            return new Puzzle
            {
                Givens = g.ToString(), Solution = solution, Target = target,
                Actual = DifficultyGrader.Grade(g) ?? target, GivenCount = g.Filled
            };
        }
    }

    public static class DifficultyGrader
    {
        /// <summary>구현된 모든 기법으로 풀어 필요한 최고 기법으로 등급 산정. 풀리지 않으면 null.</summary>
        public static Difficulty? Grade(Grid puzzle)
        {
            var r = TechniqueSolver.Solve(puzzle, Technique.Swordfish);
            return r.Solved ? DifficultyInfo.FromTechnique(r.Hardest) : (Difficulty?)null;
        }
    }
}
