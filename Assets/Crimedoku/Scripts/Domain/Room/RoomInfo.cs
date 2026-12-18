using System;

namespace Crimedoku.Domain.Room
{
    /// <summary>
    /// The name and the floor of a room, found by the room id.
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

        // The id of the floor picture in the floor catalog, for example "dark_brown_oak".
        // Only the picture uses it, the rules of the game never read it.
        // null means "no floor is set": the game then draws the default floor,
        // so old levels without floors still work.
        // Domain does not know the catalog, so it does not check that this id exists:
        // a test checks it for all levels of the game.
        public string FloorId { get; }

        public RoomInfo(int roomId, string nameKey, string floorId = null)
        {
            if (roomId <= 0)
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room id must be positive");

            if (string.IsNullOrWhiteSpace(nameKey))
                throw new ArgumentException("Room name key cannot be empty", nameof(nameKey));

            // null is allowed (no floor), but "" or "  " is not a real id: it is a mistake
            // in the file, like an empty name key. If we turned it into null, the room would
            // silently get the default floor, and nobody would see the mistake.
            if (floorId != null && string.IsNullOrWhiteSpace(floorId))
                throw new ArgumentException("Floor id cannot be empty, use null for no floor", nameof(floorId));

            RoomId = roomId;
            NameKey = nameKey;
            FloorId = floorId;
        }
    }
}
