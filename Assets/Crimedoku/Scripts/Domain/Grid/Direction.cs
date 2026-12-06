
using System;
using System.Collections.Generic;

namespace Crimedoku.Domain.Grid
{
    /// <summary>
    /// A side of the world on the map.
    /// Rules:
    /// X increases to the East (right).
    /// Y increases to the North (up).
    /// Y = 0 is the South side (the bottom row).
    /// </summary>
    public enum Direction
    {
        North,
        South,
        East,
        West
    }

    // All 4 directions in one list, to visit the neighbours of a cell in a loop.
    // Diagonal cells are not neighbours in this game, so there are only 4.
    public static class Directions
    {
        public static readonly IReadOnlyList<Direction> All =
            Array.AsReadOnly(new[]
            {
                Direction.North,
                Direction.South,
                Direction.East,
                Direction.West
            });
    }
}
