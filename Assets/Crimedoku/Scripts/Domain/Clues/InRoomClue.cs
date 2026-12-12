using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character was in room X", for example "was in the kitchen".
    /// A Blocked cell (a table) belongs to its room too, so a character on a table
    /// in room X still satisfies this clue. "Can not stand on a table" is a different
    /// rule, and other code reports it.
    /// </summary>
    public sealed class InRoomClue : Clue, IRoomClue
    {
        // The room the character must be in.
        public int RoomId { get; }

        // For IRoomClue: this clue always names a room, so it is never null.
        // A separate line, so our own RoomId stays a simple int.
        int? IRoomClue.RoomId => RoomId;
        
        // We do not check that the level has this room: a clue does not know the level.
        // A wrong room id is a mistake of the level designer, LevelValidator reports it.
        // 0 is not allowed: it is GridCell.NoRoom, "no room" can not be a clue.
        public InRoomClue(int characterId, string textKey, int roomId) : base(characterId, textKey)
        {
            if (roomId <= 0)
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room id must be positive");

            RoomId = roomId;
        }

        protected override bool HasSameData(Clue other)
        {
            return RoomId == ((InRoomClue)other).RoomId;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            // Not on the grid yet (in the hand, or not in the solution): we can not say.
            if (!positions.TryGetPosition(CharacterId, out GridPosition characterPosition))
                return ClueStatus.Unknown;

            // The player can not put a character outside the grid, but a Solution can have
            // such a cell (a mistake of the level designer). Outside the grid there is
            // no room X, so the clue is false. We must check this before GetCell,
            // because GetCell throws outside the grid. LevelValidator reports the cell itself.
            if (!level.Grid.IsInside(characterPosition))
                return ClueStatus.Violated;

            // The grid is the only source of truth about rooms: the cell knows its room.
            GridCell cell = level.Grid.GetCell(characterPosition);

            int characterRoomId = cell.RoomId;

            // Violated is sure here: the cell of this character is already known,
            // and characters placed later can not move it. A cell without a room has
            // RoomId 0, and RoomId of the clue is never 0, so it also gives Violated.
            if (characterRoomId != RoomId)
                return ClueStatus.Violated;

            return ClueStatus.Satisfied;
        }
    }
}
