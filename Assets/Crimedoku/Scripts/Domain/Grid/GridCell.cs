namespace Crimedoku.Domain.Grid
{
    public readonly struct GridCell
    {
        public const int NoRoom = -1;
        public GridCellType Type { get; }
        public int RoomId { get; }
        public bool HasRoom => RoomId != NoRoom;

        public GridCell(GridCellType type, int roomId = NoRoom)
        {
            Type = type;
            RoomId = roomId;
        }
    }
}