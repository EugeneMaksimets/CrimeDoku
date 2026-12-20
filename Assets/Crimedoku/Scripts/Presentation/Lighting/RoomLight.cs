using UnityEngine;

namespace Crimedoku.Presentation.Lighting
{
    /// <summary>
    /// The lamp of one room: where it stands and how far its light goes, in cells
    /// (1 cell = 1 unit, the cell (x, y) has its center at the point (x, y)).
    /// </summary>
    public readonly struct RoomLight
    {
        public int RoomId { get; }
        public Vector2 Center { get; }
        public float Radius { get; }

        public RoomLight(int roomId, Vector2 center, float radius)
        {
            RoomId = roomId;
            Center = center;
            Radius = radius;
        }
    }
}
