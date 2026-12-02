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

    }
}
