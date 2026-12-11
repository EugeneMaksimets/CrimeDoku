using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character was next to an object of type T", for example "stood by the stove".
    /// "Next to" = a neighbour cell North, South, East or West in the same room
    /// (see GridData.GetNeighboursInSameRoom): not on the diagonal, not behind a wall.
    /// Any object of this type counts, and any cell of it (a sofa can take two cells).
    /// Blocked objects count too: "next to the table" is a normal clue.
    /// The cells of the object the character stands on do not count (decision 2026-12-11):
    /// for the player "sat on the sofa" and "sat next to the sofa" are different things.
    /// Another object of the same type next to the character does count.
    /// </summary>
    public sealed class NextToObjectClue : Clue, IObjectTypeClue
    {
        // The Id of the object type, for example "stove" (MapObjectType.Id).
        // A string, not the MapObjectType object - the same reason as in OnObjectClue.
        public string ObjectTypeId { get; }

        // We do not check that the map has objects of this type: a clue does not know the level.
        // LevelValidator reports such mistakes of the level designer.
        public NextToObjectClue(int characterId, string textKey, string objectTypeId) : base(characterId, textKey)
        {
            if (string.IsNullOrWhiteSpace(objectTypeId))
                throw new ArgumentException("Object type id cannot be empty", nameof(objectTypeId));

            ObjectTypeId = objectTypeId;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            // Not on the grid yet (in the hand, or not in the solution): we can not say.
            if (!positions.TryGetPosition(CharacterId, out GridPosition characterPosition))
                return ClueStatus.Unknown;

            // Only a broken Solution can have these two cases (a mistake of the level designer).
            // Here the checks are needed for safety, not only for clarity:
            // GetNeighboursInSameRoom throws outside the grid and on a cell without a room.
            // No room means no neighbours, so the clue is false. LevelValidator reports the cell.
            if (!level.Grid.IsInside(characterPosition))
                return ClueStatus.Violated;

            GridCell cell = level.Grid.GetCell(characterPosition);
            if (!cell.HasRoom)
                return ClueStatus.Violated;

            // Both answers below are final: they depend only on the cell of this character
            // and on the map. Characters placed later can not change them.
            // The object under the character, if there is one. Its own cells are skipped below.
            bool isOnObject = level.TryGetObjectAt(characterPosition, out MapObject characterObject);

            foreach (GridPosition neighbourPosition in level.Grid.GetNeighboursInSameRoom(characterPosition))
            {
                // No object on this neighbour cell.
                if (!level.TryGetObjectAt(neighbourPosition, out MapObject neighbourObject))
                    continue;

                // Another cell of the same sofa the character sits on: this is "on", not "next to".
                // "&&" stops at false, so characterObject (null when not on an object) is not read.
                if (isOnObject && neighbourObject.Id == characterObject.Id)
                    continue;

                // Compare the Ids, not the type objects (see ObjectTypeId).
                // One matching neighbour is enough.
                if (neighbourObject.Type.Id == ObjectTypeId)
                    return ClueStatus.Satisfied;
            }

            // We checked every neighbour, and none of them has an object of this type.
            return ClueStatus.Violated;
        }
    }
}
