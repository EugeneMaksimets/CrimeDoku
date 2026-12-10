using System;

namespace Crimedoku.Domain.Character
{
    /// <summary>
    /// A person in the level: who they are (Id) and what they are in the story (Role).
    /// The character does not know its cell - where it stands is stored in the placement state.
    /// </summary>
    public sealed class CharacterData
    {
        // Real ids start from 1. We keep 0 free, like GridCell.NoRoom,
        // so later 0 can mean "no character here".
        public int Id { get; }

        // A key, like BiographyKey. Clues use it to name other characters ("next to Anna").
        public string NameKey { get; }

        // This is a key, not the text itself. The text depends on the player's language,
        // so the game finds it by this key later. The domain does not know about languages.
        public string BiographyKey { get; }

        public CharacterRole Role { get; }

        public CharacterData(int id, string nameKey, string biographyKey, CharacterRole role)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id), "Character id must be positive");

            if (string.IsNullOrWhiteSpace(nameKey))
                throw new ArgumentException("Name key cannot be empty", nameof(nameKey));

            if (string.IsNullOrWhiteSpace(biographyKey))
                throw new ArgumentException("Biography key cannot be empty", nameof(biographyKey));

            // C# lets you put any number into an enum, for example (CharacterRole)99.
            // IsDefined catches such values. None is a valid enum value, so we check it separately.
            if (role == CharacterRole.None || !Enum.IsDefined(typeof(CharacterRole), role))
                throw new ArgumentOutOfRangeException(nameof(role), "Character must have a real role");

            Id = id;
            NameKey = nameKey;
            BiographyKey = biographyKey;
            Role = role;
        }
    }
}
