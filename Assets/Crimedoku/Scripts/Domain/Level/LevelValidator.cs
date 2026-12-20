using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Level
{
    /// <summary>
    /// Checks that a level (the map, the characters and the solution) follows the game rules
    /// (see Game Concept in Notion).
    /// It does not throw exceptions for a bad level - it collects all problems
    /// and returns them, so a level designer can see everything at once.
    /// It does NOT check that the puzzle has only one solution - that will be the solver's job.
    /// </summary>
    public sealed partial class LevelValidator
    {
        // Size limits for N (the grid is N x N). Public, so the error text
        // and tests use the same numbers and never get out of date.
        public const int MinGridSize = 3;
        public const int MaxGridSize = 12;

        // The victim and the killer stand in one room, and the other suspects
        // must stand somewhere else. So a level needs at least 2 rooms.
        public const int MinRoomCount = 2;

        // Every level is about one murder, so there is exactly one victim.
        // All other characters are suspects. We do not check "at least 2 suspects":
        // it follows from "N characters", "N >= 3" and "exactly 1 victim".
        public const int RequiredVictimCount = 1;

        // The killer is the only character who is alone with the victim.
        // So in the solution the victim's room has exactly 2 characters: the victim and the killer.
        // With 1 there is no killer, with 3 or more it is not clear who the killer is.
        public const int VictimRoomCharacterCount = 2;

        // Rule 17 (second part) and rule 29: how many clues one suspect owns.
        // At least 1: without a clue the suspect's card is empty, the player has nothing to think about.
        // At most 3: all clues of a suspect are joined into one sentence on the card,
        // and more than 3 do not fit.
        public const int MinCluesPerSuspect = 1;
        public const int MaxCluesPerSuspect = 3;

        // Errors that block the solution rules. If the level has one of them,
        // the solution is not checked at all. An error blocks if:
        // 1) the solution rules read this data, and the data is broken
        //    (for example, two victims: we can not find "the victim's room"), or
        // 2) with this error a correct solution can not exist at all
        //    (for example, a row without a free cell), so solution errors are only noise.
        // Other errors (no room name, a bad object id, two characters with the same name,
        // a clue about the victim, an unknown character, room or object type,
        // a clue "on a table"...) do not block: they do not change the answer, so they must not hide real solution errors.
        // VictimHasClue does not block: the victim's clue is just not used.
        // SuspectClueCountOutOfRange does not block: the solution does not depend on it.
        // DuplicateClue does not block: a repeated clue is true or false like the first one.
        // NoStartingCharacter does not block: it is found by the last solution rule.
        // ClueFalseForSolution does not block either: it is found by the last solution rule,
        // so there is nothing after it to block.
        // When you add a new error code, decide on purpose if it goes here or not.
        private static readonly HashSet<LevelErrorCode> BlockingErrorCodes =
            new HashSet<LevelErrorCode>
            {
                LevelErrorCode.GridNotSquare,
                LevelErrorCode.CellHasNoRoom,
                LevelErrorCode.TooFewRooms,
                LevelErrorCode.RowHasNoFreeCell,
                LevelErrorCode.ColumnHasNoFreeCell,
                LevelErrorCode.ObjectsOverlap,
                LevelErrorCode.WrongCharacterCount,
                LevelErrorCode.WrongVictimCount,
                LevelErrorCode.DuplicateCharacterId
            };

        // The rules live in several files, one file per group (LevelValidator.MapRules.cs,
        // .RoomNameRules.cs, .ObjectRules.cs, .CharacterRules.cs, .ClueRules.cs, .SolutionRules.cs).
        // It is still one class ("partial"), so all rules see the same helpers.
        // The order of the rules is important, and it lives only here.
        // How to add a new rule: write a new private static method with the same
        // parameters as ValidateConnectivity in the file of its group, and call it here.
        // A rule about the solution goes inside the "if" at the end.
        // A new group of rules (for example, zones) gets its own new file.
        public LevelValidationResult Validate(LevelData level)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            List<LevelValidationError> errors = new List<LevelValidationError>();

            ValidateGridIsSquare(level, errors);

            ValidateGridSize(level, errors);

            ValidateRoomCount(level, errors);

            ValidateEveryCellHasRoom(level, errors);

            ValidateEveryColumnHasFreeCell(level, errors);

            ValidateEveryRowHasFreeCell(level, errors);

            ValidateConnectivity(level, errors);

            ValidateEveryRoomHasFreeCell(level, errors);

            // Room name rules: compare the rooms of the grid with the room names (RoomInfo).
            ValidateEveryRoomHasName(level, errors);

            ValidateEveryRoomInfoHasRoom(level, errors);

            ValidateRoomInfoIdsAreUnique(level, errors);

            // Object rules. "Inside the grid" is the first one: the next object rules
            // skip objects outside the grid, because Grid.GetCell throws there.
            ValidateObjectsInsideGrid(level, errors);

            ValidateObjectIdsAreUnique(level, errors);

            ValidateObjectsDoNotOverlap(level, errors);

            ValidateObjectIsInOneRoom(level, errors);

            ValidateObjectIsConnected(level, errors);

            ValidateObjectIsRectangle(level, errors);

            ValidateCharacterCount(level, errors);

            ValidateVictimCount(level, errors);

            ValidateCharacterIdsAreUnique(level, errors);

            ValidateCharacterNamesAreUnique(level, errors);

            ValidateCharacterPortraitsAreUnique(level, errors);

            // Clue rules. They are not solution rules, so they run even with blocking errors.
            ValidateCluesDoNotPointAtVictim(level, errors);

            ValidateClueCharactersExist(level, errors);

            ValidateClueRoomExists(level, errors);

            ValidateClueObjectTypeExists(level, errors);

            ValidateOnObjectCluesCanStandOn(level, errors);

            ValidateVictimHasNoClues(level, errors);

            ValidateEverySuspectHasOneToThreeClues(level, errors);

            ValidateCluesAreNotRepeated(level, errors);

            // Solution rules go last, after all map and character rules have added
            // their errors. Only then can we see if a blocking error was found.
            // If the check were at the top, the list would still be empty
            // and the solution would always be checked.
            if (IsReadyForSolutionCheck(errors))
            {
                ValidateEveryCharacterHasCell(level, errors);
                ValidateSolutionHasOnlyKnownCharacters(level, errors);
                ValidateSolutionInsideGrid(level, errors);
                ValidateSolutionOnFreeCells(level, errors);
                ValidateSolutionOneCharacterPerRow(level, errors);
                ValidateSolutionOneCharacterPerColumn(level, errors);
                ValidateVictimAloneWithKiller(level, errors);

                // Last: it skips clues that already have an error,
                // so all other clue errors must be in the list before it.
                ValidateCluesTrueForSolution(level, errors);

                // After rule 19: it skips clues with errors, false clues too.
                ValidateStartingCharacter(level, errors);
            }

            return new LevelValidationResult(errors);
        }

        // Is an area (the cells of a room or of an object) one connected piece?
        // BFS (breadth-first search), like a flood fill in a paint program:
        // start from one cell of the area and "flood" into neighbour cells of the same area.
        // If the flood reached every cell, the area is connected.
        // If some cells were not reached, the area is split into parts.
        // The list must not be empty: RoomData and MapObject never have zero cells.
        private static bool IsConnected(IReadOnlyList<GridPosition> positions)
        {
            // All cells of the area. Contains() on a HashSet is fast, and duplicates are removed,
            // so the result is right for any list, not only for lists without duplicates.
            HashSet<GridPosition> area = new HashSet<GridPosition>(positions);
            GridPosition startPosition = positions[0];

            // Cells we already reached. Prevents visiting the same cell twice.
            HashSet<GridPosition> visited = new HashSet<GridPosition>();
            visited.Add(startPosition);

            // Cells we reached but have not looked at their neighbours yet.
            Queue<GridPosition> queue = new Queue<GridPosition>();
            queue.Enqueue(startPosition);
            while (queue.Count > 0)
            {
                GridPosition current = queue.Dequeue();
                foreach (Direction direction in Directions.All)
                {
                    GridPosition next = current.Neighbour(direction);

                    // visited.Add returns false if the cell was already there,
                    // so every cell goes into the queue only once.
                    if (area.Contains(next) && visited.Add(next))
                        queue.Enqueue(next);
                }
            }

            return visited.Count == area.Count;
        }

        // True if no blocking error was found (see BlockingErrorCodes).
        // Call it only after all map and character rules.
        private static bool IsReadyForSolutionCheck(List<LevelValidationError> errors)
        {
            return !errors.Any(error => BlockingErrorCodes.Contains(error.Code));
        }
    }
}
