using Crimedoku.Domain.Character;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;

namespace Crimedoku.Tests.Domain.TestUtils
{
    /// <summary>
    /// Helper for tests: makes characters and a placement state in one short line.
    /// Example:
    ///     PlacementState state = TestCharacters.CreateState(1, 2, 3);
    /// Most tests care only about the character id, so the biography key and
    /// the role are always the same valid values.
    /// The name key is made from the id ("name.1", "name.2"...): LevelValidator reports
    /// two characters with the same name, so different ids must give different names.
    /// The portrait is made from the id and the name ("portrait.2.name.2"): LevelValidator reports
    /// a repeated portrait too, and a test about a repeated id or a repeated name
    /// must not get this error as well.
    /// </summary>
    internal static class TestCharacters
    {
        // Any valid values work here. Tests that check the biography or the role
        // should create CharacterData themselves, so the value is easy to see in the test.
        private const string NameKeyPrefix = "name.";
        private const string DefaultBiographyKey = "bio";
        private const string PortraitPrefix = "portrait.";
        private const CharacterRole DefaultRole = CharacterRole.Suspect;

        public static CharacterData Create(int id)
        {
            return Create(id, NameKeyPrefix + id);
        }

        // For tests about names: the name is given, so it is easy to see in the test.
        public static CharacterData Create(int id, string nameKey)
        {
            return Create(id, nameKey, CreatePortraitId(id, nameKey));
        }

        // For tests about portraits.
        public static CharacterData Create(int id, string nameKey, string portraitId)
        {
            return new CharacterData(id, nameKey, DefaultBiographyKey, DefaultRole, portraitId);
        }

        public static CharacterData CreateVictim(int id)
        {
            return CreateVictim(id, NameKeyPrefix + id);
        }

        public static CharacterData CreateVictim(int id, string nameKey)
        {
            return new CharacterData(id, nameKey, DefaultBiographyKey, CharacterRole.Victim, CreatePortraitId(id, nameKey));
        }

        private static string CreatePortraitId(int id, string nameKey)
        {
            return $"{PortraitPrefix}{id}.{nameKey}";
        }

        // A correct set of characters for a level: ids 1..count,
        // character 1 is the victim, all others are suspects.
        public static CharacterData[] CreateCast(int count)
        {
            CharacterData[] characters = new CharacterData[count];

            for (int i = 0; i < count; i++)
            {
                int id = i + 1;
                characters[i] = id == 1 ? CreateVictim(id) : Create(id);
            }

            return characters;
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
        // PlacementState takes characters only from a level, so we build a small level
        // with these characters. The grid is 1x1: the state does not look at the grid.
        public static PlacementState CreateState(params int[] ids)
        {
            LevelData level = new LevelBuilder(1, 1)
                .WithCharacters(CreateMany(ids))
                .Build();

            return new PlacementState(level);
        }
    }
}
