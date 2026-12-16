using System.Linq;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Short names for the level editor. The level has only localization keys ("name.anna"),
    /// and a cell of the map is small, so we show the last part of the key ("anna").
    /// </summary>
    public static class LevelNames
    {
        public static string Shorten(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return "?";

            string lastPart = key.Substring(key.LastIndexOf('.') + 1);

            return lastPart.Length > 0 ? lastPart : key;
        }

        // "3 anna". With the id, because the errors of LevelValidator have only ids.
        public static string OfCharacter(LevelDto level, int characterId)
        {
            CharacterDto character = level.Characters.FirstOrDefault(item => item != null && item.Id == characterId);

            return character != null ? $"{characterId} {Shorten(character.NameKey)}" : $"{characterId} ?";
        }

        public static string OfRoom(LevelDto level, int roomId)
        {
            RoomDto room = level.Rooms.FirstOrDefault(item => item != null && item.Id == roomId);

            return room != null ? $"{roomId} {Shorten(room.NameKey)}" : $"{roomId} ?";
        }
    }
}
