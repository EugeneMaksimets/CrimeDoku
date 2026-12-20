using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Checking;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Solving;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Infrastructure
{
    /// <summary>
    /// Tests for LevelMapper: the file data (LevelDto) becomes a LevelData,
    /// and a mistake in the file becomes a LevelFormatException with a clear text.
    /// Every test starts from the correct level TestLevelJson.Valid and changes one thing.
    /// </summary>
    [TestFixture]
    public class LevelMapperTests
    {
        // A small catalog: sofa and table. No rug, see the unknown type test.
        private static readonly IReadOnlyDictionary<string, MapObjectType> ObjectTypes =
            new Dictionary<string, MapObjectType>
            {
                { TestObjectTypes.Sofa.Id, TestObjectTypes.Sofa },
                { TestObjectTypes.Table.Id, TestObjectTypes.Table }
            };

        private LevelDto _dto;

        // A new DTO for each test: a DTO can be changed, so tests must not share it.
        [SetUp]
        public void SetUp()
        {
            _dto = LevelJson.Read(TestLevelJson.Valid);
        }

        // ---------- Grid ----------

        // Every cell has its own room id, and the grid is not square. So a forgotten turn
        // of the rows, a turn of the columns or swapped x and y can not stay hidden.
        [Test]
        public void ToLevelData_Grid_FirstRowOfFileIsNorth()
        {
            // Arrange
            _dto.Grid = new[]
            {
                new[] { 1, 2 },
                new[] { 3, 4 },
                new[] { 5, 6 }
            };

            // Act
            GridData grid = Map().Grid;

            // Assert
            Assert.AreEqual(2, grid.Width);
            Assert.AreEqual(3, grid.Height);
            Assert.AreEqual(5, grid.GetCell(new GridPosition(0, 0)).RoomId);
            Assert.AreEqual(6, grid.GetCell(new GridPosition(1, 0)).RoomId);
            Assert.AreEqual(3, grid.GetCell(new GridPosition(0, 1)).RoomId);
            Assert.AreEqual(4, grid.GetCell(new GridPosition(1, 1)).RoomId);
            Assert.AreEqual(1, grid.GetCell(new GridPosition(0, 2)).RoomId);
            Assert.AreEqual(2, grid.GetCell(new GridPosition(1, 2)).RoomId);
        }

        [Test]
        public void ToLevelData_ZeroInGrid_IsCellWithoutRoom()
        {
            // Arrange
            // Not a mistake of the format: LevelValidator reports it (CellHasNoRoom).
            _dto.Grid[2][0] = 0;

            // Act
            LevelData level = Map();

            // Assert
            Assert.IsFalse(level.Grid.GetCell(new GridPosition(0, 0)).HasRoom);
        }

        // ---------- The other parts ----------

        [Test]
        public void ToLevelData_Difficulty_IsKept()
        {
            Assert.AreEqual(LevelDifficulty.Medium, Map().Difficulty);
        }

        [Test]
        public void ToLevelData_Rooms_BecomeRoomInfos()
        {
            // Act
            LevelData level = Map();

            // Assert
            Assert.AreEqual(2, level.RoomInfos.Count);
            Assert.IsTrue(level.TryGetRoomInfo(2, out var kitchen));
            Assert.AreEqual("room.kitchen", kitchen.NameKey);
        }

        // In TestLevelJson.Valid the hall has a floor and the kitchen has none.
        [Test]
        public void ToLevelData_Rooms_KeepFloorOrNull()
        {
            // Act
            LevelData level = Map();

            // Assert
            Assert.IsTrue(level.TryGetRoomInfo(1, out var hall));
            Assert.IsTrue(level.TryGetRoomInfo(2, out var kitchen));
            Assert.AreEqual("dark_brown_oak", hall.FloorId);
            Assert.IsNull(kitchen.FloorId);
        }

        [Test]
        public void ToLevelData_Object_GetsTypeFromCatalogAndCellsAsInFile()
        {
            // Act
            LevelData level = Map();

            // Assert
            MapObject sofa = level.Objects.Single();
            Assert.AreEqual(5, sofa.Id);
            Assert.AreSame(TestObjectTypes.Sofa, sofa.Type);

            // Cells are not turned over, only the rows of the grid are.
            CollectionAssert.AreEquivalent(
                new[] { new GridPosition(2, 2), new GridPosition(1, 2) },
                sofa.Positions);
        }

        [Test]
        public void ToLevelData_ObjectWithLook_KeepsLook()
        {
            // Arrange
            _dto.Objects[0].Look = "green_sofa";

            // Act & Assert
            Assert.AreEqual("green_sofa", Map().Objects.Single().LookId);
        }

        // In TestLevelJson.Valid the sofa has no look.
        [Test]
        public void ToLevelData_ObjectWithoutLook_LookIsNull()
        {
            Assert.IsNull(Map().Objects.Single().LookId);
        }

        [Test]
        public void ToLevelData_Characters_KeepDataAndOrder()
        {
            // Act
            LevelData level = Map();

            // Assert
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, level.Characters.Select(character => character.Id));
            Assert.AreEqual(CharacterRole.Victim, level.Characters[0].Role);

            // The two keys are both strings, so they are easy to swap in the constructor call.
            CharacterData anna = level.Characters[1];
            Assert.AreEqual(CharacterRole.Suspect, anna.Role);
            Assert.AreEqual("name.anna", anna.NameKey);
            Assert.AreEqual("bio.anna", anna.BiographyKey);
            Assert.AreEqual("maid", anna.PortraitId);
        }

        // Every kind of clue is tested in ClueRegistryTests. Here: all clues come, in the same order.
        [Test]
        public void ToLevelData_Clues_KeepDataAndOrder()
        {
            // Act
            IReadOnlyList<Clue> clues = Map().Clues;

            // Assert
            Assert.AreEqual(6, clues.Count);
            Assert.IsTrue(clues[0].IsSameAs(new InRoomClue(2, 2)));
            Assert.IsTrue(clues[1].IsSameAs(new DirectionFromCharacterClue(2, 3, Direction.South)));
            Assert.IsTrue(clues[2].IsSameAs(new OnObjectClue(3, "sofa")));
            Assert.IsTrue(clues[3].IsSameAs(new AloneInRoomClue(3)));
            Assert.IsTrue(clues[4].IsSameAs(new MapCornerClue(3)));
            Assert.IsTrue(clues[5].IsSameAs(new MapSideClue(2, Direction.West)));
        }

        [Test]
        public void ToLevelData_Solution_HasCellOfEveryCharacter()
        {
            // Act
            Solution solution = Map().Solution;

            // Assert
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, solution.CharacterIds);
            Assert.IsTrue(solution.TryGetPosition(1, out GridPosition victimCell));
            Assert.AreEqual(new GridPosition(1, 0), victimCell);
        }

        // The grid and the solution must use the same coordinates. If only one of them
        // is turned over, the victim is in another room and the level is not solved.
        [Test]
        public void ToLevelData_ValidLevel_SolutionWinsAndKillerIsAnna()
        {
            // Act
            LevelData level = Map();

            // Assert
            Assert.IsTrue(SolutionChecker.Check(level, level.Solution).IsSolved);
            Assert.IsTrue(PuzzleResolver.TryGetKiller(level, level.Solution, out int killerId));
            Assert.AreEqual(2, killerId);
        }

        // The whole way: a JSON text becomes a level that can be played.
        [Test]
        public void ToLevelData_ValidLevel_PassesValidatorAndHasOneSolution()
        {
            // Act
            LevelData level = Map();

            // Assert
            LevelValidationResult validation = new LevelValidator().Validate(level);
            Assert.IsTrue(validation.IsValid, string.Join("\n", validation.Errors));
            Assert.IsTrue(UniquenessSolver.Solve(level).IsUnique);
        }

        // Broken game rules are not a mistake of the format: LevelValidator must get
        // the level and report all problems at once.
        [Test]
        public void ToLevelData_LevelBreaksGameRules_DoesNotThrow()
        {
            // Arrange
            _dto.Characters[1].Role = CharacterRole.Victim;
            _dto.Objects[0].Cells = new[] { new[] { 50, -1 } };
            _dto.Solution.RemoveAt(2);
            _dto.Clues[0].RoomId = 77;

            // Act & Assert
            Assert.DoesNotThrow(() => Map());
        }

        // ---------- Mistakes in the file ----------

        [TestCase(0)]
        [TestCase(2)]
        public void ToLevelData_OtherVersion_Throws(int version)
        {
            _dto.Version = version;
            AssertFormatError("version: " + version);
        }

        // The version is checked first: the other errors of a new format only confuse.
        [Test]
        public void ToLevelData_OtherVersionAndBadGrid_ReportsVersion()
        {
            _dto.Version = 2;
            _dto.Grid = new int[0][];
            AssertFormatError("version");
        }

        [Test]
        public void ToLevelData_EmptyGrid_Throws()
        {
            _dto.Grid = new int[0][];
            AssertFormatError("Grid");
        }

        [Test]
        public void ToLevelData_EmptyGridRows_Throws()
        {
            _dto.Grid = new[] { new int[0], new int[0] };
            AssertFormatError("Grid rows");
        }

        [Test]
        public void ToLevelData_FirstGridRowIsNull_Throws()
        {
            _dto.Grid[0] = null;
            AssertFormatError("Grid rows");
        }

        [Test]
        public void ToLevelData_GridRowIsNull_ThrowsWithRow()
        {
            _dto.Grid[1] = null;
            AssertFormatError("grid[1]");
        }

        [Test]
        public void ToLevelData_ShortGridRow_ThrowsWithRow()
        {
            _dto.Grid[2] = new[] { 2, 2 };
            AssertFormatError("grid[2]");
        }

        [Test]
        public void ToLevelData_LongGridRow_ThrowsWithRow()
        {
            // Without a check the extra cell would be lost without any error.
            _dto.Grid[1] = new[] { 2, 1, 1, 1 };
            AssertFormatError("grid[1]");
        }

        [Test]
        public void ToLevelData_NegativeRoomIdInGrid_ThrowsWithPlaceInFile()
        {
            // The place is the row of the file, not y of the domain.
            _dto.Grid[0][2] = -4;
            AssertFormatError("grid[0][2]");
        }

        [Test]
        public void ToLevelData_UnknownObjectType_ThrowsWithTypeAndObject()
        {
            _dto.Objects[0].Type = "rug";
            AssertFormatError("objects[0]: Unknown object type 'rug' for object 5");
        }

        [Test]
        public void ToLevelData_UnknownClueType_ThrowsWithPlaceAndType()
        {
            _dto.Clues[2].Type = "onSofa";
            AssertFormatError("clues[2]: Unknown clue type 'onSofa'");
        }

        [Test]
        public void ToLevelData_ClueWithoutNeededField_ThrowsWithPlaceAndField()
        {
            _dto.Clues[0].RoomId = null;
            AssertFormatError("clues[0]: Clue 'inRoom' needs the field 'roomId'");
        }

        // [x, y] must have exactly two numbers. null is here too: Required.Always
        // does not check the items of an array.
        [TestCase(null)]
        [TestCase(new int[0])]
        [TestCase(new[] { 1 })]
        [TestCase(new[] { 1, 2, 3 })]
        public void ToLevelData_ObjectCellWithoutTwoNumbers_ThrowsWithObjectAndCell(int[] cell)
        {
            _dto.Objects[0].Cells[1] = cell;
            AssertFormatError("Object 5, cell 1");
        }

        [TestCase(null)]
        [TestCase(new int[0])]
        [TestCase(new[] { 1 })]
        [TestCase(new[] { 1, 2, 3 })]
        public void ToLevelData_SolutionCellWithoutTwoNumbers_ThrowsWithCharacter(int[] cell)
        {
            _dto.Solution[2].Cell = cell;
            AssertFormatError("character 3");
        }

        [Test]
        public void ToLevelData_CharacterTwiceInSolution_ThrowsWithCharacter()
        {
            _dto.Solution[2].CharacterId = 2;
            AssertFormatError("Character 2 appears more than once");
        }

        // ---------- Values that the domain does not accept ----------
        // The domain throws ArgumentException. For the author of the level it must be
        // a LevelFormatException with the place in the file.

        [Test]
        public void ToLevelData_RoomIdZero_ThrowsWithPlace()
        {
            _dto.Rooms[1].Id = 0;
            AssertFormatErrorFromDomain("rooms[1]");
        }

        [Test]
        public void ToLevelData_EmptyRoomNameKey_ThrowsWithPlace()
        {
            _dto.Rooms[0].NameKey = "";
            AssertFormatErrorFromDomain("rooms[0]");
        }

        [Test]
        public void ToLevelData_EmptyRoomFloor_ThrowsWithPlace()
        {
            _dto.Rooms[1].Floor = " ";
            AssertFormatErrorFromDomain("rooms[1]");
        }

        [Test]
        public void ToLevelData_EmptyObjectLook_ThrowsWithPlace()
        {
            _dto.Objects[0].Look = " ";
            AssertFormatErrorFromDomain("objects[0]");
        }

        [Test]
        public void ToLevelData_ObjectWithoutCells_ThrowsWithPlace()
        {
            _dto.Objects[0].Cells = new int[0][];
            AssertFormatErrorFromDomain("objects[0]");
        }

        [Test]
        public void ToLevelData_EmptyCharacterPortrait_ThrowsWithPlace()
        {
            _dto.Characters[1].Portrait = " ";
            AssertFormatErrorFromDomain("characters[1]");
        }

        [Test]
        public void ToLevelData_CharacterRoleNone_ThrowsWithPlace()
        {
            _dto.Characters[2].Role = CharacterRole.None;
            AssertFormatErrorFromDomain("characters[2]");
        }

        [TestCase(LevelDifficulty.None)]
        [TestCase((LevelDifficulty)99)]
        public void ToLevelData_InvalidDifficulty_ThrowsWithFieldName(LevelDifficulty difficulty)
        {
            _dto.Difficulty = difficulty;
            AssertFormatErrorFromDomain("difficulty");
        }

        [Test]
        public void ToLevelData_ClueAboutCharacterAndItself_ThrowsWithPlace()
        {
            _dto.Clues[1].OtherCharacterId = 2;
            AssertFormatErrorFromDomain("clues[1]");
        }

        // ---------- null instead of an item ----------

        [Test]
        public void ToLevelData_NullRoom_ThrowsWithPlace()
        {
            _dto.Rooms[1] = null;
            AssertFormatError("rooms[1]");
        }

        [Test]
        public void ToLevelData_NullObject_ThrowsWithPlace()
        {
            _dto.Objects[0] = null;
            AssertFormatError("objects[0]");
        }

        [Test]
        public void ToLevelData_NullCharacter_ThrowsWithPlace()
        {
            _dto.Characters[2] = null;
            AssertFormatError("characters[2]");
        }

        [Test]
        public void ToLevelData_NullClue_ThrowsWithPlace()
        {
            _dto.Clues[1] = null;
            AssertFormatError("clues[1]");
        }

        [Test]
        public void ToLevelData_NullSolutionItem_ThrowsWithPlace()
        {
            _dto.Solution[1] = null;
            AssertFormatError("solution[1]");
        }

        // ---------- Bugs in the code ----------

        [Test]
        public void ToLevelData_NullDto_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(
                () => new LevelMapper().ToLevelData(null, ObjectTypes));
            Assert.AreEqual("dto", exception.ParamName);
        }

        [Test]
        public void ToLevelData_NullCatalog_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(
                () => new LevelMapper().ToLevelData(_dto, null));
            Assert.AreEqual("objectTypes", exception.ParamName);
        }

        // ---------- Helpers ----------

        private LevelData Map()
        {
            return new LevelMapper().ToLevelData(_dto, ObjectTypes);
        }

        // Act + assert for the mistakes in the file: the right exception,
        // and the text says where the mistake is.
        private LevelFormatException AssertFormatError(string expectedText)
        {
            var exception = Assert.Throws<LevelFormatException>(() => Map());
            StringAssert.Contains(expectedText, exception.Message);
            return exception;
        }

        // The same, and the first error of the domain is kept inside.
        private void AssertFormatErrorFromDomain(string expectedText)
        {
            LevelFormatException exception = AssertFormatError(expectedText);
            Assert.IsInstanceOf<ArgumentException>(exception.InnerException);
        }
    }
}
