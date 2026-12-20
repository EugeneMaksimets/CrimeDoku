using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Solving;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Explains the answer of UniquenessSolver to the author of the level.
    /// </summary>
    public static class SolverReport
    {
        public static string CreateText(LevelDto level, UniquenessResult result)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (result == null)
                throw new ArgumentNullException(nameof(result));

            if (result.IsUnique)
                return "The level has exactly one solution. It is ready.";

            if (result.Solutions.Count == 0)
                return "The level has no solution: the clues contradict each other.";

            return DescribeDifference(level, result.Solutions[0], result.Solutions[1]);
        }

        /// <summary>
        /// The cells where the first two solutions are different: both cells of every character
        /// that stands in different places. Empty if there is only one solution or none.
        /// The editor map puts a frame on these cells.
        /// </summary>
        public static IReadOnlyList<GridPosition> FindDifferentCells(UniquenessResult result)
        {
            if (result == null)
                throw new ArgumentNullException(nameof(result));

            List<GridPosition> cells = new List<GridPosition>();

            if (result.Solutions.Count < 2)
                return cells;

            foreach (var (_, firstCell, secondCell) in FindDifferences(result.Solutions[0], result.Solutions[1]))
            {
                cells.Add(firstCell);
                cells.Add(secondCell);
            }

            return cells;
        }

        // Only the characters that stand in different cells: a clue for one of them
        // makes the level better, a clue for the others does not help.
        private static string DescribeDifference(LevelDto level, Solution first, Solution second)
        {
            StringBuilder text = new StringBuilder();
            text.Append("The level has more than one solution. Add a clue for one of these characters:");

            foreach ((int characterId, GridPosition firstCell, GridPosition secondCell) in FindDifferences(first, second))
            {
                text.Append($"\n- {LevelNames.OfCharacter(level, characterId)}: "
                    + $"({firstCell.X}, {firstCell.Y}) or ({secondCell.X}, {secondCell.Y})");
            }

            text.Append("\nOn the map these cells have a pink frame.");

            return text.ToString();
        }

        private static IEnumerable<(int characterId, GridPosition firstCell, GridPosition secondCell)> FindDifferences(
            Solution first,
            Solution second)
        {
            foreach (int characterId in first.CharacterIds)
            {
                first.TryGetPosition(characterId, out GridPosition firstCell);

                if (second.TryGetPosition(characterId, out GridPosition secondCell) && firstCell != secondCell)
                    yield return (characterId, firstCell, secondCell);
            }
        }
    }
}
