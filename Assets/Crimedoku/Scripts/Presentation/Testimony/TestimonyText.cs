using System;
using System.Collections.Generic;
using System.Text;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;
using Crimedoku.Presentation.Hand;
using Crimedoku.Presentation.Texts;

namespace Crimedoku.Presentation.Testimony
{
    /// <summary>
    /// Makes the text of the testimony card: all clues of one character in one sentence,
    /// for example "Was in the kitchen and stood next to the stove."
    /// Every kind of clue gives one piece of the sentence, so the text can never say
    /// something different from the rule of the clue.
    /// The texts are temporary English, like CharacterNames: they go to the translations later.
    /// It lives outside the card view, so it can be tested without a scene.
    /// </summary>
    public static class TestimonyText
    {
        // The victim has no clues. The card tells the player the rule of the win instead.
        private const string VictimText = "Was alone with the killer.";

        public static string ToTemporaryText(LevelData level, int characterId)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            // The card takes ids only from this level, so a missing one is a bug.
            if (!level.TryGetCharacter(characterId, out CharacterData character))
                throw new InvalidOperationException($"Character {characterId} is not in the level.");

            if (character.Role == CharacterRole.Victim)
                return VictimText;

            List<string> phrases = new List<string>();

            // In the order of the level file, so the author decides the order of the pieces.
            foreach (Clue clue in level.Clues)
            {
                if (clue.CharacterId != characterId)
                    continue;

                phrases.Add(DescribeClue(level, clue));
            }

            // LevelValidator does not let a suspect stay without clues (rule 17),
            // so an empty card is a bug, not a level to show.
            if (phrases.Count == 0)
                throw new InvalidOperationException($"Character {characterId} has no clues.");

            return JoinPhrases(phrases);
        }

        // One piece of the sentence, with a small first letter: JoinPhrases makes the first one big.
        private static string DescribeClue(LevelData level, Clue clue)
        {
            switch (clue)
            {
                case InRoomClue c:
                    return $"was in the {RoomName(level, c.RoomId)}";

                case NotInRoomClue c:
                    return $"was not in the {RoomName(level, c.RoomId)}";

                case AloneInRoomClue:
                    return "was alone in the room";

                case NotAloneInRoomClue:
                    return "was not alone in the room";

                case RoomCornerClue c:
                    return $"stood in a corner of {RoomPhrase(level, c.RoomId)}";

                case NotRoomCornerClue c:
                    return $"did not stand in a corner of {RoomPhrase(level, c.RoomId)}";

                case OnObjectClue c:
                    return $"stood on the {ObjectName(c.ObjectTypeId)}";

                case NotOnObjectClue c:
                    return $"did not stand on the {ObjectName(c.ObjectTypeId)}";

                case NextToObjectClue c:
                    return $"stood next to the {ObjectName(c.ObjectTypeId)}";

                case NotNextToObjectClue c:
                    return $"did not stand next to the {ObjectName(c.ObjectTypeId)}";

                case SameRoomAsClue c:
                    return $"was in the same room as {CharacterName(level, c.OtherCharacterId)}";

                case NotSameRoomAsClue c:
                    return $"was not in the same room as {CharacterName(level, c.OtherCharacterId)}";

                case DirectionFromCharacterClue c:
                    return $"was {DirectionName(c.Direction)} of {CharacterName(level, c.OtherCharacterId)}";

                case MapSideClue c:
                    return $"was in {MapSideName(c.Side)}";

                case MapCornerClue:
                    return "stood in a corner of the map";

                case MapEdgeClue:
                    return "stood at the edge of the map";

                // A new kind of clue without a piece here is a bug, so we throw and do not
                // show an empty card. A test checks every kind from ClueRegistry.
                default:
                    throw new ArgumentOutOfRangeException(nameof(clue), clue.GetType(), "Unknown clue type.");
            }
        }

        // The English rule: "A.", "A and B.", "A, B and C."
        // Other languages join the pieces in their own way, so this goes to the translations too.
        private static string JoinPhrases(IReadOnlyList<string> phrases)
        {
            StringBuilder result = new StringBuilder();

            for (int i = 0; i < phrases.Count; i++)
            {
                if (i > 0)
                {
                    if (i == phrases.Count - 1)
                        result.Append(" and ");
                    else
                        result.Append(", ");
                }

                result.Append(phrases[i]);
            }

            result[0] = char.ToUpperInvariant(result[0]);
            result.Append('.');

            return result.ToString();
        }

        // LevelValidator checks that every room has a name (rule 25), so a missing one is a bug.
        private static string RoomName(LevelData level, int roomId)
        {
            if (!level.TryGetRoomInfo(roomId, out RoomInfo roomInfo))
                throw new InvalidOperationException($"Room {roomId} has no room info.");

            return TemporaryWords.FromKey(roomInfo.NameKey);
        }

        // A corner clue can have no room: then it is about the room where the character stands.
        private static string RoomPhrase(LevelData level, int? roomId)
        {
            return roomId.HasValue ? $"the {RoomName(level, roomId.Value)}" : "the room";
        }

        private static string ObjectName(string objectTypeId)
        {
            return TemporaryWords.FromKey(objectTypeId);
        }

        // The same name as on the hand card, so the card and the hand always agree.
        private static string CharacterName(LevelData level, int characterId)
        {
            if (!level.TryGetCharacter(characterId, out CharacterData character))
                throw new InvalidOperationException($"Character {characterId} is not in the level.");

            return CharacterNames.ToTemporaryText(character.NameKey);
        }

        // Words, not direction.ToString(): a new name in the enum must not change
        // the text of the player, and the words go to the translations later.
        private static string DirectionName(Direction direction)
        {
            switch (direction)
            {
                case Direction.North:
                    return "north";

                case Direction.South:
                    return "south";

                case Direction.West:
                    return "west";

                case Direction.East:
                    return "east";

                default:
                    throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown direction.");
            }
        }

        // The same compass words as "north of Anna": the screen has a compass,
        // so the player reads all clues about places in one way.
        private static string MapSideName(Direction side)
        {
            switch (side)
            {
                case Direction.North:
                    return "the northernmost row";

                case Direction.South:
                    return "the southernmost row";

                case Direction.West:
                    return "the westernmost column";

                case Direction.East:
                    return "the easternmost column";

                default:
                    throw new ArgumentOutOfRangeException(nameof(side), side, "Unknown map side.");
            }
        }
    }
}
