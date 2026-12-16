using System;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Every touched cell goes to the chosen room.
    /// </summary>
    public sealed class RoomBrush : IMapBrush
    {
        private readonly LevelMap _map;
        private readonly int _roomId;

        public RoomBrush(LevelMap map, int roomId)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _roomId = roomId;
        }

        public bool Touch(int x, int y)
        {
            return _map.SetRoomId(x, y, _roomId);
        }
    }
}
