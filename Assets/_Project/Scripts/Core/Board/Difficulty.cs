namespace Sudoku.Core
{
    public enum Difficulty { Easy = 0, Normal = 1, Hard = 2, Expert = 3 }

    public static class DifficultyInfo
    {
        /// <summary>주어진 칸 하한(목표 = 하한 ~ 하한+5).</summary>
        public static int MinGivens(Difficulty d) => d switch { Difficulty.Easy => 40, Difficulty.Normal => 34, Difficulty.Hard => 28, _ => 22 };

        /// <summary>해당 난이도 생성 시 허용하는 최고 기법.</summary>
        public static Technique Cap(Difficulty d) => d switch
        {
            Difficulty.Easy => Technique.HiddenSingle,
            Difficulty.Normal => Technique.PointingClaiming,
            Difficulty.Hard => Technique.XWing,
            _ => Technique.Swordfish
        };

        /// <summary>풀이에 필요했던 최고 기법 → 난이도 등급.</summary>
        public static Difficulty FromTechnique(Technique hardest)
        {
            if (hardest <= Technique.HiddenSingle) return Difficulty.Easy;
            if (hardest <= Technique.PointingClaiming) return Difficulty.Normal;
            if (hardest <= Technique.XWing) return Difficulty.Hard;
            return Difficulty.Expert;
        }
    }
}
