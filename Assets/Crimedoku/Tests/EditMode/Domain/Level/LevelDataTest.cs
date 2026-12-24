using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Room;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    [TestFixture]
    public class LevelDataTest
    {
        // Tests about rooms do not care about characters. LevelData does not check
        // their number (LevelValidator does), so one character is enough.
        private static readonly CharacterData[] AnyCharacters = TestCharacters.CreateMany(1);

        // Tests about rooms, characters and objects do not care about room names.
        // LevelData does not check that every room has a name (LevelValidator does).
        private static readonly RoomInfo[] NoRoomInfos = Array.Empty<RoomInfo>();

        // Tests about other parts of the level do not care about clues.
        // LevelData does not check them (LevelValidator will), so an empty list is enough.
        private static readonly Clue[] NoClues = Array.Empty<Clue>();

        // Tests about rooms, characters, objects and names do not care about the solution.
        // LevelData does not check it (LevelValidator does), so an empty one is enough.
        // One shared object is safe: Solution can not be changed after it is created.
        private static readonly Solution NoSolution = new Solution(new Dictionary<int, GridPosition>());

        // ---------- Construction ----------

        [Test]
        public void Create_NullGrid_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => CreateLevel(null, AnyCharacters, Array.Empty<MapObject>(), NoRoomInfos, NoClues, NoSolution));
        }

        [Test]
        public void Create_ValidGrid_KeepsGridReference()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });

            // Act
            LevelData level = CreateLevel(grid);

            // Assert
            Assert.AreSame(grid, level.Grid);
        }

        // ---------- Solution ----------

        [Test]
        public void Create_NullSolution_ThrowsArgumentNullException()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), NoRoomInfos, NoClues, null));
        }

        [Test]
        public void Create_ValidSolution_KeepsSolutionReference()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            Solution solution = new Solution(new Dictionary<int, GridPosition>
            {
                { 1, new GridPosition(0, 0) }
            });

            // Act
            LevelData level = CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), NoRoomInfos, NoClues, solution);

            // Assert
            // The same object, not a copy: Solution can not be changed, so LevelData
            // does not need its own copy (unlike the lists of characters and objects).
            Assert.AreSame(solution, level.Solution);
        }

        // ---------- Difficulty ----------

        // All three values: with only Easy the test would not see a constructor
        // that ignores the argument and always stores Easy.
        [TestCase(LevelDifficulty.Easy)]
        [TestCase(LevelDifficulty.Medium)]
        [TestCase(LevelDifficulty.Hard)]
        public void Create_ValidDifficulty_StoresDifficulty(LevelDifficulty difficulty)
        {
            // Act
            LevelData level = CreateLevelWithDifficulty(difficulty);

            // Assert
            Assert.AreEqual(difficulty, level.Difficulty);
        }

        // None means "somebody forgot to set it".
        // 99 is not in the enum, but C# still lets us cast it to LevelDifficulty.
        [TestCase(LevelDifficulty.None)]
        [TestCase((LevelDifficulty)99)]
        public void Create_InvalidDifficulty_ThrowsArgumentOutOfRangeException(LevelDifficulty difficulty)
        {
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateLevelWithDifficulty(difficulty));

            // Assert
            Assert.AreEqual("difficulty", exception.ParamName);
        }

        [Test]
        public void LevelDifficulty_DefaultValue_IsNone()
        {
            // A forgotten difficulty must be None (LevelData throws), never quietly Easy.
            Assert.AreEqual(LevelDifficulty.None, default(LevelDifficulty));
        }

        [Test]
        public void LevelBuilder_NoWithDifficulty_LevelIsEasy()
        {
            // Act
            LevelData level = new LevelBuilder(3, 3).WithBackgroundRoom(1).Build();

            // Assert
            Assert.AreEqual(LevelDifficulty.Easy, level.Difficulty);
        }

        [Test]
        public void LevelBuilder_WithDifficulty_LevelHasThisDifficulty()
        {
            // Act
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithDifficulty(LevelDifficulty.Hard)
                .Build();

            // Assert
            Assert.AreEqual(LevelDifficulty.Hard, level.Difficulty);
        }

        // ---------- Characters ----------

        [Test]
        public void Create_NullCharacters_ThrowsArgumentNullException()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => CreateLevel(grid, null, Array.Empty<MapObject>(), NoRoomInfos, NoClues, NoSolution));
        }

        [Test]
        public void Create_CharactersWithNull_ThrowsArgumentException()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            CharacterData[] characters = { TestCharacters.Create(1), null };

            // Act & Assert
            Assert.Throws<ArgumentException>(() => CreateLevel(grid, characters, Array.Empty<MapObject>(), NoRoomInfos, NoClues, NoSolution));
        }

        [Test]
        public void Create_EmptyCharacters_DoesNotThrow()
        {
            // Arrange
            // An empty list is a mistake of the level designer, not a bug.
            // LevelValidator reports it, so LevelData must accept it.
            GridData grid = CreateGrid(new[,] { { 1 } });

            // Act
            LevelData level = CreateLevel(grid, new CharacterData[0], Array.Empty<MapObject>(), NoRoomInfos, NoClues, NoSolution);

            // Assert
            Assert.AreEqual(0, level.Characters.Count);
        }

        [Test]
        public void Create_Characters_KeepsThemInSameOrder()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            CharacterData[] characters = TestCharacters.CreateMany(3, 1, 2);

            // Act
            LevelData level = CreateLevel(grid, characters, Array.Empty<MapObject>(), NoRoomInfos, NoClues, NoSolution);

            // Assert
            CollectionAssert.AreEqual(characters, level.Characters);
        }

        [Test]
        public void Create_SourceCharactersModified_LevelCharactersRemainUnchanged()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            CharacterData[] characters = TestCharacters.CreateMany(1, 2);
            LevelData level = CreateLevel(grid, characters, Array.Empty<MapObject>(), NoRoomInfos, NoClues, NoSolution);

            // Act
            characters[0] = TestCharacters.Create(99);

            // Assert
            Assert.AreEqual(1, level.Characters[0].Id);
        }

        [Test]
        public void Characters_AddViaIList_ThrowsNotSupportedException()
        {
            // Arrange
            LevelData level = CreateLevel(CreateGrid(new[,] { { 1 } }));
            IList<CharacterData> characters = (IList<CharacterData>)level.Characters;

            // Act & Assert
            Assert.Throws<NotSupportedException>(() => characters.Add(TestCharacters.Create(2)));
            Assert.AreEqual(1, level.Characters.Count);
        }

        // ---------- Rooms are derived from the grid ----------

        [Test]
        public void Create_GridWithoutRooms_HasNoRooms()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 0, 0 },
                { 0, 0 }
            });

            // Act
            LevelData level = CreateLevel(grid);

            // Assert
            Assert.AreEqual(0, level.Rooms.Count);
        }

        [Test]
        public void Create_GridWithRooms_BuildsOneRoomPerId()
        {
            // Arrange
            // First index is X: cells (0,0), (0,1) -> room 1; (1,0) -> room 2; (1,1) -> no room
            GridData grid = CreateGrid(new[,]
            {
                { 1, 1 },
                { 2, 0 }
            });

            // Act
            LevelData level = CreateLevel(grid);

            // Assert
            Assert.AreEqual(2, level.Rooms.Count);
        }

        [Test]
        public void Create_GridWithRooms_RoomContainsExactlyItsCells()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 1 },
                { 2, 0 }
            });

            // Act
            LevelData level = CreateLevel(grid);

            // Assert
            RoomData roomOne = level.Rooms.Single(room => room.RoomId == 1);
            CollectionAssert.AreEquivalent(
                new[] { new GridPosition(0, 0), new GridPosition(0, 1) },
                roomOne.Positions);

            RoomData roomTwo = level.Rooms.Single(room => room.RoomId == 2);
            CollectionAssert.AreEquivalent(
                new[] { new GridPosition(1, 0) },
                roomTwo.Positions);
        }

        [Test]
        public void Create_CellsWithoutRoom_AreNotInAnyRoom()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 0 },
                { 0, 0 }
            });

            // Act
            LevelData level = CreateLevel(grid);

            // Assert
            Assert.AreEqual(1, level.Rooms.Count);
            Assert.AreEqual(1, level.Rooms[0].Positions.Count);
        }

        [Test]
        public void Create_DisconnectedCellsWithSameId_FormOneRoom()
        {
            // Arrange
            // Connectivity is a game rule checked by LevelValidator, not by LevelData.
            GridData grid = CreateGrid(new[,]
            {
                { 1, 0, 1 },
                { 0, 0, 0 },
                { 0, 0, 0 }
            });

            // Act
            LevelData level = CreateLevel(grid);

            // Assert
            Assert.AreEqual(1, level.Rooms.Count);
            Assert.AreEqual(2, level.Rooms[0].Positions.Count);
        }

        [Test]
        public void Create_RoomsAreSortedById()
        {
            // Arrange
            // Room 3 is met first when scanning the grid, room 1 last.
            GridData grid = CreateGrid(new[,]
            {
                { 3, 2 },
                { 2, 1 }
            });

            // Act
            LevelData level = CreateLevel(grid);

            // Assert
            CollectionAssert.AreEqual(
                new[] { 1, 2, 3 },
                level.Rooms.Select(room => room.RoomId).ToArray());
        }

        [Test]
        public void Create_SourceCellsModified_RoomsRemainUnchanged()
        {
            // Arrange
            GridCell[,] cells = new GridCell[2, 2];
            cells[0, 0] = new GridCell(1);
            LevelData level = CreateLevel(new GridData(cells));

            // Act
            cells[0, 1] = new GridCell(2);

            // Assert
            Assert.AreEqual(1, level.Rooms.Count);
        }

        // ---------- Immutability ----------

        [Test]
        public void Rooms_AddViaIList_ThrowsNotSupportedException()
        {
            // Arrange
            LevelData level = CreateLevel(CreateGrid(new[,] { { 1 } }));
            IList<RoomData> rooms = (IList<RoomData>)level.Rooms;
            RoomData extraRoom = new RoomData(2, new[] { new GridPosition(0, 0) });

            // Act & Assert
            Assert.Throws<NotSupportedException>(() => rooms.Add(extraRoom));
            Assert.AreEqual(1, level.Rooms.Count);
        }

        // ---------- TryGetRoom ----------

        [Test]
        public void TryGetRoom_ExistingId_ReturnsTrueAndRoom()
        {
            // Arrange
            LevelData level = CreateLevel(CreateGrid(new[,]
            {
                { 1, 2 },
                { 0, 0 }
            }));

            // Act
            bool found = level.TryGetRoom(2, out RoomData room);

            // Assert
            Assert.IsTrue(found);
            Assert.IsNotNull(room);
            Assert.AreEqual(2, room.RoomId);
            Assert.IsTrue(room.Contains(new GridPosition(0, 1)));
        }

        [Test]
        public void TryGetRoom_ReturnsSameInstanceAsRooms()
        {
            // Arrange
            LevelData level = CreateLevel(CreateGrid(new[,] { { 1 } }));

            // Act
            level.TryGetRoom(1, out RoomData room);

            // Assert
            Assert.AreSame(level.Rooms[0], room);
        }

        [Test]
        public void TryGetRoom_MissingId_ReturnsFalseAndNull()
        {
            // Arrange
            LevelData level = CreateLevel(CreateGrid(new[,] { { 1 } }));

            // Act
            bool found = level.TryGetRoom(5, out RoomData room);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(room);
        }

        [Test]
        public void TryGetRoom_NoRoomId_ReturnsFalse()
        {
            // Arrange
            LevelData level = CreateLevel(CreateGrid(new[,]
            {
                { 0, 1 },
                { 0, 0 }
            }));

            // Act
            bool found = level.TryGetRoom(GridCell.NoRoom, out RoomData room);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(room);
        }

        // ---------- TryGetVictim ----------

        [Test]
        public void TryGetVictim_OneVictim_ReturnsTrueAndVictim()
        {
            // Arrange
            CharacterData victim = TestCharacters.CreateVictim(2);
            LevelData level = CreateLevel(TestCharacters.Create(1), victim, TestCharacters.Create(3));

            // Act
            bool found = level.TryGetVictim(out CharacterData result);

            // Assert
            Assert.IsTrue(found);
            Assert.AreSame(victim, result);
        }

        [Test]
        public void TryGetVictim_NoVictim_ReturnsFalseAndNull()
        {
            // Arrange
            // A level mistake (LevelValidator reports it), so LevelData must not throw.
            LevelData level = CreateLevel(TestCharacters.CreateMany(1, 2, 3));

            // Act
            bool found = level.TryGetVictim(out CharacterData result);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(result);
        }

        [Test]
        public void TryGetVictim_NoCharacters_ReturnsFalseAndNull()
        {
            // Arrange
            LevelData level = CreateLevel(new CharacterData[0]);

            // Act
            bool found = level.TryGetVictim(out CharacterData result);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(result);
        }

        [Test]
        public void TryGetVictim_TwoVictims_ReturnsFirst()
        {
            // Arrange
            // A level mistake (LevelValidator reports it). The first victim in Characters
            // wins, so every rule gets the same victim.
            CharacterData firstVictim = TestCharacters.CreateVictim(2);
            CharacterData secondVictim = TestCharacters.CreateVictim(3);
            LevelData level = CreateLevel(TestCharacters.Create(1), firstVictim, secondVictim);

            // Act
            level.TryGetVictim(out CharacterData result);

            // Assert
            Assert.AreSame(firstVictim, result);
        }

        // ---------- TryGetCharacter ----------

        [Test]
        public void TryGetCharacter_IdExists_ReturnsTrueAndCharacter()
        {
            // Arrange
            CharacterData anna = TestCharacters.Create(2, "name.anna");
            LevelData level = CreateLevel(TestCharacters.CreateVictim(1), anna, TestCharacters.Create(3));

            // Act
            bool found = level.TryGetCharacter(2, out CharacterData result);

            // Assert
            Assert.IsTrue(found);
            Assert.AreSame(anna, result);
        }

        // The loop must look at every character, not stop after the first one.
        [Test]
        public void TryGetCharacter_LastCharacter_ReturnsIt()
        {
            // Arrange
            CharacterData last = TestCharacters.Create(3);
            LevelData level = CreateLevel(TestCharacters.CreateVictim(1), TestCharacters.Create(2), last);

            // Act
            level.TryGetCharacter(3, out CharacterData result);

            // Assert
            Assert.AreSame(last, result);
        }

        [Test]
        public void TryGetCharacter_UnknownId_ReturnsFalseAndNull()
        {
            // Arrange
            LevelData level = CreateLevel(TestCharacters.CreateMany(1, 2, 3));

            // Act
            bool found = level.TryGetCharacter(99, out CharacterData result);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(result);
        }

        [Test]
        public void TryGetCharacter_TwoCharactersWithSameId_ReturnsFirst()
        {
            // Arrange
            // A level mistake (LevelValidator reports DuplicateCharacterId), so LevelData
            // must not throw. The first one in Characters wins, like in TryGetVictim.
            CharacterData first = TestCharacters.Create(2, "name.anna");
            CharacterData second = TestCharacters.Create(2, "name.boris");
            LevelData level = CreateLevel(TestCharacters.CreateVictim(1), first, second);

            // Act
            level.TryGetCharacter(2, out CharacterData result);

            // Assert
            Assert.AreSame(first, result);
        }

        // ---------- Objects ----------

        [Test]
        public void Create_NullObjects_ThrowsArgumentNullException()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => CreateLevel(grid, AnyCharacters, null, NoRoomInfos, NoClues, NoSolution));
        }

        [Test]
        public void Create_ObjectsWithNull_ThrowsArgumentException()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            MapObject[] objects = { CreateObject(1, TestObjectTypes.Table, 0, 0), null };

            // Act & Assert
            Assert.Throws<ArgumentException>(() => CreateLevel(grid, AnyCharacters, objects, NoRoomInfos, NoClues, NoSolution));
        }

        [Test]
        public void Create_Objects_KeepsThemInSameOrder()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1, 1 }, { 1, 1 } });
            MapObject[] objects =
            {
                CreateObject(2, TestObjectTypes.Table, 0, 0),
                CreateObject(1, TestObjectTypes.Sofa, 1, 1)
            };

            // Act
            LevelData level = CreateLevel(grid, AnyCharacters, objects, NoRoomInfos, NoClues, NoSolution);

            // Assert
            CollectionAssert.AreEqual(objects, level.Objects);
        }

        // An array has no Add method, so we replace an item to change the source.
        [Test]
        public void Create_SourceObjectsModified_LevelObjectsRemainUnchanged()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            MapObject table = CreateObject(1, TestObjectTypes.Table, 0, 0);
            MapObject[] objects = { table };
            LevelData level = CreateLevel(grid, AnyCharacters, objects, NoRoomInfos, NoClues, NoSolution);

            // Act
            objects[0] = CreateObject(99, TestObjectTypes.Sofa, 0, 0);

            // Assert
            Assert.AreSame(table, level.Objects[0]);
        }

        [Test]
        public void TryGetObjectAt_EachCellOfBigObject_ReturnsSameObject()
        {
            // Arrange
            // A sofa 2 cells long: "on the sofa" means on any of its cells.
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .Build();

            // Act
            bool foundFirst = level.TryGetObjectAt(new GridPosition(0, 0), out MapObject first);
            bool foundSecond = level.TryGetObjectAt(new GridPosition(1, 0), out MapObject second);

            // Assert
            Assert.IsTrue(foundFirst);
            Assert.IsTrue(foundSecond);
            Assert.AreSame(level.Objects[0], first);
            Assert.AreSame(first, second);
        }

        [Test]
        public void TryGetObjectAt_EmptyCell_ReturnsFalseAndNull()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Table, (0, 0))
                .Build();

            // Act
            bool found = level.TryGetObjectAt(new GridPosition(2, 2), out MapObject mapObject);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(mapObject);
        }

        // Objects on top of each other are a mistake of the level designer (LevelValidator
        // reports it). LevelData must not throw, and the first object keeps the cell.
        [Test]
        public void TryGetObjectAt_TwoObjectsOnSameCell_ReturnsFirstObject()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Table, (1, 1))
                .WithObject(2, TestObjectTypes.Sofa, (1, 1), (2, 1))
                .Build();

            // Act
            level.TryGetObjectAt(new GridPosition(1, 1), out MapObject onSharedCell);
            level.TryGetObjectAt(new GridPosition(2, 1), out MapObject onOtherCell);

            // Assert
            Assert.AreSame(level.Objects[0], onSharedCell);
            Assert.AreSame(level.Objects[1], onOtherCell);
        }

        [Test]
        public void IsBlocked_CellWithTable_ReturnsTrue()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Table, (1, 1))
                .Build();

            // Act & Assert
            Assert.IsTrue(level.IsBlocked(new GridPosition(1, 1)));
        }

        [Test]
        public void IsBlocked_CellWithSofa_ReturnsFalse()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Sofa, (1, 1))
                .Build();

            // Act & Assert
            Assert.IsFalse(level.IsBlocked(new GridPosition(1, 1)));
        }

        [Test]
        public void IsBlocked_EmptyCell_ReturnsFalse()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Table, (1, 1))
                .Build();

            // Act & Assert
            Assert.IsFalse(level.IsBlocked(new GridPosition(0, 0)));
        }

        // ---------- Room infos ----------
        // These tests pass names straight to the constructor (not with LevelBuilder),
        // so it is easy to see what is inside the level.

        [Test]
        public void Create_NullRoomInfos_ThrowsArgumentNullException()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), null, NoClues, NoSolution));
        }

        [Test]
        public void Create_RoomInfosWithNull_ThrowsArgumentException()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            RoomInfo[] roomInfos = { new RoomInfo(1, "room.kitchen"), null };

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), roomInfos, NoClues, NoSolution));
        }

        [Test]
        public void Create_RoomInfos_KeepsThemInSameOrder()
        {
            // Arrange
            // Id 2 goes first on purpose: LevelData must not sort the names.
            GridData grid = CreateGrid(new[,] { { 1, 2 } });
            RoomInfo[] roomInfos = { new RoomInfo(2, "room.hall"), new RoomInfo(1, "room.kitchen") };

            // Act
            LevelData level = CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), roomInfos, NoClues, NoSolution);

            // Assert
            CollectionAssert.AreEqual(roomInfos, level.RoomInfos);
        }

        // An array has no Add method, so we replace an item to change the source.
        [Test]
        public void Create_SourceRoomInfosModified_LevelRoomInfosRemainUnchanged()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            RoomInfo kitchen = new RoomInfo(1, "room.kitchen");
            RoomInfo[] roomInfos = { kitchen };
            LevelData level = CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), roomInfos, NoClues, NoSolution);

            // Act
            roomInfos[0] = new RoomInfo(1, "room.hall");

            // Assert
            Assert.AreSame(kitchen, level.RoomInfos[0]);
        }

        [Test]
        public void TryGetRoomInfo_ExistingId_ReturnsTrueAndInfo()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1, 2 } });
            RoomInfo hall = new RoomInfo(2, "room.hall");
            RoomInfo[] roomInfos = { new RoomInfo(1, "room.kitchen"), hall };
            LevelData level = CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), roomInfos, NoClues, NoSolution);

            // Act
            bool found = level.TryGetRoomInfo(2, out RoomInfo roomInfo);

            // Assert
            Assert.IsTrue(found);
            Assert.AreSame(hall, roomInfo);
        }

        [Test]
        public void TryGetRoomInfo_MissingId_ReturnsFalseAndNull()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1, 2 } });
            RoomInfo[] roomInfos = { new RoomInfo(1, "room.kitchen") };
            LevelData level = CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), roomInfos, NoClues, NoSolution);

            // Act
            bool found = level.TryGetRoomInfo(2, out RoomInfo roomInfo);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(roomInfo);
        }

        // Two names for one room are a mistake of the level designer (LevelValidator
        // reports it). LevelData must not throw, and the first name wins.
        [Test]
        public void TryGetRoomInfo_TwoInfosWithSameId_ReturnsFirst()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            RoomInfo kitchen = new RoomInfo(1, "room.kitchen");
            RoomInfo[] roomInfos = { kitchen, new RoomInfo(1, "room.hall") };
            LevelData level = CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), roomInfos, NoClues, NoSolution);

            // Act
            level.TryGetRoomInfo(1, out RoomInfo roomInfo);

            // Assert
            Assert.AreSame(kitchen, roomInfo);
            Assert.AreEqual(2, level.RoomInfos.Count);
        }

        // A name for a room id that is not in the grid is a mistake of the level designer
        // too. LevelData keeps it, so LevelValidator can find and report it.
        [Test]
        public void TryGetRoomInfo_InfoForIdNotInGrid_ReturnsIt()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            RoomInfo garden = new RoomInfo(7, "room.garden");
            RoomInfo[] roomInfos = { garden };
            LevelData level = CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), roomInfos, NoClues, NoSolution);

            // Act
            bool found = level.TryGetRoomInfo(7, out RoomInfo roomInfo);

            // Assert
            Assert.IsTrue(found);
            Assert.AreSame(garden, roomInfo);
            Assert.IsFalse(level.TryGetRoom(7, out _));
        }

        // ---------- Clues ----------
        // FakeClue is enough here: LevelData only stores clues, it never evaluates them.

        [Test]
        public void Create_NullClues_ThrowsArgumentNullException()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });

            // Act
            var exception = Assert.Throws<ArgumentNullException>(
                () => CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), NoRoomInfos, null, NoSolution));

            // Assert
            Assert.AreEqual("clues", exception.ParamName);
        }

        [Test]
        public void Create_CluesWithNull_ThrowsArgumentException()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            Clue[] clues = { new FakeClue(1, "clue.a"), null };

            // Act
            var exception = Assert.Throws<ArgumentException>(
                () => CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), NoRoomInfos, clues, NoSolution));

            // Assert
            Assert.AreEqual("clues", exception.ParamName);
        }

        [Test]
        public void Create_EmptyClues_DoesNotThrow()
        {
            // Arrange
            // A level without clues is a mistake of the level designer, not a bug.
            // LevelValidator will report it, so LevelData must accept it.
            GridData grid = CreateGrid(new[,] { { 1 } });

            // Act
            LevelData level = CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), NoRoomInfos, NoClues, NoSolution);

            // Assert
            Assert.AreEqual(0, level.Clues.Count);
        }

        [Test]
        public void Create_Clues_KeepsThemInSameOrder()
        {
            // Arrange
            // Character 3 goes first on purpose: LevelData must not sort the clues.
            GridData grid = CreateGrid(new[,] { { 1 } });
            Clue[] clues =
            {
                new FakeClue(3, "clue.c"),
                new FakeClue(1, "clue.a"),
                new FakeClue(2, "clue.b")
            };

            // Act
            LevelData level = CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), NoRoomInfos, clues, NoSolution);

            // Assert
            CollectionAssert.AreEqual(clues, level.Clues);
        }

        [Test]
        public void Create_SourceCluesModified_LevelCluesRemainUnchanged()
        {
            // Arrange
            // A List this time, so we can really add an item to the source.
            GridData grid = CreateGrid(new[,] { { 1 } });
            Clue first = new FakeClue(1, "clue.a");
            List<Clue> clues = new List<Clue> { first };
            LevelData level = CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), NoRoomInfos, clues, NoSolution);

            // Act
            clues.Add(new FakeClue(2, "clue.b"));
            clues[0] = new FakeClue(3, "clue.c");

            // Assert
            Assert.AreEqual(1, level.Clues.Count);
            Assert.AreSame(first, level.Clues[0]);
        }

        [Test]
        public void Clues_AddViaIList_ThrowsNotSupportedException()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            Clue[] clues = { new FakeClue(1, "clue.a") };
            LevelData level = CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), NoRoomInfos, clues, NoSolution);
            IList<Clue> levelClues = (IList<Clue>)level.Clues;

            // Act & Assert
            Assert.Throws<NotSupportedException>(() => levelClues.Add(new FakeClue(2, "clue.b")));
            Assert.AreEqual(1, level.Clues.Count);
        }

        [Test]
        public void LevelBuilder_WithClueTwice_LevelHasBothCluesInOrder()
        {
            // Arrange
            // WithClue adds a clue (like WithObject), it does not replace the old one.
            Clue first = new FakeClue(2, "clue.b");
            Clue second = new FakeClue(1, "clue.a");

            // Act
            // WithoutDefaultClues: only the test's clues, so the list is easy to compare.
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithClue(first)
                .WithClue(second)
                .WithoutDefaultClues()
                .Build();

            // Assert
            CollectionAssert.AreEqual(new[] { first, second }, level.Clues);
        }

        // ---------- LevelBuilder: default clues ----------
        // The default cast of a 3 x 3 level: 1 is the victim, 2 and 3 are suspects.

        [Test]
        public void LevelBuilder_NoWithClue_EverySuspectGetsOneDefaultClue()
        {
            // Act
            LevelData level = new LevelBuilder(3, 3).WithBackgroundRoom(1).Build();

            // Assert
            // Rule 17: every suspect needs a clue, the victim must have none.
            CollectionAssert.AreEqual(new[] { 2, 3 }, level.Clues.Select(clue => clue.CharacterId));
        }

        [Test]
        public void LevelBuilder_DefaultClue_IsAlwaysSatisfied()
        {
            // Arrange
            // Nobody is placed: a real clue would say Unknown. The default one must be
            // true for any positions, so rule 19 never reports it.
            LevelData level = new LevelBuilder(3, 3).WithBackgroundRoom(1).Build();

            // Act
            ClueStatus status = level.Clues[0].Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void LevelBuilder_SuspectWithTestClue_GetsNoDefaultClue()
        {
            // Arrange
            Clue testClue = new FakeClue(2, "clue.test");

            // Act
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithClue(testClue)
                .Build();

            // Assert
            // The test's clue stays first (its index does not change), then the default
            // clue of character 3 only.
            Assert.AreEqual(2, level.Clues.Count);
            Assert.AreSame(testClue, level.Clues[0]);
            Assert.AreEqual(3, level.Clues[1].CharacterId);
        }

        [Test]
        public void LevelBuilder_SuspectWithSolutionCell_GetsAtCellClueOnThatCell()
        {
            // Act
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 2))
                .Build();

            // Assert
            // "Stood exactly here": true for the solution (rule 19), one cell (rule 18).
            FakeAtCellClue clue = (FakeAtCellClue)level.Clues[0];
            Assert.AreEqual(2, clue.CharacterId);
            Assert.AreEqual(new GridPosition(2, 1), clue.Cell);
        }

        [Test]
        public void LevelBuilder_TestCluesForEverySuspect_FirstSuspectGetsStartingClueAtTheEnd()
        {
            // Arrange
            Clue clueOf2 = new FakeClue(2, "clue.2");
            Clue clueOf3 = new FakeClue(3, "clue.3");

            // Act
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 2))
                .WithClue(clueOf2)
                .WithClue(clueOf3)
                .Build();

            // Assert
            // The test's clues keep indexes 0 and 1. Then suspect 2 gets
            // a FakeAtCellClue, so the level still has a starting character (rule 18).
            Assert.AreEqual(3, level.Clues.Count);
            Assert.AreSame(clueOf2, level.Clues[0]);
            Assert.AreSame(clueOf3, level.Clues[1]);
            Assert.IsInstanceOf<FakeAtCellClue>(level.Clues[2]);
            Assert.AreEqual(2, level.Clues[2].CharacterId);
        }

        [Test]
        public void LevelBuilder_WithoutDefaultClues_LevelHasNoClues()
        {
            // Act
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithoutDefaultClues()
                .Build();

            // Assert
            Assert.AreEqual(0, level.Clues.Count);
        }

        [Test]
        public void LevelBuilder_SuspectWithVictimId_GetsNoDefaultClue()
        {
            // Arrange
            // A broken level: a suspect has the victim's id 1 (DuplicateCharacterId).
            // A default clue for id 1 would belong to the victim and give a second error.

            // Act
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(1, "name.other"),
                    TestCharacters.Create(2))
                .Build();

            // Assert
            CollectionAssert.AreEqual(new[] { 2 }, level.Clues.Select(clue => clue.CharacterId));
        }

        // ---------- Helpers ----------

        // Calls the constructor with the arguments exactly as they are (null too, so tests
        // can check the null errors) and adds a difficulty, because most tests do not care
        // about it. When LevelData gets a new field, only the helpers here have to change,
        // not every test.
        private static LevelData CreateLevel(
            GridData grid,
            IReadOnlyList<CharacterData> characters,
            IReadOnlyList<MapObject> objects,
            IReadOnlyList<RoomInfo> roomInfos,
            IReadOnlyList<Clue> clues,
            Solution solution)
        {
            return new LevelData(grid, characters, objects, roomInfos, clues, solution, LevelDifficulty.Easy);
        }

        private static LevelData CreateLevelWithDifficulty(LevelDifficulty difficulty)
        {
            GridData grid = CreateGrid(new[,] { { 1 } });
            return new LevelData(
                grid, AnyCharacters, Array.Empty<MapObject>(), NoRoomInfos, NoClues, NoSolution, difficulty);
        }

        private static LevelData CreateLevel(GridData grid)
        {
            return CreateLevel(grid, AnyCharacters, Array.Empty<MapObject>(), NoRoomInfos, NoClues, NoSolution);
        }

        // For tests about characters: the grid does not matter, so it is one room 1x1.
        private static LevelData CreateLevel(params CharacterData[] characters)
        {
            GridData grid = CreateGrid(new[,] { { 1 } });
            return CreateLevel(grid, characters, Array.Empty<MapObject>(), NoRoomInfos, NoClues, NoSolution);
        }

        private static MapObject CreateObject(int id, MapObjectType type, int x, int y)
        {
            return new MapObject(id, type, new[] { new GridPosition(x, y) });
        }

        /// <summary>
        /// Creates a grid from room ids. First index is X, second is Y. 0 means no room.
        /// </summary>
        private static GridData CreateGrid(int[,] roomIds)
        {
            GridCell[,] cells = new GridCell[roomIds.GetLength(0), roomIds.GetLength(1)];
            for (int x = 0; x < roomIds.GetLength(0); x++)
            {
                for (int y = 0; y < roomIds.GetLength(1); y++)
                    cells[x, y] = new GridCell(roomIds[x, y]);
            }

            return new GridData(cells);
        }
    }
}
