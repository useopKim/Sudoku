using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Sudoku.Core;

namespace Sudoku.Game
{
    /// <summary>난이도별 사전 생성 풀. "새 게임"을 즉시 시작하기 위해 백그라운드에서 미리 만들어 둔다.</summary>
    public sealed class PuzzlePool
    {
        readonly ConcurrentQueue<Puzzle>[] _q = { new ConcurrentQueue<Puzzle>(), new ConcurrentQueue<Puzzle>(), new ConcurrentQueue<Puzzle>(), new ConcurrentQueue<Puzzle>() };
        readonly int[] _filling = new int[4];
        readonly int _target;
        static int _seedCounter;

        public PuzzlePool(int targetPerDifficulty = 2) { _target = targetPerDifficulty; }

        static DeterministicRng NewRng() =>
            new DeterministicRng((ulong)DateTime.UtcNow.Ticks ^ ((ulong)System.Threading.Interlocked.Increment(ref _seedCounter) * 0x9E3779B97F4A7C15UL));

        /// <summary>풀에 있으면 즉시, 없으면 백그라운드 생성 후 반환.</summary>
        public async Task<Puzzle> TakeAsync(Difficulty d)
        {
            Puzzle p;
            if (!_q[(int)d].TryDequeue(out p)) p = await Task.Run(() => SudokuGenerator.Generate(d, NewRng()));
            Warmup(d);
            return p;
        }

        public void Warmup(Difficulty d)
        {
            int i = (int)d;
            if (_q[i].Count >= _target || System.Threading.Interlocked.Exchange(ref _filling[i], 1) == 1) return;
            Task.Run(() =>
            {
                try { while (_q[i].Count < _target) _q[i].Enqueue(SudokuGenerator.Generate(d, NewRng())); }
                finally { System.Threading.Interlocked.Exchange(ref _filling[i], 0); }
            });
        }

        public void WarmupAll() { foreach (Difficulty d in Enum.GetValues(typeof(Difficulty))) Warmup(d); }
    }
}
