using System;
using System.Collections.Generic;

namespace Crimedoku.Domain.Grid
{
    /// <summary>
    /// The map of a level: a rectangle of cells, used as cells[x, y].
    /// This is the only place where we store which cell belongs to which room.
    /// After creation the grid can not be changed.
    /// </summary>
    public sealed class GridData
    {
        private readonly GridCell[,] _cells;
        public int Width { get; }
        public int Height { get; }

        public GridData(GridCell[,] cells)
        {
            if (cells == null)
                throw new ArgumentNullException(nameof(cells));

            // First array index is X (column), second is Y (row).
            Width = cells.GetLength(0);
            Height = cells.GetLength(1);

            if (Width == 0 || Height == 0)
                throw new ArgumentException(
                    "Grid dimensions must be greater than zero.",
                    nameof(cells));

            // We copy the array. If we kept the caller's array, the caller could
            // change it later and our "unchangeable" grid would change too.
            _cells = new GridCell[Width, Height];
            Array.Copy(cells, _cells, cells.Length);

        }

        public bool IsInside(GridPosition position)
        {
            return position.X >= 0 &&
            position.X < Width &&
            position.Y >= 0 &&
            position.Y < Height;
        }

        // Is the cell in the outer row or column on this side of the map?
        // West = the first column (X = 0), North = the top row (Y = Height - 1).
        // All "edge of the map" clues use this method, so the rules are in one place:
        // a corner is "on a North or South side AND on an East or West side",
        // "at the edge" is "on any side".
        // Width and Height, not one N: a grid that is not square is a level error,
        // not an exception, and the answer must still be right for it.
        // Throws for a position outside the grid and for an unknown Direction:
        // both are bugs in the code. Call IsInside first if the position can be outside.
        public bool IsOnSide(GridPosition position, Direction side)
        {
            if (!IsInside(position))
                throw new ArgumentOutOfRangeException(nameof(position), $"Position {position} is outside the grid");

            switch (side)
            {
                case Direction.North:
                    return position.Y == Height - 1;

                case Direction.South:
                    return position.Y == 0;

                case Direction.East:
                    return position.X == Width - 1;

                case Direction.West:
                    return position.X == 0;

                default:
                    throw new ArgumentOutOfRangeException(nameof(side), "Direction is not a valid direction");
            }
        }

        // Is the cell in a corner of its room?
        // A corner has a "wall" on two sides that touch each other:
        // North + East, North + West, South + East or South + West.
        // A wall is the edge of the map or a cell of another room.
        // Furniture is not a wall: a table is a part of its room.
        // So "North wall or South wall" AND "East wall or West wall" is the same as
        // "two walls that touch". North + South alone is not a corner: that is a corridor.
        // A cell with three walls (the end of a corridor) is a corner too.
        // All room corner clues use this method, so the rules are in one place.
        // Throws for a position outside the grid and for a cell without a room:
        // with no room we can not say where its walls are.
        public bool IsRoomCorner(GridPosition position)
        {
            GridCell cell = GetCell(position);

            if (!cell.HasRoom)
                throw new ArgumentException($"The cell {position} has no room.", nameof(position));

            bool hasNorthOrSouthWall =
                HasWallOn(position, cell.RoomId, Direction.North)
                || HasWallOn(position, cell.RoomId, Direction.South);

            bool hasEastOrWestWall =
                HasWallOn(position, cell.RoomId, Direction.East)
                || HasWallOn(position, cell.RoomId, Direction.West);

            return hasNorthOrSouthWall && hasEastOrWestWall;
        }

        // Throws an exception for a position outside the grid.
        // Call IsInside first if the position can be outside.
        public GridCell GetCell(GridPosition position)
        {
            return IsInside(position)
                ? _cells[position.X, position.Y]
                : throw new ArgumentOutOfRangeException(nameof(position));
        }

        // Cells next to the given cell (North, South, East, West) that are in the same room.
        // All clues like "next to ..." use this method, so the rules are in one place:
        // - a diagonal cell is not a neighbour;
        // - a cell behind a wall (another room) is not a neighbour;
        // - cells outside the grid are skipped.
        // Blocked cells (a table, a wardrobe) ARE returned: the clue "next to the table"
        // needs them. If you need only cells where a character can stand,
        // filter the result with LevelData.IsBlocked.
        // The order of the result is the order of Directions.All.
        // Throws an exception if the position is outside the grid or the cell has no room.
        public IReadOnlyList<GridPosition> GetNeighboursInSameRoom(GridPosition position)
        {
            GridCell cell = GetCell(position);

            // Without this check two cells with NoRoom would look like "the same room".
            if (!cell.HasRoom)
                throw new ArgumentException($"The cell {position} has no room.", nameof(position));

            List<GridPosition> neighbours = new List<GridPosition>();
            foreach (Direction direction in Directions.All)
            {
                GridPosition neighbourPosition = position.Neighbour(direction);

                // A cell on the edge of the map has no neighbour on that side.
                // GetCell would throw here, so we skip such positions before it.
                if (!IsInside(neighbourPosition))
                    continue;

                if (GetCell(neighbourPosition).RoomId != cell.RoomId)
                    continue;

                neighbours.Add(neighbourPosition);
            }

            return neighbours;
        }

        // All walls of the map: the edge of the map and the borders between rooms.
        // Every wall is returned only once. The wall between two cells can be named in two
        // ways ("East of (0, 1)" is the same wall as "West of (1, 1)"), so we use one rule:
        // every cell checks only its North and East sides. The South and West sides are
        // checked only on the edge of the map, where there is no other cell to do it.
        // A cell without a room is checked too: if we skipped it, its North and East walls
        // would be lost, because nobody else checks them.
        // The order of the walls is not defined. Do not rely on it.
        public IReadOnlyList<GridWall> GetWalls()
        {
            List<GridWall> walls = new List<GridWall>();

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);
                    int roomId = GetCell(position).RoomId;

                    AddWallIfPresent(position, Direction.North, roomId, walls);
                    AddWallIfPresent(position, Direction.East, roomId, walls);

                    if (y == 0)
                        AddWallIfPresent(position, Direction.South, roomId, walls);

                    if (x == 0)
                        AddWallIfPresent(position, Direction.West, roomId, walls);
                }
            }

            return walls;
        }

        // Is there a wall on this side of the cell: the edge of the map or another room?
        // The same rule as GetWalls, so the drawing (objects pushed to a wall) and
        // the walls on the screen always agree.
        // Throws for a position outside the grid and for an unknown Direction:
        // both are bugs in the code. Call IsInside first if the position can be outside.
        public bool HasWall(GridPosition position, Direction side)
        {
            int roomId = GetCell(position).RoomId;

            // Neighbour throws for an unknown Direction, so the side is checked there.
            return HasWallOn(position, roomId, side);
        }

        // Is there a wall on this side of the cell: the edge of the map or another room?
        // roomId is the room of the cell. The caller has already read it,
        // so we do not read the same cell four times.
        // A NoRoom neighbour of a room is a wall too: it is not our room.
        // But there is no wall between two NoRoom cells.
        private bool HasWallOn(GridPosition position, int roomId, Direction side)
        {
            GridPosition neighbourPosition = position.Neighbour(side);

            // IsInside first: GetCell throws outside the grid.
            return !IsInside(neighbourPosition) || GetCell(neighbourPosition).RoomId != roomId;
        }

        private void AddWallIfPresent(GridPosition position, Direction side, int roomId, List<GridWall> walls)
        {
            if (HasWallOn(position, roomId, side))
                walls.Add(new GridWall(position, side));
        }
    }
}
