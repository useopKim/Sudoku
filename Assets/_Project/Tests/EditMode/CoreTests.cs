using System;
using System.Linq;
using NUnit.Framework;
using Sudoku.Core;

namespace Sudoku.Tests
{
    public class SolverTests
    {
        // 널리 알려진 유일해 예제 퍼즐
        const string Known = "530070000600195000098000060800060003400803001700020006060000280000419005000080079";

        [Test] public void KnownPuzzle_HasUniqueSolution() => Assert.AreEqual(1, SudokuSolver.CountSolutions(Grid.Parse(Known)));
        [Test] public void EmptyGrid_HasMultipleSolutions() => Assert.AreEqual(2, SudokuSolver.CountSolutions(new Grid(), 2));

        [Test] public void SolveFirst_ReturnsCompleteValidGrid()
        {
            string sol = SudokuSolver.SolveFirst(Grid.Parse(Known));
            Assert.IsNotNull(sol); Assert.IsTrue(Grid.Parse(sol).IsComplete);
            for (int i = 0; i < 81; i++) if (Known[i] != '0') Assert.AreEqual(Known[i], sol[i]);
        }

        [Test] public void Geo_PeersAre20AndUnique()
        {
            for (int i = 0; i < 81; i++) { Assert.AreEqual(20, Geo.Peers[i].Length); Assert.AreEqual(20, Geo.Peers[i].Distinct().Count()); Assert.IsFalse(Geo.Peers[i].Contains(i)); }
        }

        [Test] public void Grid_Parse_RejectsConflicts() =>
            Assert.Throws<FormatException>(() => Grid.Parse("11" + new string('0', 79)));
    }

    public class GeneratorTests
    {
        [TestCase(Difficulty.Easy)] [TestCase(Difficulty.Normal)] [TestCase(Difficulty.Hard)] [TestCase(Difficulty.Expert)]
        public void Generated_AreUnique_AndNeverHarderThanRequested(Difficulty d)
        {
            for (int k = 0; k < 15; k++)
            {
                var p = SudokuGenerator.Generate(d, new DeterministicRng((ulong)(100 + k)));
                var g = Grid.Parse(p.Givens);
                Assert.AreEqual(1, SudokuSolver.CountSolutions(g), "다중해 퍼즐 생성됨");
                Assert.AreEqual(p.Solution, SudokuSolver.SolveFirst(g));
                Assert.LessOrEqual((int)p.Actual, (int)d, "요청 난이도보다 어려운 퍼즐");
                Assert.AreEqual(p.Actual, DifficultyGrader.Grade(g), "재판정 등급 불일치");
            }
        }

        [Test] public void Easy_IsSolvableBySinglesOnly() =>
            Assert.IsTrue(TechniqueSolver.SolvableBySinglesOnly(Grid.Parse(SudokuGenerator.Generate(Difficulty.Easy, new DeterministicRng(5)).Givens)));

        [Test] public void SameSeed_SamePuzzle()
        {
            var a = SudokuGenerator.Generate(Difficulty.Hard, new DeterministicRng(20261207));
            var b = SudokuGenerator.Generate(Difficulty.Hard, new DeterministicRng(20261207));
            Assert.AreEqual(a.Givens, b.Givens); Assert.AreEqual(a.Solution, b.Solution);
        }

        [Test] public void Rng_IsStableAcrossRuns() // 플랫폼/버전 고정 확인용 기준값
        {
            var r = new DeterministicRng(1); ulong a = r.NextU64(), b = r.NextU64();
            var r2 = new DeterministicRng(1); Assert.AreEqual(a, r2.NextU64()); Assert.AreEqual(b, r2.NextU64());
            Assert.AreNotEqual(a, b);
        }
    }

    public class HintTests
    {
        [Test] public void Hint_MatchesSolution_AndIgnoresWrongCells()
        {
            var p = SudokuGenerator.Generate(Difficulty.Normal, new DeterministicRng(9));
            var b = new PlayBoard(p);
            int e = Enumerable.Range(0, 81).First(i => b.IsEmpty(i));
            b.SetValue(e, b.Solution[e] % 9 + 1);                       // 오답 하나 주입
            var h = HintFinder.Find(b, -1);
            Assert.IsTrue(h.HasValue);
            Assert.AreEqual(b.Solution[h.Value.Index], h.Value.Value);
        }

        [Test] public void Hint_ForSelectedCell_ReturnsItsAnswer()
        {
            var b = new PlayBoard(SudokuGenerator.Generate(Difficulty.Easy, new DeterministicRng(2)));
            int e = Enumerable.Range(0, 81).First(i => b.IsEmpty(i));
            var h = HintFinder.Find(b, e);
            Assert.AreEqual(e, h.Value.Index); Assert.AreEqual(b.Solution[e], h.Value.Value);
        }
    }
}
