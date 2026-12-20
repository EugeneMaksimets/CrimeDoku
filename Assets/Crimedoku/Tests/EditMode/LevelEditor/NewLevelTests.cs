using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Solving;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for NewLevel, and one test for the whole way of the author:
    /// from a new level to a level that is ready for the game.
    /// </summary>
    [TestFixture]
    public class NewLevelTests
    {
        private static readonly IReadOnlyDictionary<string, MapObjectType> ObjectTypes =
            new Dictionary<string, MapObjectType> { ["sofa"] = new MapObjectType("sofa", true) };

        [Test]
        public void Create_Size5_HasMapRoomsAndCharacters()
        {
            // Act
            LevelDto level = NewLevel.Create(5);

            // Assert
            LevelMap map = new LevelMap(level);
            Assert.AreEqual(5, map.Width);
            Assert.AreEqual(5, map.Height);
            Assert.AreEqual(2, level.Rooms.Count);
            Assert.AreEqual(5, level.Characters.Count);
            Assert.AreEqual(1, level.Characters.Count(item => item.Role == CharacterRole.Victim));
        }

        [Test]
        public void Create_SeasonPortraits_EveryCharacterGetsOwnPortraitInOrder()
        {
            // Act
            LevelDto level = NewLevel.Create(3, new[] { "lady", "master", "butler", "maid" });

            // Assert
            CollectionAssert.AreEqual(new[] { "lady", "master", "butler" }, level.Characters.Select(item => item.Portrait));
        }

        // A short catalog: the last character repeats the first portrait,
        // and LevelValidator shows it to the author.
        [Test]
        public void Create_TooFewPortraits_RepeatsFirstPortrait()
        {
            // Act
            LevelDto level = NewLevel.Create(3, new[] { "lady", "master" });

            // Assert
            CollectionAssert.AreEqual(new[] { "lady", "master", "lady" }, level.Characters.Select(item => item.Portrait));
        }

        // Every row must be its own array, or painting one cell would paint the whole column.
        [Test]
        public void Create_RowsAreIndependent()
        {
            // Arrange
            LevelDto level = NewLevel.Create(3);

            // Act
            level.Grid[0][0] = 2;

            // Assert
            Assert.AreEqual(1, level.Grid[1][0]);
        }

        // The game can read it. The problems are only about what is not finished yet.
        [Test]
        public void Create_NewLevel_CanBeReadAndSaved()
        {
            // Arrange
            LevelDto level = LevelJson.Read(LevelJson.Write(NewLevel.Create(3)));

            // Act
            LevelCheck check = LevelCheck.Run(level, ObjectTypes);

            // Assert
            Assert.IsNotNull(check.Level);
            Assert.IsFalse(check.IsValid);
        }

        [TestCase(2)]
        [TestCase(13)]
        public void Create_WrongSize_ThrowsArgumentOutOfRangeException(int size)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NewLevel.Create(size));
        }

        [TestCase("level_001", new string[0])]
        [TestCase("level_003", new[] { "level_001", "level_002" })]
        [TestCase("level_008", new[] { "level_007", "level_002", "level_x", "test" })]
        public void FindFreeName_ReturnsNumberAfterLast(string expected, string[] names)
        {
            Assert.AreEqual(expected, NewLevel.FindFreeName(names));
        }

        // The same steps as in the window: rooms, an object, the solution, clues, the check.
        [Test]
        public void WholeWay_FromNewLevelToReadyLevel()
        {
            // Arrange
            LevelDto level = NewLevel.Create(3);

            // Act
            Stroke(new RoomBrush(new LevelMap(level), 2), (0, 1), (0, 0), (1, 0));
            Stroke(new ObjectBrush(level, "sofa"), (1, 2), (2, 2));

            Stroke(new CharacterBrush(level, 1), (1, 0));
            Stroke(new CharacterBrush(level, 2), (0, 1));
            Stroke(new CharacterBrush(level, 3), (2, 2));

            AddClue(level, 2, "inRoom").RoomId = 2;
            AddClue(level, 2, "mapSide").Direction = Direction.West;
            AddClue(level, 2, "directionFromCharacter").Direction = Direction.South;
            AddClue(level, 3, "onObject");
            AddClue(level, 3, "mapCorner");
            AddClue(level, 3, "aloneInRoom");

            // Assert
            LevelCheck check = LevelCheck.Run(level, ObjectTypes);
            CollectionAssert.IsEmpty(check.Problems);
            Assert.IsTrue(UniquenessSolver.Solve(check.Level).IsUnique);
        }

        private static void Stroke(IMapBrush brush, params (int X, int Y)[] cells)
        {
            foreach ((int x, int y) in cells)
                brush.Touch(x, y);
        }

        private static ClueDto AddClue(LevelDto level, int characterId, string type)
        {
            ClueDto clue = LevelClues.Add(level, characterId);
            LevelClues.SetType(level, clue, type);

            return clue;
        }
    }
}
