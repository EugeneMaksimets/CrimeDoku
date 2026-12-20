using System;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Level
{
    /// <summary>
    /// One problem that LevelValidator found in a level.
    /// It is a code plus data, not a text message. Because of this:
    /// - tests check the meaning of the error, so they do not break when the text changes;
    /// - other code (for example, a level editor) can show the bad cell or room;
    /// - the text for the player can be translated later.
    /// </summary>
    public readonly struct LevelValidationError : IEquatable<LevelValidationError>
    {
        public LevelErrorCode Code { get; }

        // Where the problem is. Each kind of error fills only the fields it needs,
        // all other fields stay null. See the factory methods below.
        public GridPosition? Position { get; }
        public int? RoomId { get; }
        public int? Row { get; }
        public int? Column { get; }
        public int? GridWidth { get; }
        public int? GridHeight { get; }
        public int? RoomCount { get; }
        public int? CharacterCount { get; }
        public int? ExpectedCharacterCount { get; }
        public int? VictimCount { get; }
        public int? CharacterId { get; }
        public int? ObjectId { get; }

        // How many clues a suspect owns (SuspectClueCountOutOfRange).
        public int? ClueCount { get; }

        // The index of the clue in level.Clues. Clues have no id, so the editor
        // finds the clue by its place in the list.
        public int? ClueIndex { get; }

        // Private, so nobody can create an error with a wrong set of fields.
        // Use the factory methods instead.
        // Every field except the code is null by default, so a factory names
        // only the fields of its own error and does not repeat "null" many times.
        private LevelValidationError(
            LevelErrorCode code,
            GridPosition? position = null,
            int? roomId = null,
            int? column = null,
            int? row = null,
            int? gridWidth = null,
            int? gridHeight = null,
            int? roomCount = null,
            int? characterCount = null,
            int? expectedCharacterCount = null,
            int? victimCount = null,
            int? characterId = null,
            int? objectId = null,
            int? clueIndex = null,
            int? clueCount = null)
        {
            Code = code;
            Position = position;
            RoomId = roomId;
            Row = row;
            Column = column;
            GridWidth = gridWidth;
            GridHeight = gridHeight;
            RoomCount = roomCount;
            CharacterCount = characterCount;
            ExpectedCharacterCount = expectedCharacterCount;
            VictimCount = victimCount;
            CharacterId = characterId;
            ObjectId = objectId;
            ClueIndex = clueIndex;
            ClueCount = clueCount;
        }

        public static LevelValidationError GridNotSquare(int width, int height)
        {
            return new LevelValidationError(LevelErrorCode.GridNotSquare, gridWidth: width, gridHeight: height);
        }

        public static LevelValidationError GridSizeOutOfRange(int width, int height)
        {
            return new LevelValidationError(LevelErrorCode.GridSizeOutOfRange, gridWidth: width, gridHeight: height);
        }

        public static LevelValidationError TooFewRooms(int roomCount)
        {
            return new LevelValidationError(LevelErrorCode.TooFewRooms, roomCount: roomCount);
        }

        public static LevelValidationError CellHasNoRoom(GridPosition position)
        {
            return new LevelValidationError(LevelErrorCode.CellHasNoRoom, position: position);
        }

        public static LevelValidationError RowHasNoFreeCell(int row)
        {
            return new LevelValidationError(LevelErrorCode.RowHasNoFreeCell, row: row);
        }

        public static LevelValidationError ColumnHasNoFreeCell(int column)
        {
            return new LevelValidationError(LevelErrorCode.ColumnHasNoFreeCell, column: column);
        }

        public static LevelValidationError RoomDisconnected(int roomId)
        {
            return new LevelValidationError(LevelErrorCode.RoomDisconnected, roomId: roomId);
        }

        public static LevelValidationError RoomHasNoFreeCell(int roomId)
        {
            return new LevelValidationError(LevelErrorCode.RoomHasNoFreeCell, roomId: roomId);
        }

        // A room of the grid has no RoomInfo.
        public static LevelValidationError RoomHasNoName(int roomId)
        {
            return new LevelValidationError(LevelErrorCode.RoomHasNoName, roomId: roomId);
        }

        // A RoomInfo has an id that no cell of the grid has. One error for each id.
        public static LevelValidationError RoomInfoWithoutRoom(int roomId)
        {
            return new LevelValidationError(LevelErrorCode.RoomInfoWithoutRoom, roomId: roomId);
        }

        // Two or more RoomInfo with the same id. One error for each repeated id.
        public static LevelValidationError DuplicateRoomInfo(int roomId)
        {
            return new LevelValidationError(LevelErrorCode.DuplicateRoomInfo, roomId: roomId);
        }

        // Keeps both numbers, so the level designer sees how many characters to add or remove.
        public static LevelValidationError WrongCharacterCount(int characterCount, int expectedCount)
        {
            return new LevelValidationError(
                LevelErrorCode.WrongCharacterCount,
                characterCount: characterCount,
                expectedCharacterCount: expectedCount);
        }

        public static LevelValidationError WrongVictimCount(int victimCount)
        {
            return new LevelValidationError(LevelErrorCode.WrongVictimCount, victimCount: victimCount);
        }

        public static LevelValidationError DuplicateCharacterId(int characterId)
        {
            return new LevelValidationError(LevelErrorCode.DuplicateCharacterId, characterId: characterId);
        }

        // One error for the whole object, even if several of its cells are outside.
        public static LevelValidationError ObjectOutsideGrid(int objectId)
        {
            return new LevelValidationError(LevelErrorCode.ObjectOutsideGrid, objectId: objectId);
        }

        // One error for each repeated id, even if the id is used three times or more.
        public static LevelValidationError DuplicateObjectId(int objectId)
        {
            return new LevelValidationError(LevelErrorCode.DuplicateObjectId, objectId: objectId);
        }

        // One error for each cell, even if three or more objects stand on it.
        // The error is about a cell, not an object: with repeated ids an object id
        // would not say which object it is, but a level editor can always show a cell.
        public static LevelValidationError ObjectsOverlap(GridPosition position)
        {
            return new LevelValidationError(LevelErrorCode.ObjectsOverlap, position: position);
        }

        // One error for the whole object, even if it touches three rooms or more.
        public static LevelValidationError ObjectInSeveralRooms(int objectId)
        {
            return new LevelValidationError(LevelErrorCode.ObjectInSeveralRooms, objectId: objectId);
        }

        // One error for the whole object, even if it is split into three parts or more.
        public static LevelValidationError ObjectDisconnected(int objectId)
        {
            return new LevelValidationError(LevelErrorCode.ObjectDisconnected, objectId: objectId);
        }

        // A connected object that does not fill its rectangle, for example an L of 3 cells.
        public static LevelValidationError ObjectNotRectangle(int objectId)
        {
            return new LevelValidationError(LevelErrorCode.ObjectNotRectangle, objectId: objectId);
        }

        public static LevelValidationError CharacterNotInSolution(int characterId)
        {
            return new LevelValidationError(LevelErrorCode.CharacterNotInSolution, characterId: characterId);
        }

        public static LevelValidationError SolutionUnknownCharacter(int characterId)
        {
            return new LevelValidationError(LevelErrorCode.SolutionUnknownCharacter, characterId: characterId);
        }

        public static LevelValidationError SolutionOutsideGrid(int characterId, GridPosition position)
        {
            return new LevelValidationError(LevelErrorCode.SolutionOutsideGrid, characterId: characterId, position: position);
        }

        public static LevelValidationError SolutionOnBlockedCell(int characterId, GridPosition position)
        {
            return new LevelValidationError(LevelErrorCode.SolutionOnBlockedCell, characterId: characterId, position: position);
        }

        public static LevelValidationError SolutionRowConflict(int row)
        {
            return new LevelValidationError(LevelErrorCode.SolutionRowConflict, row: row);
        }

        public static LevelValidationError SolutionColumnConflict(int column)
        {
            return new LevelValidationError(LevelErrorCode.SolutionColumnConflict, column: column);
        }

        public static LevelValidationError VictimNotAloneWithKiller(int roomId, int characterCount)
        {
            return new LevelValidationError(LevelErrorCode.VictimNotAloneWithKiller, roomId: roomId, characterCount: characterCount);
        }

        public static LevelValidationError DuplicateCharacterName(int characterId)
        {
            return new LevelValidationError(LevelErrorCode.DuplicateCharacterName, characterId: characterId);
        }

        public static LevelValidationError DuplicateCharacterPortrait(int characterId)
        {
            return new LevelValidationError(LevelErrorCode.DuplicateCharacterPortrait, characterId: characterId);
        }

        // A clue says "with the victim" or "south of the victim" (Game Concept, rule 30).
        public static LevelValidationError ClueAboutVictim(int clueIndex)
        {
            return new LevelValidationError(LevelErrorCode.ClueAboutVictim, clueIndex: clueIndex);
        }

        // A clue names a character that is not in level.Characters
        // (the owner of the clue or the other character). CharacterId is the missing id.
        public static LevelValidationError ClueUnknownCharacter(int clueIndex, int characterId)
        {
            return new LevelValidationError(LevelErrorCode.ClueUnknownCharacter, clueIndex: clueIndex, characterId: characterId);
        }

        // A clue names a room that has no cells on the map. RoomId is the missing room.
        public static LevelValidationError ClueUnknownRoom(int clueIndex, int roomId)
        {
            return new LevelValidationError(LevelErrorCode.ClueUnknownRoom, clueIndex: clueIndex, roomId: roomId);
        }

        // A clue names an object type that no object on the map has.
        // Only ClueIndex: the error has no field for a type id (a string), and it is not needed.
        // A clue has only one type, so the editor takes it from the clue itself.
        public static LevelValidationError ClueUnknownObjectType(int clueIndex)
        {
            return new LevelValidationError(LevelErrorCode.ClueUnknownObjectType, clueIndex: clueIndex);
        }

        // A clue "was on an object of type T", but nobody can stand on T (a table).
        // Only ClueIndex, like ClueUnknownObjectType: the type is in the clue itself.
        public static LevelValidationError ClueOnBlockedObject(int clueIndex)
        {
            return new LevelValidationError(LevelErrorCode.ClueOnBlockedObject, clueIndex: clueIndex);
        }

        // Rule 19: a clue is false for the solution of the level designer.
        // Then the level has no correct answer: an honest player would still see a red clue.
        // Only ClueIndex: the clue itself says what is wrong.
        public static LevelValidationError ClueFalseForSolution(int clueIndex)
        {
            return new LevelValidationError(LevelErrorCode.ClueFalseForSolution, clueIndex: clueIndex);
        }

        // Rule 17 (first part): the owner of a clue is the victim.
        // The victim has no clue card: "was alone with the killer" is a fixed UI text.
        // Only ClueIndex: the owner is in the clue itself.
        public static LevelValidationError VictimHasClue(int clueIndex)
        {
            return new LevelValidationError(LevelErrorCode.VictimHasClue, clueIndex: clueIndex);
        }

        // Rule 17 (second part) and rule 29: a suspect owns too few or too many clues.
        // CharacterId says whom to fix, ClueCount says how many clues there are now
        // (0 = "add a clue", 4 = "remove one").
        public static LevelValidationError SuspectClueCountOutOfRange(int characterId, int clueCount)
        {
            return new LevelValidationError(
                LevelErrorCode.SuspectClueCountOutOfRange,
                characterId: characterId,
                clueCount: clueCount);
        }

        // Rule 18: no suspect has clues that, read alone, leave exactly one cell.
        // The player has no place to begin. No fields: it is a problem of the whole level.
        public static LevelValidationError NoStartingCharacter()
        {
            return new LevelValidationError(LevelErrorCode.NoStartingCharacter);
        }

        // Rule 31: a clue repeats an earlier clue of the same character
        // (Clue.IsSameAs: the same kind and the same data).
        // ClueIndex is the later clue, the one to delete.
        public static LevelValidationError DuplicateClue(int clueIndex)
        {
            return new LevelValidationError(LevelErrorCode.DuplicateClue, clueIndex: clueIndex);
        }

        // Used in test messages and logs, so a person can read the error.
        // This text is for developers only, not for the player.
        public override string ToString()
        {
            return Code switch
            {
                LevelErrorCode.GridNotSquare => $"Grid must be square, got {GridWidth}x{GridHeight}.",
                LevelErrorCode.CellHasNoRoom => $"Cell {Position} has no room.",
                LevelErrorCode.RowHasNoFreeCell => $"Row {Row} has no free cell.",
                LevelErrorCode.ColumnHasNoFreeCell => $"Column {Column} has no free cell.",
                LevelErrorCode.RoomDisconnected => $"Room {RoomId} is disconnected.",
                LevelErrorCode.RoomHasNoFreeCell => $"Room {RoomId} has no free cell.",
                LevelErrorCode.GridSizeOutOfRange =>
                    $"Grid size must be from {LevelValidator.MinGridSize}x{LevelValidator.MinGridSize} to {LevelValidator.MaxGridSize}x{LevelValidator.MaxGridSize}, got {GridWidth}x{GridHeight}.",
                LevelErrorCode.TooFewRooms =>
                    $"Level must have at least {LevelValidator.MinRoomCount} rooms, got {RoomCount}.",
                LevelErrorCode.WrongCharacterCount =>
                    $"Level must have {ExpectedCharacterCount} characters, got {CharacterCount}.",
                LevelErrorCode.WrongVictimCount =>
                    $"Level must have exactly {LevelValidator.RequiredVictimCount} victim, got {VictimCount}.",
                LevelErrorCode.DuplicateCharacterId => $"Character id {CharacterId} is used more than once.",
                LevelErrorCode.ObjectOutsideGrid => $"Object {ObjectId} is outside the grid.",
                LevelErrorCode.DuplicateObjectId => $"Object id {ObjectId} is used more than once.",
                LevelErrorCode.ObjectsOverlap => $"Cell {Position} has more than one object.",
                LevelErrorCode.ObjectInSeveralRooms => $"Object {ObjectId} is in more than one room.",
                LevelErrorCode.ObjectDisconnected => $"Object {ObjectId} is not connected.",
                LevelErrorCode.ObjectNotRectangle => $"Object {ObjectId} is not a rectangle.",
                LevelErrorCode.RoomHasNoName => $"Room {RoomId} has no name.",
                LevelErrorCode.RoomInfoWithoutRoom => $"Room info {RoomId} has no room in the grid.",
                LevelErrorCode.DuplicateRoomInfo => $"Room {RoomId} has more than one name.",
                LevelErrorCode.CharacterNotInSolution => $"Character {CharacterId} has no cell in the solution.",
                LevelErrorCode.SolutionUnknownCharacter => $"Solution has unknown character {CharacterId}.",
                LevelErrorCode.SolutionOutsideGrid => $"Character {CharacterId} is outside the grid at {Position}.",
                LevelErrorCode.SolutionOnBlockedCell => $"Character {CharacterId} is on a blocked cell {Position}.",
                LevelErrorCode.SolutionRowConflict => $"Row {Row} has more than one character in the solution.",
                LevelErrorCode.SolutionColumnConflict => $"Column {Column} has more than one character in the solution.",
                LevelErrorCode.VictimNotAloneWithKiller => $"The victim's room {RoomId} has {CharacterCount} characters in the solution, expected {LevelValidator.VictimRoomCharacterCount}.",
                LevelErrorCode.DuplicateCharacterName => $"Character {CharacterId} has a name that is already used.",
                LevelErrorCode.DuplicateCharacterPortrait => $"Character {CharacterId} has a portrait that is already used.",
                LevelErrorCode.ClueAboutVictim => $"Clue {ClueIndex} points at the victim as the other character.",
                LevelErrorCode.ClueUnknownCharacter => $"Clue {ClueIndex} uses character {CharacterId}, but the level has no such character.",
                LevelErrorCode.ClueUnknownRoom => $"Clue {ClueIndex} uses room {RoomId}, but the level has no such room.",
                LevelErrorCode.ClueUnknownObjectType => $"Clue {ClueIndex} uses an object type that no object on the map has.",
                LevelErrorCode.ClueOnBlockedObject => $"Clue {ClueIndex} puts a character on an object type nobody can stand on.",
                LevelErrorCode.ClueFalseForSolution => $"Clue {ClueIndex} is false for the level solution.",
                LevelErrorCode.VictimHasClue => $"Clue {ClueIndex} belongs to the victim, but the victim can not have clues.",
                LevelErrorCode.SuspectClueCountOutOfRange => $"Suspect {CharacterId} has {ClueCount} clues, but must have from {LevelValidator.MinCluesPerSuspect} to {LevelValidator.MaxCluesPerSuspect}.",
                LevelErrorCode.NoStartingCharacter => "No suspect has clues that leave exactly one cell: the level has no starting character.",
                LevelErrorCode.DuplicateClue => $"Clue {ClueIndex} repeats an earlier clue of the same character.",
                // For None and for new codes that were added here by mistake.
                _ => $"Unknown error: {Code}."
            };
        }

        // Two errors are equal when the code and all data are the same.
        // Tests need this to check "the result has exactly this error".
        public bool Equals(LevelValidationError other)
        {
            return Code == other.Code
                && Position == other.Position
                && RoomId == other.RoomId
                && Row == other.Row
                && Column == other.Column
                && GridWidth == other.GridWidth
                && GridHeight == other.GridHeight
                && RoomCount == other.RoomCount
                && CharacterCount == other.CharacterCount
                && ExpectedCharacterCount == other.ExpectedCharacterCount
                && VictimCount == other.VictimCount
                && CharacterId == other.CharacterId
                && ObjectId == other.ObjectId
                && ClueIndex == other.ClueIndex
                && ClueCount == other.ClueCount;
        }

        public override bool Equals(object obj)
        {
            return obj is LevelValidationError other && Equals(other);
        }

        // Rule of C#: if two objects are Equal, their hash codes must be the same.
        // So the hash uses the same fields as Equals.
        // HashCode.Combine takes at most 8 values, we have more, so we Add them one by one.
        public override int GetHashCode()
        {
            HashCode hash = new HashCode();
            hash.Add(Code);
            hash.Add(Position);
            hash.Add(RoomId);
            hash.Add(Row);
            hash.Add(Column);
            hash.Add(GridWidth);
            hash.Add(GridHeight);
            hash.Add(RoomCount);
            hash.Add(CharacterCount);
            hash.Add(ExpectedCharacterCount);
            hash.Add(VictimCount);
            hash.Add(CharacterId);
            hash.Add(ObjectId);
            hash.Add(ClueIndex);
            hash.Add(ClueCount);
            return hash.ToHashCode();
        }

        public static bool operator ==(
            LevelValidationError left,
            LevelValidationError right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(
            LevelValidationError left,
            LevelValidationError right)
        {
            return !left.Equals(right);
        }
    }
}
