using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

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

        // Only next to the object, so a table is fine here.
        public bool IsAboutStandingOn => false;

        // We do not check that the map has objects of this type: a clue does not know the level.
        // LevelValidator reports such mistakes of the level designer.
        public NextToObjectClue(int characterId, string objectTypeId) : base(characterId)
        {
            if (string.IsNullOrWhiteSpace(objectTypeId))
                throw new ArgumentException("Object type id cannot be empty", nameof(objectTypeId));

            ObjectTypeId = objectTypeId;
        }

        protected override bool HasSameData(Clue other)
        {
            return ObjectTypeId == ((NextToObjectClue)other).ObjectTypeId;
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

            // Both answers are final: they depend only on the cell of this character
            // and on the map. Characters placed later can not change them.
            // The rule itself is in ObjectNeighbours, shared with NotNextToObjectClue.
            return ObjectNeighbours.IsNextToObjectType(level, characterPosition, ObjectTypeId)
                ? ClueStatus.Satisfied
                : ClueStatus.Violated;
        }
    }
}
