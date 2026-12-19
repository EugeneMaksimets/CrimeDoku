using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.MapObjects;

namespace Crimedoku.Domain.Level
{
    // Part of LevelValidator. Object rules: where objects stand on the map.
    // The order of all rules is in Validate (LevelValidator.cs).
    public sealed partial class LevelValidator
    {
        // Rule: every cell of an object must be inside the grid.
        // An object outside the grid can not be drawn, and nobody can stand on it.
        // Other object rules call Grid.GetCell, which throws outside the grid, so they skip such objects.
        private static void ValidateObjectsInsideGrid(LevelData level, List<LevelValidationError> errors)
        {
            foreach (MapObject mapObject in level.Objects)
            {
                if (!IsObjectInsideGrid(level.Grid, mapObject))
                    errors.Add(LevelValidationError.ObjectOutsideGrid(mapObject.Id));
            }
        }

        // Rule: every object has its own id.
        // Clues and validator errors point to an object by its id. With two objects
        // with the same id, nobody knows which object is meant.
        // This rule does not use the grid, so objects outside the grid are checked too.
        private static void ValidateObjectIdsAreUnique(LevelData level, List<LevelValidationError> errors)
        {
            HashSet<int> seenIds = new HashSet<int>();
            HashSet<int> reportedIds = new HashSet<int>();

            foreach (MapObject mapObject in level.Objects)
            {
                // Same trick as for characters: seenIds.Add returns false for a repeat,
                // reportedIds.Add returns false if we already reported this id.
                if (!seenIds.Add(mapObject.Id) && reportedIds.Add(mapObject.Id))
                    errors.Add(LevelValidationError.DuplicateObjectId(mapObject.Id));
            }
        }

        // Rule: two objects can not stand on the same cell.
        // A cell with a sofa and a table at the same time can not be drawn, and it is
        // not clear if a character can stand there. LevelData does not throw in this case:
        // it gives the cell to the first object, and this rule reports the problem.
        // This rule does not use the grid, so objects outside the grid are checked too.
        private static void ValidateObjectsDoNotOverlap(LevelData level, List<LevelValidationError> errors)
        {
            // Cells that already have an object, and cells we already reported.
            // Same trick as for ids, but the key is a cell, not an id.
            HashSet<GridPosition> seenPositions = new HashSet<GridPosition>();
            HashSet<GridPosition> reportedPositions = new HashSet<GridPosition>();

            foreach (MapObject mapObject in level.Objects)
            {
                foreach (GridPosition position in mapObject.Positions)
                {
                    // We look at the list of objects, not at LevelData.TryGetObjectAt:
                    // TryGetObjectAt sees only the first object on a cell, so it can not find an overlap.
                    if (!seenPositions.Add(position) && reportedPositions.Add(position))
                        errors.Add(LevelValidationError.ObjectsOverlap(position));
                }
            }
        }

        // Rule: all cells of an object are in the same room.
        // A clue like "sat on the sofa in the kitchen" makes sense only if the whole sofa
        // is in the kitchen. A cell without a room (NoRoom) counts as one more "room" here,
        // so a sofa half in a room and half on a cell without a room is an error too.
        private static void ValidateObjectIsInOneRoom(LevelData level, List<LevelValidationError> errors)
        {
            foreach (MapObject mapObject in level.Objects)
            {
                // ValidateObjectsInsideGrid already reported this object,
                // and Grid.GetCell would throw for a cell outside the grid.
                if (!IsObjectInsideGrid(level.Grid, mapObject))
                    continue;

                // HashSet keeps each room id only once, so Count = number of different rooms.
                HashSet<int> roomIds = new HashSet<int>();
                foreach (GridPosition position in mapObject.Positions)
                {
                    GridCell cell = level.Grid.GetCell(position);
                    roomIds.Add(cell.RoomId);
                }

                if (roomIds.Count > 1)
                    errors.Add(LevelValidationError.ObjectInSeveralRooms(mapObject.Id));
            }
        }

        // Rule: all cells of an object are one connected piece (by sides, not by diagonal).
        // "On the sofa" means "on any cell of the sofa": two separate parts would be
        // two sofas with one id, and a clue about them would be confusing.
        // IsConnected does not use the grid, so objects outside the grid are checked too.
        private static void ValidateObjectIsConnected(LevelData level, List<LevelValidationError> errors)
        {
            foreach (MapObject mapObject in level.Objects)
            {
                if (!IsConnected(mapObject.Positions))
                    errors.Add(LevelValidationError.ObjectDisconnected(mapObject.Id));
            }
        }

        // Rule: an object fills a whole rectangle (1x1, 2x1, 2x2...), an L or a T is not allowed.
        // Every object is drawn with one picture of its size, and a picture is always
        // a rectangle: an L of 3 cells would be drawn as a 2x2 picture over a free cell.
        // A disconnected object is skipped: ValidateObjectIsConnected already reported it,
        // and a second error about the same mistake would only confuse.
        // It does not use the grid, so objects outside the grid are checked too.
        private static void ValidateObjectIsRectangle(LevelData level, List<LevelValidationError> errors)
        {
            foreach (MapObject mapObject in level.Objects)
            {
                if (IsConnected(mapObject.Positions) && !IsRectangle(mapObject.Positions))
                    errors.Add(LevelValidationError.ObjectNotRectangle(mapObject.Id));
            }
        }

        // The cells fill their bounding box exactly when there are width * height of them.
        // Positions has no repeats (MapObject removes them), so counting is enough.
        private static bool IsRectangle(IReadOnlyList<GridPosition> positions)
        {
            int width = positions.Max(position => position.X) - positions.Min(position => position.X) + 1;
            int height = positions.Max(position => position.Y) - positions.Min(position => position.Y) + 1;

            return positions.Count == width * height;
        }

        // True if ALL cells of the object are inside the grid. One cell outside is enough for false.
        private static bool IsObjectInsideGrid(GridData grid, MapObject mapObject)
        {
            return mapObject.Positions.All(position => grid.IsInside(position));
        }
    }
}
