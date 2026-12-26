using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Adds and removes characters of a level and sets their cells in the solution.
    /// </summary>
    public static class LevelCharacters
    {
        // Returns the id of the new character. It is a suspect: there is only one victim,
        // and a new level already has it.
        // portraitIds: the portraits of the level's season (null = the level is in no season).
        // The new character gets one that nobody in the level has yet.
        public static int Add(LevelDto level, IReadOnlyList<string> portraitIds = null)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            int id = level.Characters.Where(item => item != null).Select(item => item.Id).Append(0).Max() + 1;

            level.Characters.Add(Create(id, CharacterRole.Suspect, CharacterPortraits.FindFree(level, portraitIds, id)));

            return id;
        }

        // Also for NewLevel, so all new characters look the same.
        // The names are different: two characters with one name are a mistake.
        public static CharacterDto Create(int id, CharacterRole role, string portrait)
        {
            return new CharacterDto
            {
                Id = id,
                Role = role,
                NameKey = $"name.person_{id}",
                BiographyKey = $"bio.person_{id}",
                Portrait = portrait
            };
        }

        // Removes the character and everything about it: its cell in the solution,
        // its clues and the clues of others that name it ("south of Anna").
        public static void Remove(LevelDto level, int characterId)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            level.Characters.RemoveAll(item => item != null && item.Id == characterId);
            level.Clues.RemoveAll(clue => clue != null
                && (clue.CharacterId == characterId || clue.OtherCharacterId == characterId));

            RemoveCell(level, characterId);
        }

        // ---------- Solution ----------

        // null = the character has no cell in the solution.
        public static int[] FindCell(LevelDto level, int characterId)
        {
            return level.Solution.FirstOrDefault(item => item != null && item.CharacterId == characterId)?.Cell;
        }

        // null = nobody stands there.
        public static int? FindAt(LevelDto level, int x, int y)
        {
            return level.Solution
                .FirstOrDefault(item => item != null && LevelCells.IsAt(item.Cell, x, y))?
                .CharacterId;
        }

        // Two characters can not stand in one cell. Like in the game, the old one leaves the map.
        // Other mistakes (the same row, a blocked cell) are allowed here:
        // LevelValidator shows them, and the author can place characters in any order.
        public static void SetCell(LevelDto level, int characterId, int x, int y)
        {
            level.Solution.RemoveAll(item => item != null
                && (item.CharacterId == characterId || LevelCells.IsAt(item.Cell, x, y)));

            level.Solution.Add(new SolutionCellDto { CharacterId = characterId, Cell = new[] { x, y } });

            // Always the same order, so git shows only real changes.
            level.Solution = level.Solution.OrderBy(item => item?.CharacterId ?? 0).ToList();
        }

        public static void RemoveCell(LevelDto level, int characterId)
        {
            level.Solution.RemoveAll(item => item != null && item.CharacterId == characterId);
        }
    }
}
