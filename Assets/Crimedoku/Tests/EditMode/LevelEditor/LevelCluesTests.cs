using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for LevelClues: a new clue and a change of its type always give a clue that can be read.
    /// </summary>
    [TestFixture]
    public class LevelCluesTests
    {
        private LevelDto _level;

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
        }

        private static IEnumerable<string> TypeNames => ClueRegistry.TypeNames;

        [Test]
        public void Add_NewClue_IsLastAndCanBeRead()
        {
            // Act
            ClueDto clue = LevelClues.Add(_level, 2);

            // Assert
            Assert.AreSame(clue, _level.Clues.Last());
            Assert.AreEqual(2, clue.CharacterId);
            Assert.DoesNotThrow(() => ClueRegistry.Create(clue));
        }

        // ClueRegistry.Create throws if a needed field is empty or an extra field is not.
        // The clue starts with all fields, so a forgotten field is found too.
        // A new kind of clue is checked here by itself.
        [TestCaseSource(nameof(TypeNames))]
        public void SetType_AllFieldsAreFull_ClueCanBeRead(string type)
        {
            // Arrange
            ClueDto clue = new ClueDto
            {
                CharacterId = 2,
                RoomId = 1,
                ObjectType = "sofa",
                OtherCharacterId = 3,
                Direction = Direction.West
            };

            // Act
            LevelClues.SetType(_level, clue, type);

            // Assert
            Assert.AreEqual(type, clue.Type);
            Assert.DoesNotThrow(() => ClueRegistry.Create(clue));
        }

        [TestCaseSource(nameof(TypeNames))]
        public void SetType_AllFieldsAreEmpty_ClueCanBeRead(string type)
        {
            // Arrange
            ClueDto clue = new ClueDto { CharacterId = 2 };

            // Act
            LevelClues.SetType(_level, clue, type);

            // Assert
            Assert.DoesNotThrow(() => ClueRegistry.Create(clue));
        }

        [Test]
        public void SetType_NewTypeUsesSameField_KeepsValue()
        {
            // Arrange
            ClueDto clue = new ClueDto { Type = "inRoom", CharacterId = 2, RoomId = 2 };

            // Act
            LevelClues.SetType(_level, clue, "notInRoom");

            // Assert
            Assert.AreEqual(2, clue.RoomId);
        }

        // Character 1 is the first in the list, but it is the victim.
        [Test]
        public void SetType_NeedsOtherCharacter_TakesSuspectAndNotOwner()
        {
            // Arrange
            ClueDto clue = new ClueDto { CharacterId = 2 };

            // Act
            LevelClues.SetType(_level, clue, "sameRoomAs");

            // Assert
            Assert.AreEqual(3, clue.OtherCharacterId);
        }

        [Test]
        public void SetType_EmptyLevel_DoesNotThrow()
        {
            // Arrange
            _level.Rooms.Clear();
            _level.Objects.Clear();
            _level.Characters.Clear();

            // Act & Assert
            foreach (string type in ClueRegistry.TypeNames)
                Assert.DoesNotThrow(() => LevelClues.SetType(_level, new ClueDto { CharacterId = 2 }, type));
        }
    }
}
