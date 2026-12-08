using System;

namespace Crimedoku.Domain.Room
{
    /// <summary>
    /// The name of a room, found by the room id.
    /// It is separate from RoomData on purpose: RoomData is built from the grid and knows
    /// only the cells, but the name comes from the level data. RoomInfo has no cells,
    /// so the cells of a room are stored only in the grid (one source of truth).
    /// </summary>
    public sealed class RoomInfo
    {
        // Always 1 or more: 0 means "no room" (see GridCell.NoRoom), and "no room" has no name.
        public int RoomId { get; }

        // This is a localization key, not the text itself, like BiographyKey of a character.
        // For example "room.kitchen". Two bedrooms can have different keys:
        // "room.bedroom_anna" and "room.bedroom_boris".
        public string NameKey { get; }

        public RoomInfo(int roomId, string nameKey)
        {
            if (roomId <= 0)
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room id must be positive");

            if (string.IsNullOrWhiteSpace(nameKey))
                throw new ArgumentException("Room name key cannot be empty", nameof(nameKey));

            RoomId = roomId;
            NameKey = nameKey;
        }
    }
}
