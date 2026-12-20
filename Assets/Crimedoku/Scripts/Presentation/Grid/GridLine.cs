using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// One thin line between two cells of the same room, 1 cell long.
    /// Center is in cells (the cell (x, y) has its center at the point (x, y)).
    /// A horizontal line lies along the X axis: it is between a cell and the cell above it.
    /// RoomId is the room of both cells: the color of the line depends on the floor of this room.
    /// </summary>
    public readonly struct GridLine
    {
        public Vector2 Center { get; }
        public bool IsHorizontal { get; }
        public int RoomId { get; }

        public GridLine(Vector2 center, bool isHorizontal, int roomId)
        {
            Center = center;
            IsHorizontal = isHorizontal;
            RoomId = roomId;
        }
    }
}
