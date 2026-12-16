using System;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Adds clues and changes their type. Which fields a type needs, it asks ClueRegistry,
    /// so a new kind of clue works here without changes.
    /// </summary>
    public static class LevelClues
    {
        private const string DefaultType = "inRoom";

        public static ClueDto Add(LevelDto level, int characterId)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            ClueDto clue = new ClueDto { CharacterId = characterId };
            SetType(level, clue, DefaultType);
            level.Clues.Add(clue);

            return clue;
        }

        // Fields that the new type does not use become empty: ClueRegistry does not allow extra
        // fields. Needed fields get a first value, so the clue can be read at once.
        // If the old value fits ("inRoom" -> "notInRoom"), it stays.
        public static void SetType(LevelDto level, ClueDto clue, string type)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (clue == null)
                throw new ArgumentNullException(nameof(clue));

            clue.Type = type;

            if (!ClueRegistry.CanHaveField(type, ClueRegistry.RoomId))
                clue.RoomId = null;
            else if (ClueRegistry.NeedsField(type, ClueRegistry.RoomId))
                clue.RoomId ??= level.Rooms.FirstOrDefault(room => room != null)?.Id ?? 0;

            if (!ClueRegistry.CanHaveField(type, ClueRegistry.ObjectType))
                clue.ObjectType = null;
            else if (ClueRegistry.NeedsField(type, ClueRegistry.ObjectType))
                clue.ObjectType ??= level.Objects.FirstOrDefault(item => item != null)?.Type ?? string.Empty;

            if (!ClueRegistry.CanHaveField(type, ClueRegistry.OtherCharacterId))
                clue.OtherCharacterId = null;
            else if (ClueRegistry.NeedsField(type, ClueRegistry.OtherCharacterId))
                clue.OtherCharacterId ??= FindOtherSuspect(level, clue.CharacterId);

            if (!ClueRegistry.CanHaveField(type, ClueRegistry.Direction))
                clue.Direction = null;
            else if (ClueRegistry.NeedsField(type, ClueRegistry.Direction))
                clue.Direction ??= Direction.North;
        }

        // Not the victim: a clue can not name the victim (rule 30).
        // 0 = there is nobody else. It is not a correct id, so the author sees an error.
        private static int FindOtherSuspect(LevelDto level, int characterId)
        {
            return level.Characters.FirstOrDefault(item => item != null
                && item.Id != characterId
                && item.Role == CharacterRole.Suspect)?.Id ?? 0;
        }
    }
}
