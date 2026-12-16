using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Level
{
    // Part of LevelValidator. Map rules: the grid size, the rooms and the free cells.
    // The order of all rules is in Validate (LevelValidator.cs).
    public sealed partial class LevelValidator
    {
        // Rule: the grid must be square (N x N).
        // N characters stand one per row and one per column,
        // so the number of rows and columns must be the same.
        private static void ValidateGridIsSquare(LevelData level, List<LevelValidationError> errors)
        {
            GridData grid = level.Grid;
            if (grid.Width != grid.Height)
                errors.Add(LevelValidationError.GridNotSquare(grid.Width, grid.Height));
        }

        // Rule: N must be from MinGridSize to MaxGridSize.
        // Less than 3 is not a puzzle: we need the victim and at least 2 suspects,
        // or the killer is clear at once. More than 12 does not fit on a phone screen.
        // Width and height are checked one by one, because a non-square grid
        // can be too small on one side only (for example 5x2).
        private static void ValidateGridSize(LevelData level, List<LevelValidationError> errors)
        {
            GridData grid = level.Grid;
            if (!IsSizeInRange(grid.Width) || !IsSizeInRange(grid.Height))
                errors.Add(LevelValidationError.GridSizeOutOfRange(grid.Width, grid.Height));
        }

        private static bool IsSizeInRange(int size)
        {
            return size >= MinGridSize && size <= MaxGridSize;
        }

        // Rule: a level must have at least MinRoomCount rooms.
        // With one room everybody stands together, nobody is alone with the victim,
        // so there is no killer. There is no maximum: empty rooms are allowed,
        // and the screen size is a question of level design, not of this check.
        private static void ValidateRoomCount(LevelData level, List<LevelValidationError> errors)
        {
            if (level.Rooms.Count < MinRoomCount)
                errors.Add(LevelValidationError.TooFewRooms(level.Rooms.Count));
        }

        // Rule: every cell must belong to a room.
        // The whole map is split into rooms (a street or a garden is also a room).
        // Blocked cells too: furniture stands inside a room.
        private static void ValidateEveryCellHasRoom(LevelData level, List<LevelValidationError> errors)
        {
            for (int x = 0; x < level.Grid.Width; x++)
            {
                for (int y = 0; y < level.Grid.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);
                    GridCell cell = level.Grid.GetCell(position);
                    if (!cell.HasRoom)
                        errors.Add(LevelValidationError.CellHasNoRoom(position));
                }
            }
        }

        // Rule: every column must have at least one free (not Blocked) cell.
        // One character must stand in each column, and nobody can stand on furniture.
        // A column made only of Blocked cells makes the level impossible to solve.
        private static void ValidateEveryColumnHasFreeCell(LevelData level, List<LevelValidationError> errors)
        {
            for (int x = 0; x < level.Grid.Width; x++)
            {
                bool isFree = false;
                for (int y = 0; y < level.Grid.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);
                    isFree = !level.IsBlocked(position);
                    if (isFree)
                        break;
                }

                if (!isFree)
                    errors.Add(LevelValidationError.ColumnHasNoFreeCell(x));
            }
        }

        // Rule: every row must have at least one free (not Blocked) cell.
        // Same reason as for columns: one character must stand in each row.
        private static void ValidateEveryRowHasFreeCell(LevelData level, List<LevelValidationError> errors)
        {
            for (int y = 0; y < level.Grid.Height; y++)
            {
                bool isFree = false;
                for (int x = 0; x < level.Grid.Width; x++)
                {
                    GridPosition position = new GridPosition(x, y);
                    isFree = !level.IsBlocked(position);
                    if (isFree)
                        break;
                }

                if (!isFree)
                    errors.Add(LevelValidationError.RowHasNoFreeCell(y));
            }
        }

        // Rule: every room must be one connected area, not several separate parts.
        private static void ValidateConnectivity(LevelData level, List<LevelValidationError> errors)
        {
            foreach (RoomData room in level.Rooms)
            {
                if (!IsConnected(room.Positions))
                    errors.Add(LevelValidationError.RoomDisconnected(room.RoomId));
            }
        }

        // Rule: every room must have at least one free (not Blocked) cell.
        // A room full of furniture can never have a character in it,
        // so it is useless for the puzzle. Most likely the level designer made a mistake.
        private static void ValidateEveryRoomHasFreeCell(LevelData level, List<LevelValidationError> errors)
        {
            foreach (RoomData room in level.Rooms)
            {
                bool isFree = false;
                IReadOnlyList<GridPosition> positions = room.Positions;
                foreach (GridPosition position in positions)
                {
                    isFree = !level.IsBlocked(position);
                    if (isFree)
                        break;
                }

                if (!isFree)
                    errors.Add(LevelValidationError.RoomHasNoFreeCell(room.RoomId));
            }
        }
    }
}
