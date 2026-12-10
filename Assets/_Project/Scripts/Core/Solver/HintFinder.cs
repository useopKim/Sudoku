namespace Sudoku.Core
{
    public struct Hint
    {
        public int Index;
        public int Value;
        /// <summary>이 칸을 확정하기까지 쓴 최고 기법 (None = 정답 공개/폴백).</summary>
        public Technique Technique;
        /// <summary>마지막 단계(칸 확정)에 쓴 기법: NakedSingle / HiddenSingle / None.</summary>
        public Technique Placement;
        /// <summary>Hidden Single이 성립한 유닛(0~8 행, 9~17 열, 18~26 박스). 없으면 -1.</summary>
        public int Unit;
    }

    public static class HintFinder
    {
        /// <summary>
        /// selected가 잠기지 않은 미해결 칸이면 그 칸에 대한 힌트를, 아니면 가장 쉬운 기법으로 풀리는 칸을 찾는다.
        /// 유저 오답/메모는 무시하고 "정답으로 확정된 칸"만으로 후보를 계산한다.
        /// </summary>
        public static Hint? Find(PlayBoard b, int selected = -1)
        {
            bool target = selected >= 0 && !b.IsLocked(selected) && !b.IsCorrect(selected);

            var g = b.ToGrid(correctOnly: true);
            var c = Candidates.From(g);
            var hardest = Technique.None;
            while (!g.IsComplete && TechniqueSolver.Next(g, c, Technique.Swordfish, out var s))
            {
                if (s.Index < 0) { if (s.Tech > hardest) hardest = s.Tech; continue; }
                if (target && s.Index != selected) continue;             // 선택 칸이 확정되는 단계까지 진행
                return new Hint
                {
                    Index = s.Index, Value = s.Value, Placement = s.Tech, Unit = s.Unit,
                    Technique = target ? s.Tech : (s.Tech > hardest ? s.Tech : hardest)
                };
            }

            // 선택 칸을 논리로 확정하지 못함 → 정답만 공개
            if (target) return new Hint { Index = selected, Value = b.Solution[selected], Technique = Technique.None, Placement = Technique.None, Unit = -1 };

            // 폴백: 후보가 가장 적은 미해결 칸의 정답
            int best = -1, bestN = 10;
            var g2 = b.ToGrid(correctOnly: true);
            for (int i = 0; i < Geo.Cells; i++)
            {
                if (b.IsCorrect(i)) continue;
                int n = Bits.PopCount(g2.Candidates(i)); if (n < bestN) { bestN = n; best = i; }
            }
            return best < 0 ? (Hint?)null : new Hint { Index = best, Value = b.Solution[best], Technique = Technique.None, Placement = Technique.None, Unit = -1 };
        }
    }
}
