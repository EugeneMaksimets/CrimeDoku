using System;
namespace Crimedoku.Domain.Grid
{
    /// <summary>
    /// One square of the map: which room it belongs to (RoomId).
    /// The cell does not know what stands on it: objects (sofa, table...) are stored
    /// in LevelData, and LevelData.IsBlocked says if a character can stand here.
    /// The cell does not know its own position - its position is its index in GridData.
    /// </summary>
    public readonly struct GridCell
    {
        // 0 means "this cell is not in any room".
        // We use 0 on purpose: C# fills new arrays with default values (all zeros),
        // so "new GridCell[5, 5]" is automatically a grid with no rooms.
        // Because of this, real room ids start from 1.
        public const int NoRoom = 0;

        public int RoomId { get; }
        public bool HasRoom => RoomId != NoRoom;

        public GridCell(int roomId)
        {
            if (roomId < 0)
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room id must be NoRoom (0) or positive");

            RoomId = roomId;
        }
    }
}
