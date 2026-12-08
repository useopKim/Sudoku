namespace Sudoku.Core
{
    /// <summary>플랫폼 독립 PRNG (SplitMix64 시드 확산 + xorshift64*). UnityEngine.Random/System.Random 대체.</summary>
    public sealed class DeterministicRng
    {
        ulong _s;

        public DeterministicRng(ulong seed)
        {
            // 작은 시드(예: 20261207)도 고르게 퍼지도록 SplitMix64로 확산
            ulong z = seed + 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            _s = z == 0 ? 0x9E3779B97F4A7C15UL : z;
        }

        public ulong NextU64()
        {
            _s ^= _s >> 12; _s ^= _s << 25; _s ^= _s >> 27;
            return _s * 0x2545F4914F6CDD1DUL;
        }

        /// <summary>[0, max)</summary>
        public int Next(int max) => (int)((NextU64() >> 11) % (ulong)max);

        public void Shuffle<T>(T[] a)
        {
            for (int i = a.Length - 1; i > 0; i--) { int j = Next(i + 1); var t = a[i]; a[i] = a[j]; a[j] = t; }
        }
    }
}
