namespace Sudoku.Core
{
    /// <summary>9x9 격자 기하 테이블. 셀 인덱스 0..80, row=i/9, col=i%9.</summary>
    public static class Geo
    {
        public const int Size = 9;
        public const int Cells = 81;
        public const ushort AllDigits = 0x1FF;           // bit n-1 = 숫자 n

        public static readonly int[] Row = new int[Cells];
        public static readonly int[] Col = new int[Cells];
        public static readonly int[] Box = new int[Cells];
        /// <summary>0~8 행, 9~17 열, 18~26 박스. 각 유닛은 셀 인덱스 9개.</summary>
        public static readonly int[][] Units = new int[27][];
        /// <summary>각 셀의 이웃 20칸(행/열/박스 중복 제거).</summary>
        public static readonly int[][] Peers = new int[Cells][];

        /// <summary>서로 다른 두 셀이 같은 행/열/박스에 있는가.</summary>
        public static bool AreFriends(int i, int j) => i != j && (Row[i] == Row[j] || Col[i] == Col[j] || Box[i] == Box[j]);

        static Geo()
        {
            for (int i = 0; i < Cells; i++)
            {
                Row[i] = i / 9; Col[i] = i % 9; Box[i] = (i / 27) * 3 + (i % 9) / 3;
            }
            for (int u = 0; u < 27; u++) Units[u] = new int[9];
            for (int i = 0; i < Cells; i++)
            {
                Units[Row[i]][Col[i]] = i;
                Units[9 + Col[i]][Row[i]] = i;
                Units[18 + Box[i]][(Row[i] % 3) * 3 + Col[i] % 3] = i;
            }
            for (int i = 0; i < Cells; i++)
            {
                var seen = new bool[Cells]; var list = new int[20]; int n = 0;
                foreach (int u in new[] { Row[i], 9 + Col[i], 18 + Box[i] })
                    foreach (int p in Units[u])
                        if (p != i && !seen[p]) { seen[p] = true; list[n++] = p; }
                Peers[i] = list;
            }
        }
    }

    /// <summary>비트마스크 유틸 (Unity .NET Standard 2.1에는 BitOperations가 없음).</summary>
    public static class Bits
    {
        public static int PopCount(int v) { int c = 0; while (v != 0) { v &= v - 1; c++; } return c; }
        /// <summary>최하위 비트의 숫자(1..9). v==0이면 0.</summary>
        public static int LowestDigit(int v) { if (v == 0) return 0; int d = 1; while ((v & 1) == 0) { v >>= 1; d++; } return d; }
        public static int Bit(int digit) => 1 << (digit - 1);
    }
}
