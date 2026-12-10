namespace Crimedoku.Tests.Domain.TestUtils
{
    /// <summary>
    /// Ready correct levels for tests in different folders
    /// (LevelValidator tests, SolutionChecker tests...).
    /// One correct level for all of them: if the rules change, it is fixed in one place.
    /// It returns a LevelBuilder, not LevelData, so a test can still add or change things
    /// before Build().
    /// </summary>
    internal static class TestLevels
    {
        // A correct level of any size, with a correct solution. For tests where the size changes.
        // Room 2 is the L (0, 0), (1, 0), (0, 1); room 1 is the rest.
        // The victim (1) and character 2 are alone in room 2 on (1, 0) and (0, 1).
        // All other characters stand on the diagonal: (2, 2), (3, 3)...
        // So rows and columns are all different. It works for size 2 too.
        // Size 4 looks like this (y = 0 at the bottom, room number, [character]):
        //     y=3   1   1   1  [4]
        //     y=2   1   1  [3]  1
        //     y=1  [2]  1   1   1
        //     y=0   2  [1]  1   1
        //          x=0 x=1 x=2 x=3
        public static LevelBuilder CreateLShapeLevel(int size)
        {
            (int characterId, int x, int y)[] solution = new (int, int, int)[size];
            solution[0] = (1, 1, 0);
            solution[1] = (2, 0, 1);

            for (int i = 2; i < size; i++)
                solution[i] = (i + 1, i, i);

            return new LevelBuilder(size, size)
                .WithRoom(2, (0, 0), (1, 0), (0, 1))
                .WithBackgroundRoom(1)
                .WithSolution(solution);
        }
    }
}
