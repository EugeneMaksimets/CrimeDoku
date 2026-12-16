using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Infrastructure.Levels;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Crimedoku.Tests.Infrastructure
{
    /// <summary>
    /// Tests for ClueRegistry: every kind of clue can be read from JSON,
    /// and wrong fields give a clear error.
    /// </summary>
    [TestFixture]
    public class ClueRegistryTests
    {
        // ---------- Every kind of clue ----------

        // The JSON of a clue and the clue we expect. The character is always 2, and all other
        // values are different, so swapped fields are easy to see.
        // A new kind of clue needs a new line here: a test below checks it.
        private static readonly (string Json, Clue Expected)[] Samples =
        {
            ("{ 'type': 'inRoom', 'characterId': 2, 'roomId': 4 }", new InRoomClue(2, 4)),
            ("{ 'type': 'notInRoom', 'characterId': 2, 'roomId': 4 }", new NotInRoomClue(2, 4)),
            ("{ 'type': 'aloneInRoom', 'characterId': 2 }", new AloneInRoomClue(2)),
            ("{ 'type': 'notAloneInRoom', 'characterId': 2 }", new NotAloneInRoomClue(2)),
            ("{ 'type': 'roomCorner', 'characterId': 2, 'roomId': 4 }", new RoomCornerClue(2, 4)),
            ("{ 'type': 'roomCorner', 'characterId': 2 }", new RoomCornerClue(2)),
            ("{ 'type': 'notRoomCorner', 'characterId': 2, 'roomId': 4 }", new NotRoomCornerClue(2, 4)),
            ("{ 'type': 'notRoomCorner', 'characterId': 2 }", new NotRoomCornerClue(2)),
            ("{ 'type': 'onObject', 'characterId': 2, 'objectType': 'sofa' }", new OnObjectClue(2, "sofa")),
            ("{ 'type': 'notOnObject', 'characterId': 2, 'objectType': 'sofa' }", new NotOnObjectClue(2, "sofa")),
            ("{ 'type': 'nextToObject', 'characterId': 2, 'objectType': 'sofa' }", new NextToObjectClue(2, "sofa")),
            ("{ 'type': 'notNextToObject', 'characterId': 2, 'objectType': 'sofa' }", new NotNextToObjectClue(2, "sofa")),
            ("{ 'type': 'sameRoomAs', 'characterId': 2, 'otherCharacterId': 3 }", new SameRoomAsClue(2, 3)),
            ("{ 'type': 'notSameRoomAs', 'characterId': 2, 'otherCharacterId': 3 }", new NotSameRoomAsClue(2, 3)),
            ("{ 'type': 'directionFromCharacter', 'characterId': 2, 'otherCharacterId': 3, 'direction': 'West' }",
                new DirectionFromCharacterClue(2, 3, Direction.West)),
            ("{ 'type': 'mapSide', 'characterId': 2, 'direction': 'East' }", new MapSideClue(2, Direction.East)),
            ("{ 'type': 'mapCorner', 'characterId': 2 }", new MapCornerClue(2)),
            ("{ 'type': 'mapEdge', 'characterId': 2 }", new MapEdgeClue(2))
        };

        private static IEnumerable<TestCaseData> SampleCases()
        {
            return Samples.Select(sample => new TestCaseData(sample.Json, sample.Expected));
        }

        [TestCaseSource(nameof(SampleCases))]
        public void Create_CorrectJson_ReturnsClueWithSameData(string json, Clue expected)
        {
            // Act
            Clue clue = Create(json);

            // Assert
            // IsSameAs compares the class, the character and all data of the clue.
            Assert.IsTrue(clue.IsSameAs(expected), $"Got {clue.GetType().Name}");
        }

        // ---------- Nothing is forgotten ----------
        // These tests find all clue classes by themselves (reflection). They fail when somebody
        // adds a new kind of clue to the domain and forgets about the level files.

        [Test]
        public void TypeNames_HaveEveryClueClassAndNothingElse()
        {
            // Arrange
            // The rule for names: InRoomClue -> "inRoom".
            IEnumerable<string> expected = FindClueClasses().Select(type =>
            {
                string name = type.Name.Substring(0, type.Name.Length - "Clue".Length);
                return char.ToLowerInvariant(name[0]) + name.Substring(1);
            });

            // Assert
            CollectionAssert.AreEquivalent(expected, ClueRegistry.TypeNames);
        }

        [Test]
        public void Samples_HaveEveryClueClass()
        {
            CollectionAssert.AreEquivalent(
                FindClueClasses(),
                Samples.Select(sample => sample.Expected.GetType()).Distinct());
        }

        // ---------- Mistakes in the file ----------

        // The second one: names are exact, a capital letter is another name.
        [TestCase("inKitchen")]
        [TestCase("InRoom")]
        [TestCase("")]
        public void Create_UnknownType_ThrowsWithThisType(string type)
        {
            AssertFormatError($"{{ 'type': '{type}', 'characterId': 2, 'roomId': 4 }}", $"'{type}'");
        }

        [TestCase("{ 'type': 'inRoom', 'characterId': 2 }", "roomId")]
        [TestCase("{ 'type': 'inRoom', 'characterId': 2, 'roomId': null }", "roomId")]
        [TestCase("{ 'type': 'notInRoom', 'characterId': 2 }", "roomId")]
        [TestCase("{ 'type': 'onObject', 'characterId': 2 }", "objectType")]
        [TestCase("{ 'type': 'notOnObject', 'characterId': 2 }", "objectType")]
        [TestCase("{ 'type': 'nextToObject', 'characterId': 2 }", "objectType")]
        [TestCase("{ 'type': 'notNextToObject', 'characterId': 2 }", "objectType")]
        [TestCase("{ 'type': 'sameRoomAs', 'characterId': 2 }", "otherCharacterId")]
        [TestCase("{ 'type': 'notSameRoomAs', 'characterId': 2 }", "otherCharacterId")]
        [TestCase("{ 'type': 'directionFromCharacter', 'characterId': 2, 'direction': 'West' }", "otherCharacterId")]
        [TestCase("{ 'type': 'directionFromCharacter', 'characterId': 2, 'otherCharacterId': 3 }", "direction")]
        [TestCase("{ 'type': 'mapSide', 'characterId': 2 }", "direction")]
        public void Create_NoNeededField_ThrowsWithFieldName(string json, string field)
        {
            AssertFormatError(json, $"needs the field '{field}'");
        }

        // Each of the four optional fields, in a clue that does not use it.
        // The first one looks like "alone in the kitchen", but the clue does not know the room.
        [TestCase("{ 'type': 'aloneInRoom', 'characterId': 2, 'roomId': 4 }", "roomId")]
        [TestCase("{ 'type': 'inRoom', 'characterId': 2, 'roomId': 4, 'objectType': 'sofa' }", "objectType")]
        [TestCase("{ 'type': 'roomCorner', 'characterId': 2, 'otherCharacterId': 3 }", "otherCharacterId")]
        [TestCase("{ 'type': 'sameRoomAs', 'characterId': 2, 'otherCharacterId': 3, 'direction': 'North' }", "direction")]
        public void Create_FieldThatClueDoesNotUse_ThrowsWithFieldName(string json, string field)
        {
            AssertFormatError(json, $"does not use the field '{field}'");
        }

        // The values are checked by the domain. LevelMapper makes a LevelFormatException from it.
        [TestCase("{ 'type': 'inRoom', 'characterId': 2, 'roomId': 0 }")]
        [TestCase("{ 'type': 'inRoom', 'characterId': 0, 'roomId': 4 }")]
        [TestCase("{ 'type': 'onObject', 'characterId': 2, 'objectType': '' }")]
        [TestCase("{ 'type': 'mapSide', 'characterId': 2, 'direction': 99 }")]
        public void Create_BadValue_ThrowsFromDomain(string json)
        {
            Assert.That(() => Create(json), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void Create_NullDto_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => ClueRegistry.Create(null));
            Assert.AreEqual("dto", exception.ParamName);
        }

        // ---------- Helpers ----------

        private static Clue Create(string json)
        {
            return ClueRegistry.Create(JsonConvert.DeserializeObject<ClueDto>(json));
        }

        private static void AssertFormatError(string json, string expectedText)
        {
            var exception = Assert.Throws<LevelFormatException>(() => Create(json));
            StringAssert.Contains(expectedText, exception.Message);
        }

        // Only the classes of the game: the namespace check skips the fake clues of the tests.
        private static List<Type> FindClueClasses()
        {
            return typeof(Clue).Assembly.GetTypes()
                .Where(type => type.IsSubclassOf(typeof(Clue)) && !type.IsAbstract)
                .Where(type => type.Namespace == typeof(Clue).Namespace)
                .ToList();
        }
    }
}
