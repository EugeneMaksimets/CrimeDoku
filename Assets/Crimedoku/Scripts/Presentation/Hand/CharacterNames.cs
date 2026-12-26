using System;
using System.Text;
using Crimedoku.Presentation.Texts;

namespace Crimedoku.Presentation.Hand
{
    /// <summary>
    /// A name to show for a character until the game has localization.
    /// A level keeps only the key of the name ("name.anna"); the real text will come
    /// from the translations. Until then we make a readable name from the key itself:
    /// "name.anna" -> "Anna", "name.person_4" -> "Person 4".
    /// When localization comes, this class is removed and the key goes to the translations.
    /// </summary>
    public static class CharacterNames
    {
        public static string ToTemporaryText(string nameKey)
        {
            if (string.IsNullOrWhiteSpace(nameKey))
                throw new ArgumentException("Name key cannot be empty", nameof(nameKey));

            // Nothing after the last dot: the author sees the whole key as it is and can fix it.
            if (nameKey.EndsWith(".", StringComparison.Ordinal))
                return nameKey;

            // The same words as in the other texts, but a name starts every word
            // with a big letter: "anna_maria" -> "Anna Maria".
            StringBuilder text = new StringBuilder(TemporaryWords.FromKey(nameKey));

            for (int i = 0; i < text.Length; i++)
            {
                if (i == 0 || text[i - 1] == ' ')
                    text[i] = char.ToUpperInvariant(text[i]);
            }

            return text.ToString();
        }
    }
}
