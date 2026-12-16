using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character was NOT on an object of type T", for example "did not sit on the sofa".
    /// The exact opposite of OnObjectClue (decision 2026-12-12, variant A):
    /// on an empty cell or on an object of another type the clue is true.
    /// Any object of this type counts, in any room, and any cell of it.
    /// A type nobody can stand on ("did not sit on the table") makes the clue always
    /// true and useless: LevelValidator reports it (ClueOnBlockedObject).
    /// </summary>
    public sealed class NotOnObjectClue : Clue, IObjectTypeClue
    {
        // The Id of the object type, for example "sofa" (MapObjectType.Id).
        // A string, not the MapObjectType object - the same reason as in OnObjectClue.
        public string ObjectTypeId { get; }

        // true, although the clue says "NOT on": it still talks about standing on the object.
        // "Did not sit on the table" is always true, so it tells the player nothing.
        public bool IsAboutStandingOn => true;

        // We do not check that the map has objects of this type, or that a character
        // can stand on this type: a clue does not know the level.
        // LevelValidator reports such mistakes of the level designer.
        public NotOnObjectClue(int characterId, string objectTypeId) : base(characterId)
        {
            if (string.IsNullOrWhiteSpace(objectTypeId))
                throw new ArgumentException("Object type id cannot be empty", nameof(objectTypeId));

            ObjectTypeId = objectTypeId;
        }

        protected override bool HasSameData(Clue other)
        {
            return ObjectTypeId == ((NotOnObjectClue)other).ObjectTypeId;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            // Not on the grid yet (in the hand, or not in the solution): we can not say.
            if (!positions.TryGetPosition(CharacterId, out GridPosition characterPosition))
                return ClueStatus.Unknown;

            // Only a broken Solution can have a cell outside the grid or a cell without a room.
            // Here these checks are important, unlike in OnObjectClue: such a cell usually
            // has no sofa, so without them broken data would give "not on the sofa" = Satisfied.
            // Our rule: broken data never makes a clue true. GetCell throws outside the grid,
            // so IsInside is first.
            if (!level.Grid.IsInside(characterPosition))
                return ClueStatus.Violated;

            if (!level.Grid.GetCell(characterPosition).HasRoom)
                return ClueStatus.Violated;

            // We ask only about the character's own cell.
            // No object on the cell: surely not on a sofa.
            if (!level.TryGetObjectAt(characterPosition, out MapObject mapObject))
                return ClueStatus.Satisfied;

            // Compare the Ids, not the type objects (see OnObjectClue.ObjectTypeId).
            // Both answers are final: the cell of this character is known,
            // and characters placed later can not change what object is on it.
            return mapObject.Type.Id == ObjectTypeId
                ? ClueStatus.Violated
                : ClueStatus.Satisfied;
        }
    }
}
