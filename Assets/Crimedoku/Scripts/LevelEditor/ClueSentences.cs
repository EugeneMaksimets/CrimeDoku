using System;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Writes a clue in simple words, close to what the player will read: "Stood on the bed."
    /// It is only for the author of the level. The game will have its own localized texts later.
    /// A field that is not chosen yet is shown as "?", so the author sees what is missing.
    /// </summary>
    public static class ClueSentences
    {
        private const string Unknown = "?";

        public static string Describe(LevelDto level, ClueDto clue)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (clue == null)
                throw new ArgumentNullException(nameof(clue));

            string room = clue.RoomId.HasValue ? $"the {RoomName(level, clue.RoomId.Value)}" : Unknown;
            string anyRoom = clue.RoomId.HasValue ? room : "the room";
            string item = string.IsNullOrEmpty(clue.ObjectType) ? Unknown : $"the {ObjectName(clue.ObjectType)}";
            string other = clue.OtherCharacterId.HasValue ? CharacterName(level, clue.OtherCharacterId.Value) : Unknown;

            switch (clue.Type)
            {
                case "inRoom":
                    return $"Was in {room}.";
                case "notInRoom":
                    return $"Was not in {room}.";
                case "aloneInRoom":
                    return "Was alone in the room.";
                case "notAloneInRoom":
                    return "Was not alone in the room.";
                case "roomCorner":
                    return $"Stood in a corner of {anyRoom}.";
                case "notRoomCorner":
                    return $"Did not stand in a corner of {anyRoom}.";
                case "onObject":
                    return $"Stood on {item}.";
                case "notOnObject":
                    return $"Did not stand on {item}.";
                case "nextToObject":
                    return $"Stood next to {item}.";
                case "notNextToObject":
                    return $"Did not stand next to {item}.";
                case "sameRoomAs":
                    return $"Was in the same room as {other}.";
                case "notSameRoomAs":
                    return $"Was not in the same room as {other}.";
                case "directionFromCharacter":
                    return $"Was {DirectionWord(clue.Direction)} of {other}.";
                case "mapSide":
                    return $"Was in {MapSide(clue.Direction)}.";
                case "mapCorner":
                    return "Stood in a corner of the map.";
                case "mapEdge":
                    return "Stood at the edge of the map.";
                default:
                    return $"Unknown clue \"{clue.Type}\".";
            }
        }

        // "coffee_table" -> "coffee table".
        public static string ObjectName(string objectType)
        {
            return objectType.Replace('_', ' ');
        }

        // The player sees names, not ids: "anna", not "3 anna".
        private static string CharacterName(LevelDto level, int characterId)
        {
            CharacterDto character = level.Characters.FirstOrDefault(item => item != null && item.Id == characterId);

            return character != null ? LevelNames.Shorten(character.NameKey) : Unknown;
        }

        private static string RoomName(LevelDto level, int roomId)
        {
            RoomDto room = level.Rooms.FirstOrDefault(item => item != null && item.Id == roomId);

            return room != null ? LevelNames.Shorten(room.NameKey) : Unknown;
        }

        private static string DirectionWord(Direction? direction)
        {
            return direction.HasValue ? direction.Value.ToString().ToLowerInvariant() : Unknown;
        }

        // The North is on top of the map, so the player thinks in "top" and "left".
        private static string MapSide(Direction? direction)
        {
            switch (direction)
            {
                case Direction.North:
                    return "the top row";
                case Direction.South:
                    return "the bottom row";
                case Direction.West:
                    return "the leftmost column";
                case Direction.East:
                    return "the rightmost column";
                default:
                    return Unknown;
            }
        }
    }
}
