using System;
using System.Text;

namespace Crimedoku.Presentation.Hand
{
    /// <summary>
    /// A name to show for a character until the game has localization.
    /// A level keeps only the key of the name ("name.anna"); the real text will come
    /// from the translations. Until then we make a readable name from the key itself:
    /// "name.anna" -> "Anna", "name.person4" -> "Person 4".
    /// When localization comes, this class is removed and the key goes to the translations.
    /// </summary>
    public static class CharacterNames
    {
        public static string ToTemporaryText(string nameKey)
        {
            if (string.IsNullOrWhiteSpace(nameKey))
                throw new ArgumentException("Name key cannot be empty", nameof(nameKey));

            // The part after the last dot: "name.anna" -> "anna". A key that ends with a dot
            // has nothing to show, so the author sees the whole key and can fix it.
            string word = nameKey.Substring(nameKey.LastIndexOf('.') + 1);

            if (word.Length == 0)
                return nameKey;

            StringBuilder text = new StringBuilder(word.Length + 1);
            text.Append(char.ToUpperInvariant(word[0]));

            for (int i = 1; i < word.Length; i++)
            {
                // A space between a letter and a number: "person4" -> "Person 4".
                if (char.IsDigit(word[i]) && !char.IsDigit(word[i - 1]))
                    text.Append(' ');

                text.Append(word[i]);
            }

            return text.ToString();
        }
    }
}
