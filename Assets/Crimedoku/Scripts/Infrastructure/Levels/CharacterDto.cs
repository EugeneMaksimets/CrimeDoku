using Crimedoku.Domain.Character;
using Newtonsoft.Json;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// One character in the JSON file. It becomes a CharacterData.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class CharacterDto
    {
        public int Id { get; set; }

        // In the file it is a word: "Suspect" or "Victim".
        public CharacterRole Role { get; set; }

        // Localization keys, not the texts.
        public string NameKey { get; set; }
        public string BiographyKey { get; set; }

        // The id of the portrait in the portrait catalog of the season ("butler").
        // Required, like the other fields: every character must have a face on the screen.
        public string Portrait { get; set; }
    }
}
