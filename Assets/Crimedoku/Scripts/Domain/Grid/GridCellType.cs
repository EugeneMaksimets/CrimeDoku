namespace Crimedoku.Domain.Grid
{
    /// <summary>
    /// Can a character stand on this cell or not.
    /// </summary>
    public enum GridCellType
    {
        // Empty floor. A character can stand here.
        Normal,

        // Furniture or another object. A character can NOT stand here,
        // but the cell still belongs to a room.
        Blocked
    }
}
