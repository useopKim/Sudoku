using Sudoku.Core;

namespace Sudoku.UI
{
    /// <summary>힌트 1단계 안내 문구. 키가 없으면 한국어 기본 문구 사용.</summary>
    public static class HintText
    {
        public static string TechniqueName(Technique t) => Loc.T("tech_" + t.ToString().ToLowerInvariant(), t.ToString());

        public static string Build(Hint h)
        {
            string digit = h.Value.ToString();
            string main;
            switch (h.Placement)
            {
                case Technique.NakedSingle:
                    main = Loc.Fmt("hint_naked_single", "강조된 칸에는 {0} 외에 들어갈 숫자가 없어요.", digit); break;
                case Technique.HiddenSingle:
                    main = h.Unit < 9 ? Loc.Fmt("hint_hidden_row", "이 가로줄에서 {0}을(를) 넣을 수 있는 칸은 강조된 칸뿐이에요.", digit)
                         : h.Unit < 18 ? Loc.Fmt("hint_hidden_col", "이 세로줄에서 {0}을(를) 넣을 수 있는 칸은 강조된 칸뿐이에요.", digit)
                         : Loc.Fmt("hint_hidden_box", "이 3×3 칸에서 {0}을(를) 넣을 수 있는 칸은 강조된 칸뿐이에요.", digit);
                    break;
                default:
                    return h.Technique >= Technique.NakedPair
                        ? Loc.Fmt("hint_advanced", "후보를 줄여 가야 풀리는 칸이에요. 필요한 기법: {0}", TechniqueName(h.Technique))
                        : Loc.T("hint_generic", "강조된 칸을 먼저 살펴보세요.");
            }
            if (h.Technique >= Technique.NakedPair)           // 싱글 앞에 후보 제거 기법이 필요했던 경우
                main += "\n" + Loc.Fmt("hint_prereq", "단, 먼저 {0} 기법으로 후보를 줄여야 보여요.", TechniqueName(h.Technique));
            return main;
        }
    }
}
