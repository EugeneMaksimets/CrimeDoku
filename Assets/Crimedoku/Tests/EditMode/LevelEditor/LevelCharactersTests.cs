using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for LevelCharacters: add, remove, and the cells in the solution.
    /// In the test level 1 is in (1, 0), 2 is in (0, 1), 3 is in (2, 2).
    /// </summary>
    [TestFixture]
    public class LevelCharactersTests
    {
        private LevelDto _level;

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
        }

        [Test]
        public void Add_ThreeCharacters_NewOneIsSuspectWithNextId()
        {
            // Act
            int id = LevelCharacters.Add(_level);

            // Assert
            CharacterDto character = _level.Characters.Last();
            Assert.AreEqual(4, id);
            Assert.AreEqual(4, character.Id);
            Assert.AreEqual(CharacterRole.Suspect, character.Role);
            Assert.AreEqual("name.person_4", character.NameKey);
        }

        // The test level has master, maid and gardener: the new one gets the first free portrait.
        [Test]
        public void Add_SeasonPortraits_GetsFirstFreePortrait()
        {
            // Act
            LevelCharacters.Add(_level, new[] { "master", "maid", "butler", "cook" });

            // Assert
            Assert.AreEqual("butler", _level.Characters.Last().Portrait);
        }

        // Without a season there is nothing to choose, but the level must stay correct:
        // every character gets its own portrait id.
        [Test]
        public void Add_NoPortraits_GetsPortraitFromId()
        {
            // Act
            LevelCharacters.Add(_level);

            // Assert
            Assert.AreEqual("person_4", _level.Characters.Last().Portrait);
        }

        // Character 3 has three clues, and one clue of character 2 names it ("south of 3").
        [Test]
        public void Remove_Character_RemovesItsCellAndAllCluesAboutIt()
        {
            // Act
            LevelCharacters.Remove(_level, 3);

            // Assert
            CollectionAssert.AreEqual(new[] { 1, 2 }, _level.Characters.Select(item => item.Id));
            CollectionAssert.AreEqual(new[] { 1, 2 }, _level.Solution.Select(item => item.CharacterId));
            CollectionAssert.AreEqual(new[] { "inRoom", "mapSide" }, _level.Clues.Select(clue => clue.Type));
        }

        [Test]
        public void SetCell_CharacterHasCell_MovesIt()
        {
            // Act
            LevelCharacters.SetCell(_level, 2, 1, 1);

            // Assert
            CollectionAssert.AreEqual(new[] { 1, 1 }, LevelCharacters.FindCell(_level, 2));
            Assert.IsNull(LevelCharacters.FindAt(_level, 0, 1));
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, _level.Solution.Select(item => item.CharacterId));
        }

        [Test]
        public void SetCell_CellIsTaken_OldCharacterLeavesMap()
        {
            // Act
            LevelCharacters.SetCell(_level, 2, 2, 2);

            // Assert
            Assert.AreEqual(2, LevelCharacters.FindAt(_level, 2, 2));
            Assert.IsNull(LevelCharacters.FindCell(_level, 3));
        }

        [Test]
        public void SetCell_SolutionWithMistakes_DoesNotThrow()
        {
            // Arrange
            _level.Solution.Add(null);
            _level.Solution.Add(new SolutionCellDto { CharacterId = 9, Cell = new[] { 1 } });

            // Act & Assert
            Assert.DoesNotThrow(() => LevelCharacters.SetCell(_level, 2, 1, 1));
        }
    }
}
