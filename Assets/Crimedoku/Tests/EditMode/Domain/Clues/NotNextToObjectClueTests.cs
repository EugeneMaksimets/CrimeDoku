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
    /// Tests for NotNextToObjectClue: "the character was NOT next to an object of type T", the exact opposite of NextToObjectClue.
    /// Most tests use the map below. Row y = 0 is at the bottom (south).
    ///
    ///     y=3   s . . R
    ///     y=2   . . T .
    ///     y=1   . . . .
    ///     y=0   . S S .
    ///          x=0 1 2 3
    ///
    /// S = a sofa on two cells (object 1), s = another sofa (object 2, in the kitchen),
    /// T = a table (object 3, Blocked), R = a rug (object 4), . = no object.
    /// Rooms: kitchen = column x = 0, living room = the rest.
    /// So there is a wall between x = 0 and x = 1.
    /// </summary>
    [TestFixture]
    public class NotNextToObjectClueTests
    {
        private const int Kitchen = 2;
        private const int LivingRoom = 1;

        private const string SofaId = "sofa";

        // ---------- Construction ----------

        [Test]
        public void Constructor_ValidValues_StoresAllValues()
        {
            // Act
            NotNextToObjectClue clue = new NotNextToObjectClue(3, "clue.not_near_sofa", SofaId);

            // Assert
            // CharacterId and TextKey too: checks that they reach base(...) in the right order.
            Assert.AreEqual(3, clue.CharacterId);
            Assert.AreEqual("clue.not_near_sofa", clue.TextKey);
            Assert.AreEqual(SofaId, clue.ObjectTypeId);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void Constructor_EmptyObjectTypeId_ThrowsArgumentException(string objectTypeId)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(
                () => new NotNextToObjectClue(1, "clue.not_near_sofa", objectTypeId));

            // Assert
            // Checks that message and param name are not swapped in the constructor.
            Assert.AreEqual("objectTypeId", exception.ParamName);
        }

        // ---------- Evaluate with Solution: Unknown ----------

        [Test]
        public void Evaluate_CharacterNotInSolution_ReturnsUnknown()
        {
            // Arrange
            // Only character 2 is in the solution, the clue is about character 1.
            LevelData level = CreateLevel((2, 1, 1));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        // ---------- Evaluate with Solution: Satisfied ----------

        [Test]
        public void Evaluate_SofaOnNeighbourCell_ReturnsViolated()
        {
            // Arrange
            // (1, 1): the sofa is to the South (1, 0). The other neighbours are empty,
            // so the answer must not depend on the first neighbour only.
            LevelData level = CreateLevel((1, 1, 1));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_NextToSecondCellOfSofa_ReturnsViolated()
        {
            // Arrange
            // (2, 1): next to the second cell of the sofa (2, 0).
            // "Next to the sofa" = next to any cell of it.
            LevelData level = CreateLevel((1, 2, 1));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_NextToSofaInOtherRoom_ReturnsViolated()
        {
            // Arrange
            // (0, 2) in the kitchen, the kitchen sofa (0, 3) is to the North.
            // The clue is about the type, not about one exact sofa.
            LevelData level = CreateLevel((1, 0, 2));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CornerCellNextToSofa_ReturnsViolatedAndDoesNotThrow()
        {
            // Arrange
            // (3, 0) is the South-East corner: no cells to the South and to the East.
            // The sofa (2, 0) is to the West.
            LevelData level = CreateLevel((1, 3, 0));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_NextToTable_ReturnsViolated()
        {
            // Arrange
            // (3, 2): the table (2, 2) is to the West.
            // A Blocked neighbour counts: "stood next to the table" is a normal clue.
            LevelData level = CreateLevel((1, 3, 2));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.near_table", TestObjectTypes.Table.Id);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_OnSofaNextToOtherSofa_ReturnsViolated()
        {
            // Arrange
            //   y=0   S S s
            //        x=0 1 2
            // The character is on sofa S (1, 0), and another sofa s (2, 0) is to the East.
            // Only cells of the character's own object are skipped, not the whole type.
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(LivingRoom)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .WithObject(2, TestObjectTypes.Sofa, (2, 0))
                .WithSolution((1, 1, 0))
                .Build();
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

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
                .WithObject(1, otherSofaType, (1, 0))
                .WithSolution((1, 1, 1))
                .Build();
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        // ---------- Evaluate with Solution: Satisfied ----------

        [Test]
        public void Evaluate_NoObjectsAround_ReturnsSatisfied()
        {
            // Arrange
            // (1, 2): neighbours (1, 3), (1, 1), (2, 2) = table, (0, 2) = kitchen.
            // No sofa anywhere around.
            LevelData level = CreateLevel((1, 1, 2));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_SofaBehindWall_ReturnsSatisfied()
        {
            // Arrange
            // (0, 0) is in the kitchen. The sofa (1, 0) is to the East, but in the living room.
            // A cell behind a wall is not a neighbour.
            LevelData level = CreateLevel((1, 0, 0));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_SofaOnDiagonal_ReturnsSatisfied()
        {
            // Arrange
            // (3, 1): the sofa (2, 0) is on the diagonal. A diagonal cell is not a neighbour.
            LevelData level = CreateLevel((1, 3, 1));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_OnlyOtherObjectTypesAround_ReturnsSatisfied()
        {
            // Arrange
            // (3, 2): the rug (3, 3) is to the North, the table (2, 2) is to the West.
            // Objects of other types must not count.
            LevelData level = CreateLevel((1, 3, 2));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_OnSofaAndOnlyOwnSofaAround_ReturnsSatisfied()
        {
            // Arrange
            // (1, 0) is on sofa S. Its East neighbour (2, 0) is the same sofa.
            // Decision 2026-12-11: the cells of the object the character stands on
            // do not count. "Sat on the sofa" and "sat next to the sofa" are different.
            // So "not next to the sofa" is true here (decision 2026-12-12, variant A).
            LevelData level = CreateLevel((1, 1, 0));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_OtherCharacterNextToSofa_ReturnsSatisfied()
        {
            // Arrange
            // Character 2 is next to the sofa, but character 1 is not.
            // Catches "is anybody next to a sofa?" bugs.
            LevelData level = CreateLevel((1, 1, 2), (2, 1, 1));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [TestCase(5, 5)]
        [TestCase(-1, 0)]
        [TestCase(0, 4)]
        public void Evaluate_CharacterOutsideGrid_ReturnsViolatedAndDoesNotThrow(int x, int y)
        {
            // Arrange
            // Only a Solution can have such a cell: a mistake of the level designer.
            // GetNeighboursInSameRoom throws outside the grid, so the clue must check it first.
            LevelData level = CreateLevel((1, x, y));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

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
            // GetNeighboursInSameRoom throws on such a cell, so the clue must check it first.
            // No neighbours means "not next to anything", but broken data never makes
            // a clue true: Violated, not Satisfied.
            LevelData level = new LevelBuilder(3, 3)
                .WithObject(1, TestObjectTypes.Sofa, (1, 0))
                .WithSolution((1, 1, 1))
                .Build();
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        // ---------- Evaluate with PlacementState ----------

        // In these tests the solution and the player's placement are different on purpose.
        // The clue must read the positions it gets, not level.Solution.

        [Test]
        public void Evaluate_PlayerPutCharacterNextToSofa_ReturnsViolated()
        {
            // Arrange
            // The solution has character 1 far from sofas, the player put it next to one.
            LevelData level = CreateLevel((1, 1, 2));
            PlacementState placement = TestCharacters.CreateState(1, 2, 3, 4);
            placement.Place(1, new GridPosition(1, 1));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_PlayerPutCharacterFarFromSofa_ReturnsSatisfied()
        {
            // Arrange
            // The solution has character 1 next to the sofa, the player put it far from sofas.
            LevelData level = CreateLevel((1, 1, 1));
            PlacementState placement = TestCharacters.CreateState(1, 2, 3, 4);
            placement.Place(1, new GridPosition(1, 2));
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_CharacterInHand_ReturnsUnknown()
        {
            // Arrange
            // The solution has character 1 next to the sofa, but the player has not placed it yet.
            LevelData level = CreateLevel((1, 1, 1));
            PlacementState placement = TestCharacters.CreateState(1, 2, 3, 4);
            NotNextToObjectClue clue = new NotNextToObjectClue(1, "clue.not_near_sofa", SofaId);

            // Act
            ClueStatus status = clue.Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        // ---------- Helpers ----------

        // The map from the summary at the top.
        private static LevelData CreateLevel(params (int characterId, int x, int y)[] solution)
        {
            return new LevelBuilder(4, 4)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2), (0, 3))
                .WithBackgroundRoom(LivingRoom)
                .WithObject(1, TestObjectTypes.Sofa, (1, 0), (2, 0))
                .WithObject(2, TestObjectTypes.Sofa, (0, 3))
                .WithObject(3, TestObjectTypes.Table, (2, 2))
                .WithObject(4, TestObjectTypes.Rug, (3, 3))
                .WithSolution(solution)
                .Build();
        }
    }
}
