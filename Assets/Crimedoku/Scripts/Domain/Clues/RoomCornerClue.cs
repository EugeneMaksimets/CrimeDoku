using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character stood in a corner of room X" or, with no room,
    /// "in a corner of his room" (any room). What a corner is: see GridData.IsRoomCorner.
    /// Not the corner of the map: that is MapCornerClue.
    /// The opposite clue is NotRoomCornerClue.
    /// </summary>
    public sealed class RoomCornerClue : Clue, IRoomClue
    {
        // The room of the corner, or null = "a corner of any room, where he stood".
        public int? RoomId { get; }

        // roomId is optional: without it the clue is "in a corner of his room".
        // We do not check that the level has this room: a clue does not know the level.
        // A wrong room id is a mistake of the level designer, LevelValidator reports it.
        // 0 is not allowed: it is GridCell.NoRoom. "No room" is null, not 0.
        public RoomCornerClue(int characterId, string textKey, int? roomId = null) : base(characterId, textKey)
        {
            if (roomId <= 0)
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room id must be positive");

            RoomId = roomId;
        }

        // null == null is true: two "in a corner of my room" clues are the same.
        protected override bool HasSameData(Clue other)
        {
            return RoomId == ((RoomCornerClue)other).RoomId;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            // Not on the grid yet (in the hand, or not in the solution): we can not say.
            if (!positions.TryGetPosition(CharacterId, out GridPosition characterPosition))
                return ClueStatus.Unknown;

            GridData grid = level.Grid;

            // Only a broken Solution can have a cell outside the grid.
            // Broken data never makes a clue true. GetCell throws outside the grid.
            if (!grid.IsInside(characterPosition))
                return ClueStatus.Violated;

            // A cell without a room is broken data too, and IsRoomCorner throws for it.
            GridCell cell = grid.GetCell(characterPosition);
            if (!cell.HasRoom)
                return ClueStatus.Violated;

            // The room is named, and he is in another room: not in ITS corner.
            // RoomId.HasValue first: with no room any room is good.
            if (RoomId.HasValue && cell.RoomId != RoomId.Value)
                return ClueStatus.Violated;

            // All answers are final: they depend only on the cell of this character
            // and on the walls, and the walls never change.
            return grid.IsRoomCorner(characterPosition)
                ? ClueStatus.Satisfied
                : ClueStatus.Violated;
        }
    }
}
