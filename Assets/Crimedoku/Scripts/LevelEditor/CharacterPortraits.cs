using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Presentation.Characters;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The choice of the portrait of a character in the editor. The author chooses only from
    /// the portrait catalog of the level's season, so a level can not get a face of another era.
    /// Every character must have a portrait, and two characters must not share one
    /// (LevelValidator, DuplicateCharacterPortrait): a new character gets a free portrait.
    /// </summary>
    public static class CharacterPortraits
    {
        // The portraits of the catalog in its order. The current portrait comes first when
        // it is not in the catalog (a portrait of another season, or a typo in the file):
        // a popup must show the current value, and the author must see it to change it.
        public static IReadOnlyList<string> GetChoices(PortraitCatalog catalog, string current)
        {
            List<string> choices = new List<string>();

            if (catalog != null)
                choices.AddRange(catalog.PortraitIds);

            if (!string.IsNullOrEmpty(current) && !choices.Contains(current))
                choices.Insert(0, current);

            return choices;
        }

        // The text in the popup. The author sees at once which portraits are already taken
        // and which one is a mistake.
        public static string GetText(LevelDto level, int characterId, string choice, PortraitCatalog catalog)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            string text = choice;

            if (catalog == null || !catalog.PortraitIds.Contains(choice))
                text += " (not in this season)";

            CharacterDto owner = level.Characters.FirstOrDefault(
                item => item != null && item.Id != characterId && item.Portrait == choice);

            if (owner != null)
                text += $" (character {owner.Id})";

            return text;
        }

        // The first portrait of the catalog that no character of the level has yet.
        // All taken: the first portrait. LevelValidator then shows the repeat, and the author
        // chooses another one: a level must still get a character, even with a short catalog.
        // No portraits at all (the level is in no season): a made-up id from the character id.
        // It is not in any catalog, so the editor and SeasonTests show it,
        // but it is different for every character, so the level stays correct.
        public static string FindFree(LevelDto level, IReadOnlyList<string> portraitIds, int characterId)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (portraitIds == null || portraitIds.Count == 0)
                return $"person_{characterId}";

            HashSet<string> used = new HashSet<string>(
                level.Characters.Where(item => item != null && item.Portrait != null).Select(item => item.Portrait));

            return portraitIds.FirstOrDefault(id => !used.Contains(id)) ?? portraitIds[0];
        }
    }
}
