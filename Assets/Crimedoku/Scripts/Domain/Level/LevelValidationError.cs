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

        // Private, so nobody can create an error with a wrong set of fields.
        // Use the factory methods instead.
        private LevelValidationError(
            LevelErrorCode code,
            GridPosition? position,
            int? roomId,
            int? column,
            int? row,
            int? gridWidth,
            int? gridHeight,
            int? roomCount)
        {
            Code = code;
            Position = position;
            RoomId = roomId;
            Row = row;
            Column = column;
            GridWidth = gridWidth;
            GridHeight = gridHeight;
            RoomCount = roomCount;
        }

        public static LevelValidationError GridNotSquare(int width, int height)
        {
            return new LevelValidationError(
                code: LevelErrorCode.GridNotSquare,
                position: null,
                roomId: null,
                column: null,
                row: null,
                gridWidth: width,
                gridHeight: height,
                roomCount: null);
        }

        public static LevelValidationError GridSizeOutOfRange(int width, int height)
        {
            return new LevelValidationError(
                code: LevelErrorCode.GridSizeOutOfRange,
                position: null,
                roomId: null,
                column: null,
                row: null,
                gridWidth: width,
                gridHeight: height,
                roomCount: null);
        }

        public static LevelValidationError TooFewRooms(int roomCount)
        {
            return new LevelValidationError(
                code: LevelErrorCode.TooFewRooms,
                position: null,
                roomId: null,
                column: null,
                row: null,
                gridWidth: null,
                gridHeight: null,
                roomCount: roomCount);
        }

        public static LevelValidationError CellHasNoRoom(GridPosition position)
        {
            return new LevelValidationError(
                code: LevelErrorCode.CellHasNoRoom,
                position: position,
                roomId: null,
                column: null,
                row: null,
                gridWidth: null,
                gridHeight: null,
                roomCount: null);
        }

        public static LevelValidationError RowHasNoFreeCell(int row)
        {
            return new LevelValidationError(
                code: LevelErrorCode.RowHasNoFreeCell,
                position: null,
                roomId: null,
                column: null,
                row: row,
                gridWidth: null,
                gridHeight: null,
                roomCount: null);
        }

        public static LevelValidationError ColumnHasNoFreeCell(int column)
        {
            return new LevelValidationError(
                code: LevelErrorCode.ColumnHasNoFreeCell,
                position: null,
                roomId: null,
                column: column,
                row: null,
                gridWidth: null,
                gridHeight: null,
                roomCount: null);
        }

        public static LevelValidationError RoomDisconnected(int roomId)
        {
            return new LevelValidationError(
                code: LevelErrorCode.RoomDisconnected,
                position: null,
                roomId: roomId,
                column: null,
                row: null,
                gridWidth: null,
                gridHeight: null,
                roomCount: null);
        }

        public static LevelValidationError RoomHasNoFreeCell(int roomId)
        {
            return new LevelValidationError(
                code: LevelErrorCode.RoomHasNoFreeCell,
                position: null,
                roomId: roomId,
                column: null,
                row: null,
                gridWidth: null,
                gridHeight: null,
                roomCount: null);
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
                && RoomCount == other.RoomCount;
        }

        public override bool Equals(object obj)
        {
            return obj is LevelValidationError other && Equals(other);
        }

        // Rule of C#: if two objects are Equal, their hash codes must be the same.
        // So the hash uses the same fields as Equals.
        public override int GetHashCode()
        {
            return HashCode.Combine(Code, Position, RoomId, Row, Column, GridWidth, GridHeight, RoomCount);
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
