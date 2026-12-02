using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    [TestFixture]
    public class LevelValidatorTest
    {
        [Test]
        public void Validate_NullLevel_ThrowsArgumentNullException()
        {
            // Arrange
            LevelValidator validator = new LevelValidator();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => validator.Validate(null)
            );
        }

        [Test]
        public void Validate_NullRoom_ReturnsInvalidResult()
        {
            // Arrange
            LevelValidator validator = new LevelValidator();
            GridCell[,] grids = new GridCell[5, 5];
            GridData gridData = new GridData(grids);
            HashSet<GridPosition> positions = new HashSet<GridPosition>();
            positions.Add(new GridPosition(1, 0));
            RoomData room = new RoomData(1, positions);
            RoomData roomNull = null;
            List <RoomData> rooms = new List<RoomData>();
            rooms.Add(room);
            rooms.Add(roomNull);
            LevelData levelData = new LevelData(gridData, rooms);

            // Act
            LevelValidationResult result = validator.Validate(levelData);

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.IsNotEmpty(result.Errors);
        }


        [Test]
        public void Validate_DuplicateRoomId_ReturnsInvalidResult()
        {
            // Arrange
            LevelValidator validator = new LevelValidator();
            GridCell[,] grids = new GridCell[5, 5];
            GridData gridData = new GridData(grids);
            HashSet<GridPosition> positions = new HashSet<GridPosition>();
            HashSet<GridPosition> positionsTwo = new HashSet<GridPosition>();
            positions.Add(new GridPosition(1, 0));
            positionsTwo.Add(new GridPosition(2, 0));
            RoomData room = new RoomData(1, positions);
            RoomData roomIdDuplicate = new RoomData(1, positionsTwo);
            List <RoomData> rooms = new List<RoomData>();
            rooms.Add(room);
            rooms.Add(roomIdDuplicate);
            LevelData levelData = new LevelData(gridData, rooms);

            // Act
            LevelValidationResult result = validator.Validate(levelData);

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.IsNotEmpty(result.Errors);
        }

        [Test]
        public void Validate_RoomPositionOutsideGrid_ReturnsInvalidResult()
        {
            // Arrange
            LevelValidator validator = new LevelValidator();
            GridCell[,] gridCells = new GridCell[5, 5];
            GridData gridData = new GridData(gridCells);
            HashSet<GridPosition> positions = new HashSet<GridPosition>();
            positions.Add(new GridPosition(5, 0));
            RoomData room = new RoomData(1, positions);
            List<RoomData> rooms = new List<RoomData>();
            rooms.Add(room);
            LevelData level = new LevelData(gridData, rooms);

            // Act
            LevelValidationResult result = validator.Validate(level);

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.IsNotEmpty(result.Errors);

        }

        [Test]
        public void Validate_OverlappingRooms_ReturnsInvalidResult()
        {
            // Arrange
            LevelValidator validator = new LevelValidator();
            GridCell[,] grids = new GridCell[5, 5];
            GridData gridData = new GridData(grids);
            HashSet<GridPosition> positionsOne = new HashSet<GridPosition>();
            HashSet<GridPosition> positionsTwo = new HashSet<GridPosition>();
            positionsOne.Add(new GridPosition(1, 1));
            positionsOne.Add(new GridPosition(1, 0));
            positionsTwo.Add(new GridPosition(1, 0));
            positionsTwo.Add(new GridPosition(1, 3));
            RoomData roomOne = new RoomData(1, positionsOne);
            RoomData roomTwo = new RoomData(2, positionsTwo);
            List <RoomData> rooms = new List<RoomData>();
            rooms.Add(roomOne);
            rooms.Add(roomTwo);
            LevelData levelData = new LevelData(gridData, rooms);

            // Act
            LevelValidationResult result = validator.Validate(levelData);
            
            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.IsNotEmpty(result.Errors);
        }

        [Test]
        public void Validate_GridCellReferencesNonexistentRoom_ReturnsInvalidResult()
        {
            // Arrange
            LevelValidator validator = new LevelValidator();
            GridCell[,] grids = new GridCell[5, 5];
            for(int i = 0; i < grids.GetLength(0); i++)
            {
                for(int j = 0; j < grids.GetLength(1); j++)
                {
                   grids[i, j] = new GridCell(GridCellType.Normal, GridCell.NoRoom);
                }
            }
            grids[2, 2] = new GridCell(GridCellType.Normal, 5);
            GridData gridData = new GridData(grids);
            HashSet<GridPosition> positions = new HashSet<GridPosition>();
            positions.Add(new GridPosition(0, 0));
            RoomData room = new RoomData(1, positions);
            RoomData[] rooms = { room };
            LevelData level = new LevelData(gridData, rooms);

            // Act
            LevelValidationResult result = validator.Validate(level);

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.IsNotEmpty(result.Errors);
        }

        [Test]
        public void Validate_GridCellPositionNotInRoom_ReturnsInvalidResult()
        {
            // Arrange
            LevelValidator validator = new LevelValidator();
            GridCell[,] grids = new GridCell[5, 5];
            for(int i = 0; i < grids.GetLength(0); i++)
            {
                for(int j = 0; j < grids.GetLength(1); j++)
                {
                   grids[i, j] = new GridCell(GridCellType.Normal, GridCell.NoRoom);
                }
            }
            grids[2, 2] = new GridCell(GridCellType.Normal, 1);
            GridData gridData = new GridData(grids);
            HashSet<GridPosition> positions = new HashSet<GridPosition>();
            positions.Add(new GridPosition(0, 0));
            RoomData room = new RoomData(1, positions);
            RoomData[] rooms = { room };
            LevelData level = new LevelData(gridData, rooms);

            // Act
            LevelValidationResult result = validator.Validate(level);

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.IsNotEmpty(result.Errors);
        }

        [Test]
        public void Validate_DisconnectedRoom_ReturnsInvalidResult()
        {
            // Arrange
            LevelValidator validator = new LevelValidator();
            GridCell[,] grids = new GridCell[5, 5];
            for(int i = 0; i < grids.GetLength(0); i++)
            {
                for(int j = 0; j < grids.GetLength(1); j++)
                {
                   grids[i, j] = new GridCell(GridCellType.Normal, GridCell.NoRoom);
                }
            }
            grids[0, 0] = new GridCell(GridCellType.Normal, 1);
            grids[4, 4] = new GridCell(GridCellType.Normal, 1);
            GridData gridData = new GridData(grids);
            HashSet<GridPosition> positions = new HashSet<GridPosition>();
            positions.Add(new GridPosition(0, 0));
            positions.Add(new GridPosition(4, 4));
            RoomData room = new RoomData(1, positions);
            RoomData[] rooms = { room };
            LevelData level = new LevelData(gridData, rooms);

            // Act
            LevelValidationResult result = validator.Validate(level);

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.IsNotEmpty(result.Errors);
        }
    }
}