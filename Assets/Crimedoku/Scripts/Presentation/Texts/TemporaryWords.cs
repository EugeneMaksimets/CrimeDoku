using System;

namespace Crimedoku.Presentation.Texts
{
    /// <summary>
    /// Readable words from a key or an id, until the game has localization.
    /// All keys and ids are written in one style: small letters, words joined by "_"
    /// ("room.living_room", "room.bathroom_2", "coffee_table", "name.person_4").
    /// So the words are the part after the last dot, with spaces instead of "_".
    /// When localization comes, this class is removed and the keys go to the translations.
    /// </summary>
    public static class TemporaryWords
    {
        // "room.living_room" -> "living room", "coffee_table" -> "coffee table".
        public static string FromKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("Key cannot be empty", nameof(key));

            // A key that ends with a dot has nothing to show,
            // so the author sees the whole key and can fix it.
            string lastPart = key.Substring(key.LastIndexOf('.') + 1);

            if (lastPart.Length == 0)
                return key;

            return lastPart.Replace('_', ' ');
        }
    }
}
