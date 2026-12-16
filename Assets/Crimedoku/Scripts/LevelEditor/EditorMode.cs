namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// What the author edits now. It decides which palette is shown and what the mouse does on the map.
    /// </summary>
    public enum EditorMode
    {
        Rooms,
        Objects,

        // The characters, their cells in the solution and their clues.
        Characters
    }
}
