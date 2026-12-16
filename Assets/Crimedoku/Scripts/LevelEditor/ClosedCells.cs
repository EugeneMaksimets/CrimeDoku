using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Finds the cells where a character can not stand. The map shows a cross there
    /// while the author places the characters.
    /// It is only a help for the eyes: the author can still click such a cell.
    /// The real check of the solution is in LevelValidator.
    /// </summary>
    public static class ClosedCells
    {
        // A cell is closed if nobody can stand on its object (a table),
        // or if another character already stands in the same row or column.
        // "Another" is important: a character does not close its own cell. So a cross on a cell
        // with a character means that this character stands there by mistake.
        public static bool IsClosed(
            LevelDto level,
            IReadOnlyDictionary<string, MapObjectType> objectTypes,
            int x,
            int y)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (objectTypes == null)
                throw new ArgumentNullException(nameof(objectTypes));

            string typeId = LevelObjects.FindAt(level, x, y)?.Type;

            // An unknown type is a mistake in the file, and LevelCheck shows it.
            if (typeId != null && objectTypes.TryGetValue(typeId, out MapObjectType type) && !type.CanStandOn)
                return true;

            int? characterHere = LevelCharacters.FindAt(level, x, y);

            return level.Solution.Any(item => item != null
                && item.CharacterId != characterHere
                && LevelCells.IsInSameLine(item.Cell, x, y));
        }
    }
}
