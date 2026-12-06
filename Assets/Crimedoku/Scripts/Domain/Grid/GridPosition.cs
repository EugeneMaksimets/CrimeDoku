using System;

namespace Crimedoku.Domain.Grid
{
    /// <summary>
    /// Coordinates of a cell. X is the column, Y is the row.
    /// Two positions with the same X and Y are equal, so a position can be used
    /// as a key in HashSet and Dictionary.
    /// </summary>
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public int X { get; }
        public int Y { get; }

        public GridPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        // HashSet and Dictionary call this method to compare positions.
        // Without IEquatable they would use Equals(object), which is slower
        // because the struct must be copied into an object first ("boxing").
        public bool Equals(GridPosition other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is GridPosition other && Equals(other);
        }

        // Rule of C#: if two objects are Equal, their hash codes must be the same.
        // HashSet and Dictionary use the hash code to find items fast.
        public override int GetHashCode() => HashCode.Combine(X, Y);

        // Used in error messages and in the debugger, for example "(2, 3)".
        public override string ToString()
        {
            return $"({X}, {Y})";
        }

        public static bool operator ==(
            GridPosition left,
            GridPosition right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(
            GridPosition left,
            GridPosition right)
        {
            return !left.Equals(right);
        }

        // The next cell in the given direction.
        // Does not check the grid bounds: the result can be outside the grid
        // (for example (-1, 0)). Use GridData.IsInside to check it.
        public GridPosition Neighbour(Direction direction)
        {
            return direction switch
            {
                Direction.North => new GridPosition(X, Y + 1),
                Direction.South => new GridPosition(X, Y - 1),
                Direction.East => new GridPosition(X + 1, Y),
                Direction.West => new GridPosition(X - 1, Y),
                _ => throw new ArgumentOutOfRangeException(nameof(direction), "Invalid direction")
            };
        }

    }
}
