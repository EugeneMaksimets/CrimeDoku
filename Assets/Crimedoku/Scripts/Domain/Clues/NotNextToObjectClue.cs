using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character was NOT next to an object of type T",
    /// for example "did not stand next to the stove".
    /// The exact opposite of NextToObjectClue (decision 2026-12-12, variant A):
    /// the same rule from ObjectNeighbours, the opposite answer.
    /// So a character ON the sofa is "not next to the sofa": its own object does not count.
    /// The text template must say "not next to", not "did not come to".
    /// A stove on the diagonal or behind a wall is not "next to", so this clue is true there.
    /// </summary>
    public sealed class NotNextToObjectClue : Clue, IObjectTypeClue
    {
        // The Id of the object type, for example "stove" (MapObjectType.Id).
        // A string, not the MapObjectType object - the same reason as in OnObjectClue.
        public string ObjectTypeId { get; }

        // Only next to the object, so a table is fine here.
        public bool IsAboutStandingOn => false;

        // We do not check that the map has objects of this type: a clue does not know the level.
        // Without such objects this clue is always true and useless:
        // LevelValidator reports it (ClueUnknownObjectType).
        public NotNextToObjectClue(int characterId, string objectTypeId) : base(characterId)
        {
            if (string.IsNullOrWhiteSpace(objectTypeId))
                throw new ArgumentException("Object type id cannot be empty", nameof(objectTypeId));

            ObjectTypeId = objectTypeId;
        }

        protected override bool HasSameData(Clue other)
        {
            return ObjectTypeId == ((NotNextToObjectClue)other).ObjectTypeId;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            // Not on the grid yet (in the hand, or not in the solution): we can not say.
            if (!positions.TryGetPosition(CharacterId, out GridPosition characterPosition))
                return ClueStatus.Unknown;

            // Only a broken Solution can have these two cases (a mistake of the level designer).
            // They are needed for safety: GetNeighboursInSameRoom throws for both.
            // And they are the reason this is not just "!NextToObjectClue": NextTo gives
            // Violated for broken data, and the opposite would be Satisfied.
            // Our rule: broken data never makes a clue true.
            if (!level.Grid.IsInside(characterPosition))
                return ClueStatus.Violated;

            if (!level.Grid.GetCell(characterPosition).HasRoom)
                return ClueStatus.Violated;

            // Both answers are final: they depend only on the cell of this character
            // and on the map. Characters placed later can not change them.
            return ObjectNeighbours.IsNextToObjectType(level, characterPosition, ObjectTypeId)
                ? ClueStatus.Violated
                : ClueStatus.Satisfied;
        }
    }
}
