using System;
namespace Crimedoku.Domain.Grid
{
    public readonly struct GridCell
    {
        public const int NoRoom = 0;
        public GridCellType Type { get; }
        public int RoomId { get; }
        public bool HasRoom => RoomId != NoRoom;

        public GridCell(GridCellType type, int roomId = NoRoom)
        {
            if (roomId < 0)
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room id must be NoRoom (0) or positive");

            Type = type;
            RoomId = roomId;
        }
    }
}
