namespace Crimedoku.Domain.Grid
{
    /// <summary>
    /// One piece of a wall: it stands on one side of one cell and is one cell long.
    /// The wall between two cells could be named from both of them, but GridData.GetWalls
    /// always uses the South or the West cell, so every wall has only one name there.
    /// </summary>
    public readonly struct GridWall
    {
        public GridPosition Position { get; }
        public Direction Side { get; }

        public GridWall(GridPosition position, Direction side)
        {
            Position = position;
            Side = side;
        }
    }
}
