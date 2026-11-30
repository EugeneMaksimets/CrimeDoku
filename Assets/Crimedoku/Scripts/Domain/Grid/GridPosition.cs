using System;

namespace Crimedoku.Domain.Grid
{
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public int X { get; }
        public int Y { get; }

        public GridPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        // Fast equals without boxing
        public bool Equals(GridPosition other)
        {
            return X == other.X && Y == other.Y;
        }

        // Helper if value like object
        public override bool Equals(object obj)
        {
            return obj is GridPosition other && Equals(other);
        }

        // Generates a hash code based on both coordinates
        public override int GetHashCode() => HashCode.Combine(X, Y);

        // for Debug
        public override string ToString()
        {
            return $"({X}, {Y})";
        }

        // Allows comparing positions using the == operator
        public static bool operator ==(
            GridPosition left,
            GridPosition right)
        {
            return left.Equals(right);
        }

        // Allows comparing positions using the != operator
        public static bool operator !=(
            GridPosition left,
            GridPosition right)
        {
            return !left.Equals(right);
        }
        
    }
}

