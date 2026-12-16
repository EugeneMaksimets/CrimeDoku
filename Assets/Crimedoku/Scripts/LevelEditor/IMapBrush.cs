namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// What the mouse does with the cells of the map during one stroke.
    /// The window makes a new brush for every stroke, so a brush can remember
    /// what happened since the mouse button was pressed.
    /// A new tool = a new class with this interface.
    /// </summary>
    public interface IMapBrush
    {
        // The mouse is on the cell (x, y). It comes many times for the same cell.
        // Returns true if the level was changed, so the map must be drawn again.
        bool Touch(int x, int y);
    }
}
