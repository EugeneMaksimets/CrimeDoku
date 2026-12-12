using System;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Clues
{
    /// <summary>
    /// Tests for NotOnObjectClue: "the character was NOT on an object of type T", the exact opposite of OnObjectClue.
    /// Most tests use the map below. Row y = 0 is at the bottom (south).
    ///
    ///     y=2   s . T
    ///     y=1   . R .
    ///     y=0   . S S
    ///          x=0 1 2
    ///
    /// S = a sofa on two cells (object 1), s = another sofa (object 2, in the other room),
    /// R = a rug, T = a table (Blocked), . = no object.
    /// Rooms: kitchen = column x = 0, living room = the rest.
    /// </summary>
    [TestFixture]
    public class NotOnObjectClueTests
    {
        private const int Kitchen = 2;
        private const int LivingRoom = 1;

        private const string SofaId = "sofa";

        // ---------- Construction ----------

        [Test]
        public void Constructor_ValidValues_StoresAllValues()
        {
            // Act
            NotOnObjectClue clue = new NotOnObjectClue(3, "clue.not_sofa", SofaId);

            // Assert
            // CharacterId and TextKey too: checks that they reach base(...) in the right order.
            Assert.AreEqual(3, clue.CharacterId);
            Assert.AreEqual("clue.not_sofa", clue.TextKey);
            Assert.AreEqual(SofaId, clue.ObjectTypeId);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void Constructor_EmptyObjectTypeId_ThrowsArgumentException(string objectTypeId)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(
                () => new NotOnObjectClue(1, "clue.not_sofa", objectTypeId));

            // Assert
            // Checks that message and param name are not swapped in the constructor.
            Assert.AreEqual("objectTypeId", exception.ParamName);
        }

        // ---------- Evaluate with Solution ----------

        [Test]
        public void Evaluate_CharacterNotInSolution_ReturnsUnknown()
        {
            // Arrange
            // Only character 2 is in the solution, the clue is about character 1.
            LevelData level = CreateLevel((2, 1, 0));
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        [Test]
        public void Evaluate_CharacterOnSofa_ReturnsViolated()
        {
            // Arrange
            // The map also has a rug and a table: other objects must not matter.
            LevelData level = CreateLevel((1, 1, 0));
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CharacterOnSecondCellOfSofa_ReturnsViolated()
        {
            // Arrange
            // "On the sofa" = on any cell of it.
            LevelData level = CreateLevel((1, 2, 0));
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CharacterOnOtherSofaInOtherRoom_ReturnsViolated()
        {
            // Arrange
            // The clue is about the type, not about one exact sofa.
            LevelData level = CreateLevel((1, 0, 2));
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CharacterOnEmptyCell_ReturnsSatisfied()
        {
            // Arrange
            LevelData level = CreateLevel((1, 1, 2));
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_CharacterOnOtherObjectType_ReturnsSatisfied()
        {
            // Arrange
            // The character is on the rug, the clue is about a sofa.
            LevelData level = CreateLevel((1, 1, 1));
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_OtherCharacterOnSofa_ReturnsSatisfied()
        {
            // Arrange
            // Character 2 is on the sofa, but the clue is about character 1 on an empty cell.
            // Catches "is anybody on a sofa?" bugs.
            LevelData level = CreateLevel((1, 1, 2), (2, 1, 0));
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_ClueAboutTableAndCharacterOnTable_ReturnsViolated()
        {
            // Arrange
            // Only a broken Solution can put a character on a table. Evaluate does not
            // check CanStandOn: it only answers "is the character on this type?".
            // A clue "not on the table" is reported by LevelValidator (ClueOnBlockedObject).
            // "A clue about a Blocked type" and "a character on a table" are mistakes
            // of the level designer, and LevelValidator reports them.
            LevelData level = CreateLevel((1, 2, 2));
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_table", TestObjectTypes.Table.Id);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_SameTypeIdButOtherTypeObject_ReturnsViolated()
        {
            // Arrange
            // A new MapObjectType with the same Id, not TestObjectTypes.Sofa.
            // Like a level loaded from a file: its "sofa" is a different object in memory.
            // Guards the decision "compare the Ids, not the type objects".
            MapObjectType otherSofaType = new MapObjectType(SofaId, true);
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(LivingRoom)
                .WithObject(1, otherSofaType, (1, 1))
                .WithSolution((1, 1, 1))
                .Build();
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [TestCase(5, 5)]
        [TestCase(-1, 0)]
        [TestCase(0, 3)]
        public void Evaluate_CharacterOutsideGrid_ReturnsViolatedAndDoesNotThrow(int x, int y)
        {
            // Arrange
            // Only a Solution can have such a cell: a mistake of the level designer.
            LevelData level = CreateLevel((1, x, y));
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CharacterOnCellWithoutRoom_ReturnsViolatedAndDoesNotThrow()
        {
            // Arrange
            // No background room: every cell has no room (a broken level).
            // There is no sofa on (1, 1), so without the HasRoom check the clue would say
            // "not on the sofa" = Satisfied. Broken data never makes a clue true.
            LevelData level = new LevelBuilder(3, 3)
                .WithObject(1, TestObjectTypes.Sofa, (1, 0))
                .WithSolution((1, 1, 1))
                .Build();
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        // ---------- Evaluate with PlacementState ----------

        // In these tests the solution and the player's placement are different on purpose.
        // The clue must read the positions it gets, not level.Solution.

        [Test]
        public void Evaluate_PlayerPutCharacterOnEmptyCell_ReturnsSatisfied()
        {
            // Arrange
            // The solution has character 1 on the sofa, the player put it on an empty cell.
            LevelData level = CreateLevel((1, 1, 0));
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            placement.Place(1, new GridPosition(1, 2));
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_PlayerPutCharacterOnSofa_ReturnsViolated()
        {
            // Arrange
            // The solution has character 1 on an empty cell, the player put it on the sofa.
            LevelData level = CreateLevel((1, 1, 2));
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            placement.Place(1, new GridPosition(2, 0));
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CharacterInHand_ReturnsUnknown()
        {
            // Arrange
            // The solution has character 1 on the sofa, but the player has not placed it yet.
            LevelData level = CreateLevel((1, 1, 0));
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            NotOnObjectClue clue = new NotOnObjectClue(1, "clue.not_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        // ---------- Helpers ----------

        // The map from the summary at the top.
        private static LevelData CreateLevel(params (int characterId, int x, int y)[] solution)
        {
            return new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2))
                .WithBackgroundRoom(LivingRoom)
                .WithObject(1, TestObjectTypes.Sofa, (1, 0), (2, 0))
                .WithObject(2, TestObjectTypes.Sofa, (0, 2))
                .WithObject(3, TestObjectTypes.Rug, (1, 1))
                .WithObject(4, TestObjectTypes.Table, (2, 2))
                .WithSolution(solution)
                .Build();
        }
    }
}
