using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character was not in room X", for example "was not in the kitchen".
    /// The opposite of InRoomClue. A separate class, not a flag in InRoomClue:
    /// every kind of clue is its own class (see Clue).
    /// A Blocked cell (a table) belongs to its room too, so a character on a table
    /// in room X is in room X, and this clue is false.
    /// </summary>
    public sealed class NotInRoomClue : Clue, IRoomClue
    {
        // The room the character must NOT be in.
        public int RoomId { get; }

        // For IRoomClue: this clue always names a room, so it is never null.
        // A separate line, so our own RoomId stays a simple int.
        int? IRoomClue.RoomId => RoomId;

        // We do not check that the level has this room: a clue does not know the level.
        // A wrong room id is a mistake of the level designer, LevelValidator reports it.
        // 0 is not allowed: it is GridCell.NoRoom, "not in no room" makes no sense.
        public NotInRoomClue(int characterId, string textKey, int roomId) : base(characterId, textKey)
        {
            if (roomId <= 0)
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room id must be positive");

            RoomId = roomId;
        }

        protected override bool HasSameData(Clue other)
        {
            return RoomId == ((NotInRoomClue)other).RoomId;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            // Not on the grid yet (in the hand, or not in the solution): we can not say.
            if (!positions.TryGetPosition(CharacterId, out GridPosition characterPosition))
                return ClueStatus.Unknown;

            // Only a broken Solution can have a cell outside the grid (a mistake of the level designer).
            // We must check this before GetCell, because GetCell throws outside the grid.
            if (!level.Grid.IsInside(characterPosition))
                return ClueStatus.Violated;

            // A cell without a room is also broken data. This check is important here,
            // unlike in InRoomClue: such a cell has RoomId 0, 0 is never room X,
            // so without this check broken data would give Satisfied.
            // Our rule: broken data never makes a clue true. LevelValidator reports the cell.
            GridCell cell = level.Grid.GetCell(characterPosition);
            if (!cell.HasRoom)
                return ClueStatus.Violated;

            // Both answers are final: they depend only on the cell of this character,
            // and characters placed later can not move it.
            if (cell.RoomId == RoomId)
                return ClueStatus.Violated;

            return ClueStatus.Satisfied;
        }
    }
}
