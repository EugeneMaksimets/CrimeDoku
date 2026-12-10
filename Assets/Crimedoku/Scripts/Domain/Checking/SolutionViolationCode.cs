namespace Crimedoku.Domain.Checking
{
    /// <summary>
    /// Which rule of the solution the player's placement breaks.
    /// Each code is one rule, so the UI can choose how to highlight it.
    /// These are not level errors (see LevelErrorCode): the level is fine,
    /// only the current placement of the player is wrong.
    /// </summary>
    public enum SolutionViolationCode
    {
        // Two or more characters stand in the same row.
        RowConflict,

        // Two or more characters stand in the same column.
        ColumnConflict,

        // A clue of one character is false for the current placement.
        ClueViolated,

        // Three or more people are in the victim's room:
        // the victim must be alone with the killer.
        TooManyInVictimRoom,

        // The victim is alone in the room and every character is placed:
        // nobody can come to the room anymore, so the killer is missing.
        VictimAlone
    }
}
