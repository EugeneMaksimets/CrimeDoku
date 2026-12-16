using System;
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

        // Only the characters that stand in different cells: a clue for one of them
        // makes the level better, a clue for the others does not help.
        private static string DescribeDifference(LevelDto level, Solution first, Solution second)
        {
            StringBuilder text = new StringBuilder();
            text.Append("The level has more than one solution. Add a clue for one of these characters:");

            foreach (int characterId in first.CharacterIds)
            {
                first.TryGetPosition(characterId, out GridPosition firstCell);

                if (!second.TryGetPosition(characterId, out GridPosition secondCell) || firstCell == secondCell)
                    continue;

                text.Append($"\n- {LevelNames.OfCharacter(level, characterId)}: "
                    + $"({firstCell.X}, {firstCell.Y}) or ({secondCell.X}, {secondCell.Y})");
            }

            return text.ToString();
        }
    }
}
