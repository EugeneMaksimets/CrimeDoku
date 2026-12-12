using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// The rule "the cell is next to an object of type T", in one place.
    /// NextToObjectClue and NotNextToObjectClue both use it, so "not next to"
    /// is always the exact opposite of "next to" (decision 2026-12-12, variant A).
    /// Internal: it is a part of the clues, other code asks the clues.
    /// </summary>
    internal static class ObjectNeighbours
    {
        // "Next to" = a neighbour cell North, South, East or West in the same room
        // (see GridData.GetNeighboursInSameRoom): not on the diagonal, not behind a wall.
        // Any object of this type counts, and any cell of it (a sofa can take two cells).
        // Blocked objects count too: "next to the table" is a normal clue.
        // The cells of the object the character stands on do not count (decision 2026-12-11):
        // for the player "sat on the sofa" and "sat next to the sofa" are different things.
        // Another object of the same type next to the character does count.
        // The caller must check first that the position is inside the grid and has a room:
        // GetNeighboursInSameRoom throws for both.
        public static bool IsNextToObjectType(LevelData level, GridPosition position, string objectTypeId)
        {
            // The object under the character, if there is one. Its own cells are skipped below.
            bool isOnObject = level.TryGetObjectAt(position, out MapObject ownObject);

            foreach (GridPosition neighbourPosition in level.Grid.GetNeighboursInSameRoom(position))
            {
                // No object on this neighbour cell.
                if (!level.TryGetObjectAt(neighbourPosition, out MapObject neighbourObject))
                    continue;

                // Another cell of the same sofa the character sits on: this is "on", not "next to".
                // "&&" stops at false, so ownObject (null when not on an object) is not read.
                if (isOnObject && neighbourObject.Id == ownObject.Id)
                    continue;

                // Compare the type Ids, not the type objects (see OnObjectClue.ObjectTypeId).
                // One matching neighbour is enough.
                if (neighbourObject.Type.Id == objectTypeId)
                    return true;
            }

            // We checked every neighbour, and none of them has an object of this type.
            return false;
        }
    }
}
