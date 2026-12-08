using System.Collections.Generic;

namespace Sudoku.Game
{
    /// <summary>테마 해금 규칙: 레벨 달성 시 자동 해금 (등급 해금 표: Silver=다크, Gold=우드).</summary>
    public static class ThemeRules
    {
        public static readonly (string id, int level)[] Table =
        {
            ("light", 1), ("dark", 6), ("pastel", 10), ("wood", 16), ("hanji", 20)
        };

        public static int RequiredLevel(string id)
        {
            foreach (var t in Table) if (t.id == id) return t.level;
            return int.MaxValue;
        }

        public static bool IsUnlocked(UserProgressData p, string id) => p.unlockedThemes.Contains(id);

        /// <summary>해당 레벨에서 새로 해금된 테마 id 목록 (진행 데이터에 즉시 반영).</summary>
        public static List<string> UnlockByLevel(UserProgressData p, int level)
        {
            var added = new List<string>();
            foreach (var t in Table)
                if (level >= t.level && !p.unlockedThemes.Contains(t.id)) { p.unlockedThemes.Add(t.id); added.Add(t.id); }
            return added;
        }
    }
}
