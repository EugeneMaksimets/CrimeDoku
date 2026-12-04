using Crimedoku.Domain.Character;
using Crimedoku.Domain.Placement;

namespace Crimedoku.Tests.Domain.TestUtils
{
    /// <summary>
    /// Helper for tests: makes characters and a placement state in one short line.
    /// Example:
    ///     PlacementState state = TestCharacters.CreateState(1, 2, 3);
    /// Most tests care only about the character id, so the biography key and
    /// the role are always the same valid values.
    /// </summary>
    internal static class TestCharacters
    {
        // Any valid values work here. Tests that check the biography or the role
        // should create CharacterData themselves, so the value is easy to see in the test.
        private const string DefaultBiographyKey = "bio";
        private const CharacterRole DefaultRole = CharacterRole.Suspect;

        public static CharacterData Create(int id)
        {
            return new CharacterData(id, DefaultBiographyKey, DefaultRole);
        }

        // "params" lets you write Create(1, 2, 3) instead of Create(new[] { 1, 2, 3 }).
        public static CharacterData[] CreateMany(params int[] ids)
        {
            CharacterData[] characters = new CharacterData[ids.Length];

            for (int i = 0; i < ids.Length; i++)
                characters[i] = Create(ids[i]);

            return characters;
        }

        // A new state where all these characters are in the hand.
        public static PlacementState CreateState(params int[] ids)
        {
            return new PlacementState(CreateMany(ids));
        }
    }
}
