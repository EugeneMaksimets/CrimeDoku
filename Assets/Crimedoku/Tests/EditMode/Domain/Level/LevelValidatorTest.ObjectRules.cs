using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    // Tests for LevelValidator.ObjectRules.cs. Helpers are in LevelValidatorTest.cs.
    public partial class LevelValidatorTest
    {
        // ---------- Objects ----------

        [Test]
        public void Validate_ObjectInsideGrid_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (0, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ObjectCellOutsideGrid_ReturnsObjectError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (3, 0), (3, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectOutsideGrid(1));
        }

        [Test]
        public void Validate_ObjectWithNegativeCell_ReturnsObjectError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, -1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectOutsideGrid(1));
        }

        [Test]
        public void Validate_ObjectWithManyCellsOutside_ReturnsOneError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (3, 0), (4, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectOutsideGrid(1));
        }

        // Rule 2: object ids are unique.
        // Every object here is a one-cell sofa on its own cell, so the objects do not
        // overlap, are connected and are in one room: only the id rule can find an error.
        // Ids are below 1000, so they never meet the tables from WithBlockedCell.

        [Test]
        public void Validate_ObjectsWithDifferentIds_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .WithObject(2, TestObjectTypes.Sofa, (1, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_TwoObjectsWithSameId_ReturnsDuplicateError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .WithObject(1, TestObjectTypes.Sofa, (1, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateObjectId(1));
        }

        // The same id three times is still one problem, so one error, not two.
        [Test]
        public void Validate_ThreeObjectsWithSameId_ReturnsOneError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .WithObject(1, TestObjectTypes.Sofa, (1, 0))
                .WithObject(1, TestObjectTypes.Sofa, (0, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateObjectId(1));
        }

        [Test]
        public void Validate_TwoDifferentDuplicateObjectIds_ReturnsErrorForEachId()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .WithObject(1, TestObjectTypes.Sofa, (1, 0))
                .WithObject(2, TestObjectTypes.Sofa, (0, 1))
                .WithObject(2, TestObjectTypes.Sofa, (1, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateObjectId(1));
            AssertHasError(result, LevelValidationError.DuplicateObjectId(2));
        }

        // The id rule does not touch the grid, so it also works for an object outside it.
        [Test]
        public void Validate_DuplicateIdOutsideGrid_ReturnsBothErrors()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .WithObject(1, TestObjectTypes.Sofa, (5, 5))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectOutsideGrid(1));
            AssertHasError(result, LevelValidationError.DuplicateObjectId(1));
        }

        // Rule 3: objects do not overlap.
        // All objects here are sofas with different ids, inside the grid and in one room,
        // so only the overlap rule can find an error.

        [Test]
        public void Validate_ObjectsOnNeighbourCells_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .WithObject(2, TestObjectTypes.Sofa, (0, 1), (1, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ObjectOnCellOfAnotherObject_ReturnsOverlapError()
        {
            // Arrange
            // A big sofa on (0, 0) and (1, 0), a small sofa on (1, 0): they share one cell.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .WithObject(2, TestObjectTypes.Sofa, (1, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectsOverlap(new GridPosition(1, 0)));
        }

        // Three objects on one cell are still one problem on one cell, so one error.
        [Test]
        public void Validate_ThreeObjectsOnSameCell_ReturnsOneError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (1, 1))
                .WithObject(2, TestObjectTypes.Sofa, (1, 1))
                .WithObject(3, TestObjectTypes.Sofa, (1, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectsOverlap(new GridPosition(1, 1)));
        }

        // One error for each shared cell, so a level editor can show every bad cell.
        [Test]
        public void Validate_ObjectsOverlapOnTwoCells_ReturnsErrorForEachCell()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .WithObject(2, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectsOverlap(new GridPosition(0, 0)));
            AssertHasError(result, LevelValidationError.ObjectsOverlap(new GridPosition(1, 0)));
        }

        // The overlap rule does not use the grid, so it finds an overlap outside the grid too.
        [Test]
        public void Validate_ObjectsOverlapOutsideGrid_ReturnsAllErrors()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (5, 5))
                .WithObject(2, TestObjectTypes.Sofa, (5, 5))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(3, result.Errors.Count, "Expected 3 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectOutsideGrid(1));
            AssertHasError(result, LevelValidationError.ObjectOutsideGrid(2));
            AssertHasError(result, LevelValidationError.ObjectsOverlap(new GridPosition(5, 5)));
        }

        // Rule 4: an object is in one room.
        // Room 1 is the bottom row, the rest is the background room 100.
        // Objects are sofas with different ids, so no other object rule finds an error.

        [Test]
        public void Validate_ObjectInOneRoom_ReturnsValidResult()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   .
            // y=1:  .   .   .
            // y=0:  S1  S1  1    <- the sofa is inside room 1.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ObjectInTwoRooms_ReturnsObjectError()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   .
            // y=1:  .   .   S    <- this cell of the sofa is in the background room 100.
            // y=0:  1   1   S1   <- this cell of the sofa is in room 1.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (2, 0), (2, 1))
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectInSeveralRooms(1));
        }

        // A cell without a room counts as one more "room": the sofa is half in room 1
        // and half on a cell with no room. CellHasNoRoom reports the cell itself.
        [Test]
        public void Validate_ObjectOnRoomAndOnCellWithoutRoom_ReturnsBothErrors()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   .
            // y=1:  S0  .   .    <- 0 = this cell has no room.
            // y=0:  S1  1   1
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0))
                .WithRoom(GridCell.NoRoom, (0, 1))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (0, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.CellHasNoRoom(new GridPosition(0, 1)));
            AssertHasError(result, LevelValidationError.ObjectInSeveralRooms(1));
        }

        // The room rule must skip an object outside the grid: Grid.GetCell would throw there.
        // The object gets only the ObjectOutsideGrid error, not a second one.
        [Test]
        public void Validate_ObjectPartlyOutsideGrid_ReturnsOnlyOutsideError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (2, 0), (3, 0))
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectOutsideGrid(1));
        }

        // Every object is checked: two bad objects give two errors.
        [Test]
        public void Validate_TwoObjectsInTwoRooms_ReturnsErrorForEachObject()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (0, 1))
                .WithObject(2, TestObjectTypes.Sofa, (2, 0), (2, 1))
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectInSeveralRooms(1));
            AssertHasError(result, LevelValidationError.ObjectInSeveralRooms(2));
        }

        // Rule 5: an object is connected.
        // Room 1 is the cell (2, 2), the rest is the background room 100. All objects
        // are sofas in the background room, so no other object rule finds an error.

        [Test]
        public void Validate_ObjectFromOneCell_ReturnsValidResult()
        {
            // Arrange
            // One cell is always connected: there is nothing to split.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ConnectedObject_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        // Connected, but not a rectangle: rule 6 reports it, rule 5 does not.
        [Test]
        public void Validate_ObjectShapedLikeL_ReturnsOnlyRectangleError()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   1
            // y=1:  .   S   .
            // y=0:  S   S   .    <- the sofa turns a corner, but every cell touches the next one.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0), (1, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectNotRectangle(1));
        }

        [Test]
        public void Validate_ObjectWithDiagonalCells_ReturnsObjectError()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   1
            // y=1:  .   S   .
            // y=0:  S   .   .    <- the cells touch only at a corner: diagonal is not a neighbour.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectDisconnected(1));
        }

        [Test]
        public void Validate_ObjectWithGap_ReturnsObjectError()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   1
            // y=1:  .   .   .
            // y=0:  S   .   S    <- an empty cell between the two parts.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (2, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectDisconnected(1));
        }

        // The connected rule does not use the grid, so it checks an object outside the grid too.
        [Test]
        public void Validate_DisconnectedObjectOutsideGrid_ReturnsBothErrors()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (3, 0), (5, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectOutsideGrid(1));
            AssertHasError(result, LevelValidationError.ObjectDisconnected(1));
        }

        // Rule 6: an object is a rectangle.
        // The same map as for rule 5: room 1 is the cell (2, 2), the rest is room 100.

        [Test]
        public void Validate_ObjectTwoByTwo_ReturnsValidResult()
        {
            // Arrange
            // y=2:  .   .   1
            // y=1:  S   S   .
            // y=0:  S   S   .
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0), (0, 1), (1, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_VerticalObject_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (0, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        // A disconnected object is never a rectangle, but it gets only the error of rule 5.
        [Test]
        public void Validate_DisconnectedObject_ReturnsNoRectangleError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (2, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectDisconnected(1));
        }

        // The rule does not use the grid, so an L outside the grid is reported too.
        [Test]
        public void Validate_ObjectShapedLikeLOutsideGrid_ReturnsBothErrors()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (3, 0), (4, 0), (4, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectOutsideGrid(1));
            AssertHasError(result, LevelValidationError.ObjectNotRectangle(1));
        }
    }
}
