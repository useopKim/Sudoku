using System.Collections.Generic;
using Sudoku.Core;

namespace Sudoku.Game
{
    public static class AutoCompleteService
    {
        /// <summary>오답 없음 + (빈칸 ≤ 임계치 또는 8종 완성) + 싱글만으로 끝까지 풀림. 입력 이벤트마다 1회만 호출해 캐시할 것.</summary>
        public static bool CanAutoComplete(PlayBoard b, int threshold)
        {
            if (b.WrongCount > 0) return false;
            int empty = b.EmptyCount;
            if (empty == 0) return false;
            if (!(empty <= threshold || b.CompletedDigitCount >= 8)) return false;
            return TechniqueSolver.SolvableBySinglesOnly(b.ToGrid(correctOnly: true));
        }

        /// <summary>도미노 연출 순서(행 우선)로 채울 칸 목록.</summary>
        public static List<int> Plan(PlayBoard b)
        {
            var list = new List<int>();
            for (int i = 0; i < Geo.Cells; i++) if (b.Values[i] != b.Solution[i]) list.Add(i);
            return list;
        }
    }
}
