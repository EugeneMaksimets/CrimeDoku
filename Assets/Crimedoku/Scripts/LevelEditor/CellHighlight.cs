namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// A frame around a cell of the editor map. It only helps the author to see things,
    /// it is not saved in the level.
    /// </summary>
    public enum CellHighlight
    {
        None = 0,

        // The chosen character can stand here if we read only its own clues.
        PossibleCell = 1,

        // The solver found two solutions, and in this cell they are different.
        OtherSolution = 2
    }
}
