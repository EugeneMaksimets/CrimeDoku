using System.Diagnostics;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Solving;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Solving
{
    /// <summary>
    /// Time measurement of UniquenessSolver, not a check of the answer.
    /// [Explicit]: these tests do not run in the normal test run, because they are slow
    /// and their time depends on the computer. Run them by hand (select them in the
    /// Test Runner) and read the times in the output.
    /// No Assert on time: a time limit would fail on a slow computer and pass on a fast one.
    /// Results are written in Architecture, decision "Решатель единственности".
    /// </summary>
    [TestFixture]
    [Explicit("Slow: time measurement, run by hand")]
    [Category("Performance")]
    public class UniquenessSolverPerformanceTests
    {
        // Easy case: every suspect is pinned to one cell (default FakeAtCellClue),
        // so every character has one candidate and the search goes straight down.
        [Test]
        public void Measure_EverySuspectPinned(
            [Range(LevelValidator.MinGridSize, LevelValidator.MaxGridSize)] int size)
        {
            LevelData level = TestLevels.CreateLShapeLevel(size).Build();

            Measure(level, size);
        }

        // Hard case: the clues say nothing (default FakeClue, there is no solution in
        // the level), so every character can stand on every cell. The victim is tried
        // first, on (0, 0) in the kitchen: then row 0 and column 0 are busy, the two
        // other kitchen cells can not be used, and the victim is alone.
        // Before the early victim's room check (CanVictimStillHaveCompany) the whole
        // tree under it was tried: 8x8 took 5.6 minutes. Now every size takes ~0 ms.
        [Test]
        public void Measure_CluesSayNothing(
            [Range(LevelValidator.MinGridSize, LevelValidator.MaxGridSize)] int size)
        {
            LevelData level = new LevelBuilder(size, size)
                .WithRoom(2, (0, 0), (1, 0), (0, 1))
                .WithBackgroundRoom(1)
                .Build();

            Measure(level, size);
        }

        private static void Measure(LevelData level, int size)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            UniquenessResult result = UniquenessSolver.Solve(level);
            stopwatch.Stop();

            TestContext.Progress.WriteLine(
                $"{size}x{size}: {stopwatch.ElapsedMilliseconds} ms, solutions: {result.Solutions.Count}");
        }
    }
}
