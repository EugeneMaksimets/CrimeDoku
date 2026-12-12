using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character was NOT in the same room as another character",
    /// for example "was not in one room with Boris".
    /// The opposite of SameRoomAsClue. A separate class, not a flag:
    /// every kind of clue is its own class (see Clue).
    /// The answer depends only on the cells of these two characters.
    /// Characters placed later from the hand can not move them,
    /// so both Satisfied and Violated are final.
    /// </summary>
    public sealed class NotSameRoomAsClue : Clue, IOtherCharacterClue
    {
        // The id of the other character, not its name: the name can change,
        // and the UI takes it by id (one source of truth).
        public int OtherCharacterId { get; }

        // A clue about the character itself can be found without the level, so it is
        // a bug in the code and throws. We do not check that the other character exists
        // or that it is not the victim: a clue does not know the level.
        // LevelValidator reports such mistakes of the level designer.
        public NotSameRoomAsClue(int characterId, string textKey, int otherCharacterId) : base(characterId, textKey)
        {
            // Ids start from 1, 0 means "no character" (see CharacterData).
            if (otherCharacterId <= 0)
                throw new ArgumentOutOfRangeException(nameof(otherCharacterId), "Other character id must be positive");

            // Not "out of range": the id itself is fine, the problem is that it is the same character.
            // ArgumentException takes the message first and the parameter name second.
            if (otherCharacterId == characterId)
                throw new ArgumentException("A clue can not be about the character and itself", nameof(otherCharacterId));

            OtherCharacterId = otherCharacterId;
        }

        protected override bool HasSameData(Clue other)
        {
            return OtherCharacterId == ((NotSameRoomAsClue)other).OtherCharacterId;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            // If either character is still in the hand, we can not say yet:
            // Boris can still come into this room, or go to another one.
            // An unknown other id (not in the level) also gives Unknown: LevelValidator reports it.
            if (!positions.TryGetPosition(CharacterId, out GridPosition characterPosition)
                || !positions.TryGetPosition(OtherCharacterId, out GridPosition otherCharacterPosition))
                return ClueStatus.Unknown;

            GridData grid = level.Grid;

            // Only a broken Solution can have a cell outside the grid (a mistake of the level designer).
            // Broken data never makes a clue true. GetCell throws outside the grid,
            // so this check must be before it.
            if (!grid.IsInside(characterPosition) || !grid.IsInside(otherCharacterPosition))
                return ClueStatus.Violated;

            GridCell characterCell = grid.GetCell(characterPosition);
            GridCell otherCell = grid.GetCell(otherCharacterPosition);

            // A cell without a room is broken data too. This check is MORE important here
            // than in SameRoomAsClue: a cell without a room has RoomId 0, and 0 is never
            // a real room, so without this check "one man in the kitchen, one on a broken
            // cell" would give Satisfied. Broken data must not make the clue true.
            if (!characterCell.HasRoom || !otherCell.HasRoom)
                return ClueStatus.Violated;

            // A character on a Blocked cell (a table) is still in its room.
            // A third person in the room does not matter: the clue is only about these two.
            return characterCell.RoomId != otherCell.RoomId
                ? ClueStatus.Satisfied
                : ClueStatus.Violated;
        }
    }
}
