namespace Crimedoku.Domain.Level
{
    /// <summary>
    /// What kind of rule a level breaks. One value for each rule in LevelValidator.
    /// </summary>
    public enum LevelErrorCode
    {
        // The default value (0) of every enum. A real error never uses it,
        // so an empty default(LevelValidationError) does not look like a real error.
        None,
        GridNotSquare,
        CellHasNoRoom,
        RowHasNoFreeCell,
        ColumnHasNoFreeCell,
        RoomDisconnected,
        RoomHasNoFreeCell,
        GridSizeOutOfRange,
        TooFewRooms,
        WrongCharacterCount,
        WrongVictimCount,
        DuplicateCharacterId,
        ObjectOutsideGrid,
        DuplicateObjectId,
        ObjectsOverlap,
        ObjectInSeveralRooms,
        ObjectDisconnected,
        ObjectNotRectangle,
        RoomHasNoName,
        RoomInfoWithoutRoom,
        DuplicateRoomInfo,
        CharacterNotInSolution,
        SolutionUnknownCharacter,
        SolutionOutsideGrid,
        SolutionOnBlockedCell,
        SolutionRowConflict,
        SolutionColumnConflict,
        VictimNotAloneWithKiller,
        DuplicateCharacterName,
        ClueAboutVictim,
        ClueUnknownCharacter,
        ClueUnknownRoom,
        ClueUnknownObjectType,
        ClueOnBlockedObject,
        ClueFalseForSolution,
        VictimHasClue,
        SuspectClueCountOutOfRange,
        NoStartingCharacter,
        DuplicateClue,
        DuplicateCharacterPortrait
    }
}
