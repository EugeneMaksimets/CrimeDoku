using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Level
{
    /// <summary>
    /// Checks that a level (the map, the characters and the solution) follows the game rules
    /// (see Game Concept in Notion).
    /// It does not throw exceptions for a bad level - it collects all problems
    /// and returns them, so a level designer can see everything at once.
    /// It does NOT check that the puzzle has only one solution - that will be the solver's job.
    /// </summary>
    public sealed class LevelValidator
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
        // and more than 3 do not fit (decision 2026-12-10).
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

        // How to add a new rule: write a new private static method with the same
        // parameters as ValidateConnectivity and call it here.
        // A rule about the solution goes inside the "if" at the end.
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

            ValidateCharacterCount(level, errors);

            ValidateVictimCount(level, errors);

            ValidateCharacterIdsAreUnique(level, errors);

            ValidateCharacterNamesAreUnique(level, errors);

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

        // Rule: the grid must be square (N x N).
        // N characters stand one per row and one per column,
        // so the number of rows and columns must be the same.
        private static void ValidateGridIsSquare(LevelData level, List<LevelValidationError> errors)
        {
            GridData grid = level.Grid;
            if (grid.Width != grid.Height)
                errors.Add(LevelValidationError.GridNotSquare(grid.Width, grid.Height));
        }

        // Rule: N must be from MinGridSize to MaxGridSize.
        // Less than 3 is not a puzzle: we need the victim and at least 2 suspects,
        // or the killer is clear at once. More than 12 does not fit on a phone screen.
        // Width and height are checked one by one, because a non-square grid
        // can be too small on one side only (for example 5x2).
        private static void ValidateGridSize(LevelData level, List<LevelValidationError> errors)
        {
            GridData grid = level.Grid;
            if (!IsSizeInRange(grid.Width) || !IsSizeInRange(grid.Height))
                errors.Add(LevelValidationError.GridSizeOutOfRange(grid.Width, grid.Height));
        }

        private static bool IsSizeInRange(int size)
        {
            return size >= MinGridSize && size <= MaxGridSize;
        }

        // Rule: a level must have at least MinRoomCount rooms.
        // With one room everybody stands together, nobody is alone with the victim,
        // so there is no killer. There is no maximum: empty rooms are allowed,
        // and the screen size is a question of level design, not of this check.
        private static void ValidateRoomCount(LevelData level, List<LevelValidationError> errors)
        {
            if (level.Rooms.Count < MinRoomCount)
                errors.Add(LevelValidationError.TooFewRooms(level.Rooms.Count));
        }

        // Rule: every cell must belong to a room.
        // The whole map is split into rooms (a street or a garden is also a room).
        // Blocked cells too: furniture stands inside a room.
        private static void ValidateEveryCellHasRoom(LevelData level, List<LevelValidationError> errors)
        {
            for (int x = 0; x < level.Grid.Width; x++)
            {
                for (int y = 0; y < level.Grid.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);
                    GridCell cell = level.Grid.GetCell(position);
                    if (!cell.HasRoom)
                        errors.Add(LevelValidationError.CellHasNoRoom(position));
                }
            }
        }

        // Rule: every column must have at least one free (not Blocked) cell.
        // One character must stand in each column, and nobody can stand on furniture.
        // A column made only of Blocked cells makes the level impossible to solve.
        private static void ValidateEveryColumnHasFreeCell(LevelData level, List<LevelValidationError> errors)
        {
            for (int x = 0; x < level.Grid.Width; x++)
            {
                bool isFree = false;
                for (int y = 0; y < level.Grid.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);
                    isFree = !level.IsBlocked(position);
                    if (isFree)
                        break;
                }

                if (!isFree)
                    errors.Add(LevelValidationError.ColumnHasNoFreeCell(x));
            }
        }

        // Rule: every row must have at least one free (not Blocked) cell.
        // Same reason as for columns: one character must stand in each row.
        private static void ValidateEveryRowHasFreeCell(LevelData level, List<LevelValidationError> errors)
        {
            for (int y = 0; y < level.Grid.Height; y++)
            {
                bool isFree = false;
                for (int x = 0; x < level.Grid.Width; x++)
                {
                    GridPosition position = new GridPosition(x, y);
                    isFree = !level.IsBlocked(position);
                    if (isFree)
                        break;
                }

                if (!isFree)
                    errors.Add(LevelValidationError.RowHasNoFreeCell(y));
            }
        }

        // Rule: every room must be one connected area, not several separate parts.
        private static void ValidateConnectivity(LevelData level, List<LevelValidationError> errors)
        {
            foreach (RoomData room in level.Rooms)
            {
                if (!IsConnected(room.Positions))
                    errors.Add(LevelValidationError.RoomDisconnected(room.RoomId));
            }
        }

        // Rule: every room must have at least one free (not Blocked) cell.
        // A room full of furniture can never have a character in it,
        // so it is useless for the puzzle. Most likely the level designer made a mistake.
        private static void ValidateEveryRoomHasFreeCell(LevelData level, List<LevelValidationError> errors)
        {
            foreach (RoomData room in level.Rooms)
            {
                bool isFree = false;
                IReadOnlyList<GridPosition> positions = room.Positions;
                foreach (GridPosition position in positions)
                {
                    isFree = !level.IsBlocked(position);
                    if (isFree)
                        break;
                }

                if (!isFree)
                    errors.Add(LevelValidationError.RoomHasNoFreeCell(room.RoomId));
            }
        }

        // Rule: every room of the grid has a name.
        // Clues and the level screen call a room by its name ("was in the kitchen").
        // Without a name the player would see an empty place.
        private static void ValidateEveryRoomHasName(LevelData level, List<LevelValidationError> errors)
        {
            foreach (RoomData room in level.Rooms)
            {
                if (!level.TryGetRoomInfo(room.RoomId, out _))
                    errors.Add(LevelValidationError.RoomHasNoName(room.RoomId));
            }
        }

        // Rule: every room name belongs to a room that exists in the grid.
        // Most likely a typo of the level designer: the name is for room 7,
        // but the grid has room 8.
        private static void ValidateEveryRoomInfoHasRoom(LevelData level, List<LevelValidationError> errors)
        {
            // Two names for the same missing room give one error, not two
            // (ValidateRoomInfoIdsAreUnique reports the repeat itself).
            HashSet<int> reportedIds = new HashSet<int>();

            foreach (RoomInfo roomInfo in level.RoomInfos)
            {
                if (!level.TryGetRoom(roomInfo.RoomId, out _) && reportedIds.Add(roomInfo.RoomId))
                    errors.Add(LevelValidationError.RoomInfoWithoutRoom(roomInfo.RoomId));
            }
        }

        // Rule: one room has one name.
        // With two names it is not clear which one to show. LevelData takes the first one,
        // and this rule tells the level designer about the problem.
        // One error for each repeated id, like for character and object ids.
        private static void ValidateRoomInfoIdsAreUnique(LevelData level, List<LevelValidationError> errors)
        {
            HashSet<int> seenIds = new HashSet<int>();
            HashSet<int> reportedIds = new HashSet<int>();

            foreach (RoomInfo roomInfo in level.RoomInfos)
            {
                if (!seenIds.Add(roomInfo.RoomId) && reportedIds.Add(roomInfo.RoomId))
                    errors.Add(LevelValidationError.DuplicateRoomInfo(roomInfo.RoomId));
            }
        }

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

        // Rule: an N x N grid has exactly N characters,
        // because one character stands in each row and in each column.
        // If the grid is not square, N is not defined (width or height?).
        // GridNotSquare already reports the problem, so we skip this rule:
        // a second error would only confuse the level designer.
        private static void ValidateCharacterCount(LevelData level, List<LevelValidationError> errors)
        {
            GridData grid = level.Grid;
            if (grid.Width != grid.Height)
                return;

            int expectedCount = grid.Width;
            if (level.Characters.Count != expectedCount)
                errors.Add(LevelValidationError.WrongCharacterCount(level.Characters.Count, expectedCount));
        }

        // Rule: exactly one character is the victim.
        // No victim - there is no murder. Two victims - "alone with the victim" has no meaning.
        private static void ValidateVictimCount(LevelData level, List<LevelValidationError> errors)
        {
            int victimCount = level.Characters.Count(character => character.Role == CharacterRole.Victim);
            if (victimCount != RequiredVictimCount)
                errors.Add(LevelValidationError.WrongVictimCount(victimCount));
        }

        // Rule: every character has its own id.
        // Placement finds characters by id, so two characters with one id can not both be placed.
        // One error for each repeated id, even if the id is used 3 times.
        private static void ValidateCharacterIdsAreUnique(LevelData level, List<LevelValidationError> errors)
        {
            HashSet<int> seenIds = new HashSet<int>();
            HashSet<int> reportedIds = new HashSet<int>();

            foreach (CharacterData character in level.Characters)
            {
                // seenIds.Add returns false if the id was already there - so it is a repeat.
                // reportedIds.Add returns false if we already reported this id.
                if (!seenIds.Add(character.Id) && reportedIds.Add(character.Id))
                    errors.Add(LevelValidationError.DuplicateCharacterId(character.Id));
            }
        }

        // Rule: every character has a cell in the solution.
        // The answer must place all N characters, one in each row and column.
        // One error for each character without a cell, so the designer sees all of them.
        private static void ValidateEveryCharacterHasCell(LevelData level, List<LevelValidationError> errors)
        {
            foreach (CharacterData character in level.Characters)
            {
                if (!level.Solution.TryGetPosition(character.Id, out _))
                    errors.Add(LevelValidationError.CharacterNotInSolution(character.Id));
            }
        }

        // Rule: every character in the solution is a character of the level.
        // Most likely a typo of the level designer: the solution has character 4,
        // but the level has 1, 2 and 3. Together with CharacterNotInSolution(3)
        // the designer sees at once where the typo is.
        // The other solution rules skip such characters: they are already reported.
        private static void ValidateSolutionHasOnlyKnownCharacters(LevelData level, List<LevelValidationError> errors)
        {
            // LevelData can not find a character by id, so we make a set of ids.
            // Ids are unique here: DuplicateCharacterId is a blocking error.
            HashSet<int> characterIds = new HashSet<int>(level.Characters.Select(character => character.Id));

            // We go through the solution, not through the characters: the question is
            // "is this solution entry a real character?". The ids are sorted,
            // so the errors always come in the same order.
            foreach (int characterId in level.Solution.CharacterIds)
            {
                if (!characterIds.Contains(characterId))
                    errors.Add(LevelValidationError.SolutionUnknownCharacter(characterId));
            }
        }

        // Rule: every character of the solution stands inside the grid.
        // This is the first rule about cells. The next ones (Blocked, rows and columns,
        // the victim's room) skip cells outside the grid: they are already reported here,
        // and Grid.GetCell throws outside the grid. Like the object rules after ObjectOutsideGrid.
        private static void ValidateSolutionInsideGrid(LevelData level, List<LevelValidationError> errors)
        {
            // We go through the characters, not through the solution, so unknown
            // characters are skipped by themselves (they are already reported
            // as SolutionUnknownCharacter).
            // GetSolutionCellsOnGrid is not used here: this rule needs exactly
            // the cells that it skips.
            foreach (CharacterData character in level.Characters)
            {
                // No cell: already reported as CharacterNotInSolution.
                if (!level.Solution.TryGetPosition(character.Id, out GridPosition position))
                    continue;

                if (!level.Grid.IsInside(position))
                    errors.Add(LevelValidationError.SolutionOutsideGrid(character.Id, position));
            }
        }

        // Rule: no character of the solution stands on a Blocked cell (a table, a wardrobe...).
        // The player can not put a character there, so such a level can never be solved.
        // A sofa is fine: IsBlocked is false for objects you can stand on.
        private static void ValidateSolutionOnFreeCells(LevelData level, List<LevelValidationError> errors)
        {
            // Only cells inside the grid: IsBlocked does not check the grid bounds,
            // so a table outside the grid on the same cell would give a second, confusing error.
            foreach ((CharacterData character, GridPosition position) in GetSolutionCellsOnGrid(level))
            {
                if (level.IsBlocked(position))
                    errors.Add(LevelValidationError.SolutionOnBlockedCell(character.Id, position));
            }
        }

        // Rule: in the solution no row has more than one character.
        // We check "not more than one", not "exactly one": with N characters on an N x N grid
        // it is the same. An empty row means somebody has no cell or stands outside
        // the grid, and that is already reported by other rules.
        // One error for each bad row, not for each extra character: three characters
        // in one row are still one problem.
        // A character on a Blocked cell is counted: it still stands in a real row,
        // and "two in one row" is a different problem from "on a table".
        private static void ValidateSolutionOneCharacterPerRow(LevelData level, List<LevelValidationError> errors)
        {
            // All counted cells are inside the grid, so the row is always
            // from 0 to Height - 1 and can be the index in the array.
            int[] characterCountByRow = new int[level.Grid.Height];

            foreach ((CharacterData _, GridPosition position) in GetSolutionCellsOnGrid(level))
                characterCountByRow[position.Y]++;

            // Going through the array gives the errors in the order of rows: 0, 1, 2...
            for (int row = 0; row < characterCountByRow.Length; row++)
            {
                if (characterCountByRow[row] > 1)
                    errors.Add(LevelValidationError.SolutionRowConflict(row));
            }
        }

        // Rule: in the solution no column has more than one character.
        // The same as ValidateSolutionOneCharacterPerRow, but with X instead of Y.
        private static void ValidateSolutionOneCharacterPerColumn(LevelData level, List<LevelValidationError> errors)
        {
            int[] characterCountByColumn = new int[level.Grid.Width];

            foreach ((CharacterData _, GridPosition position) in GetSolutionCellsOnGrid(level))
                characterCountByColumn[position.X]++;

            for (int column = 0; column < characterCountByColumn.Length; column++)
            {
                if (characterCountByColumn[column] > 1)
                    errors.Add(LevelValidationError.SolutionColumnConflict(column));
            }
        }

        // Rule: in the solution the victim is alone with the killer:
        // the victim's room has exactly VictimRoomCharacterCount characters.
        // Only characters on the grid are counted (see GetSolutionCellsOnGrid).
        // A character on a table is counted: it still stands in this room.
        // If another character is outside the grid, the victim can be alone on the grid -
        // then we report it too: the rule says what it sees on the grid,
        // and the designer sees that one error comes from the other.
        private static void ValidateVictimAloneWithKiller(LevelData level, List<LevelValidationError> errors)
        {
            List<(CharacterData character, GridPosition position)> solutionCells =
                GetSolutionCellsOnGrid(level);

            // There is exactly one victim here: WrongVictimCount is a blocking error.
            CharacterData victim = null;
            GridPosition victimPosition = default;

            foreach ((CharacterData character, GridPosition position) in solutionCells)
            {
                if (character.Role != CharacterRole.Victim)
                    continue;

                victim = character;
                victimPosition = position;
                break;
            }

            // The victim is not in the list: no cell or outside the grid.
            // That is already reported, and the victim has no room to check.
            if (victim == null)
                return;

            // Every cell has a room here: CellHasNoRoom is a blocking error.
            GridCell victimCell = level.Grid.GetCell(victimPosition);
            int victimRoomId = victimCell.RoomId;

            // The victim is counted too, so a correct room gives 2, not 1.
            int characterCountInRoom = 0;

            foreach ((CharacterData _, GridPosition position) in solutionCells)
            {
                GridCell cell = level.Grid.GetCell(position);

                if (cell.RoomId == victimRoomId)
                    characterCountInRoom++;
            }

            if (characterCountInRoom != VictimRoomCharacterCount)
                errors.Add(LevelValidationError.VictimNotAloneWithKiller(victimRoomId, characterCountInRoom));
        }

        // Rule: two characters can not have the same name key.
        // Clues name other characters ("next to Anna"). With two Annas the player
        // can not know which one the clue means.
        // One error for each character whose name was already used by an earlier character,
        // with the id of that later character: the level designer sees exactly
        // whom to rename (three Annas -> two errors). The first one keeps the name.
        // Keys are compared exactly (case matters): they are technical ids,
        // not the text the player reads.
        // Not a blocking error: the solution rules do not read names.
        private static void ValidateCharacterNamesAreUnique(LevelData level, List<LevelValidationError> errors)
        {
            HashSet<string> seenNames = new HashSet<string>();

            foreach (CharacterData character in level.Characters)
            {
                if (!seenNames.Add(character.NameKey))
                    errors.Add(LevelValidationError.DuplicateCharacterName(character.Id));
            }
        }

        // Rule 30: a clue can not name the victim as the other character
        // ("in one room with the victim"). The player must find the victim's room alone.
        // One error per bad clue, with its index in level.Clues.
        // An other character that is not in the level is skipped: it is a different problem.
        // "The victim has a clue" (the owner is the victim) is rule 17, not this one.
        private static void ValidateCluesDoNotPointAtVictim(LevelData level, List<LevelValidationError> errors)
        {
            // "for", not "foreach": we need the index for the error.
            for (int i = 0; i < level.Clues.Count; i++)
            {
                // Only clues with another character can point at the victim.
                if (level.Clues[i] is not IOtherCharacterClue otherCharacterClue)
                    continue;

                int otherId = otherCharacterClue.OtherCharacterId;
                foreach (CharacterData character in level.Characters)
                {
                    if (character.Id == otherId && character.Role == CharacterRole.Victim)
                    {
                        errors.Add(LevelValidationError.ClueAboutVictim(i));
                        break;
                    }
                }
            }
        }

        // Every character a clue names must be in the level: the owner of the clue
        // and, for clues like "in one room with Boris", the other character too.
        // A typo in the level file or a character removed by the generator can break this.
        // One error per missing id, so a clue with two unknown ids gives two errors
        // with the same ClueIndex.
        private static void ValidateClueCharactersExist(LevelData level, List<LevelValidationError> errors)
        {
            // All ids once, so each check below is fast.
            HashSet<int> characterIds = new HashSet<int>(level.Characters.Select(character => character.Id));

            for (int i = 0; i < level.Clues.Count; i++)
            {
                // Every clue has an owner, so this check is for all clue types.
                int characterId = level.Clues[i].CharacterId;
                if (!characterIds.Contains(characterId))
                    errors.Add(LevelValidationError.ClueUnknownCharacter(i, characterId));

                // Only some clues name one more character.
                if (level.Clues[i] is not IOtherCharacterClue otherCharacterClue)
                    continue;

                int otherCharacterId = otherCharacterClue.OtherCharacterId;
                if (!characterIds.Contains(otherCharacterId))
                    errors.Add(LevelValidationError.ClueUnknownCharacter(i, otherCharacterId));
            }
        }

        // A room named by a clue ("was in the kitchen") must be on the map.
        // We look at level.Rooms (made from the grid), not at RoomInfos: a name without
        // cells is a different error (RoomInfoWithoutRoom), and the player can not stand there.
        private static void ValidateClueRoomExists(LevelData level, List<LevelValidationError> errors)
        {
            // All room ids once, so each check below is fast.
            HashSet<int> roomIds = new HashSet<int>(level.Rooms.Select(room => room.RoomId));

            for (int i = 0; i < level.Clues.Count; i++)
            {
                // Only clues that name a room.
                if (level.Clues[i] is not IRoomClue roomClue)
                    continue;

                // No room named ("in a corner of his room"): nothing to check.
                if (roomClue.RoomId is not int roomId)
                    continue;

                if (!roomIds.Contains(roomId))
                    errors.Add(LevelValidationError.ClueUnknownRoom(i, roomId));
            }
        }

        // An object type named by a clue ("sat on the sofa", "next to the stove")
        // must be on the map: at least one object of this type.
        // Otherwise the clue is always false, and the level has no correct answer.
        // We compare type Ids, not MapObjectType objects, the same way the clues do.
        private static void ValidateClueObjectTypeExists(LevelData level, List<LevelValidationError> errors)
        {
            // All type Ids of the map once, so each check below is fast.
            HashSet<string> objectTypeIds = new HashSet<string>(level.Objects.Select(mapObject => mapObject.Type.Id));

            for (int i = 0; i < level.Clues.Count; i++)
            {
                // Only clues that name an object type.
                if (level.Clues[i] is not IObjectTypeClue objectTypeClue)
                    continue;

                if (!objectTypeIds.Contains(objectTypeClue.ObjectTypeId))
                    errors.Add(LevelValidationError.ClueUnknownObjectType(i));
            }
        }

        // "Sat on the table" can never be true: nobody can stand on a table.
        // "Did not sit on the table" is always true, so it is useless too (decision 2026-12-12).
        // "Stood next to the table" is fine, so this rule is only for OnObjectClue
        // and NotOnObjectClue.
        // Here we check the exact classes, not IObjectTypeClue: the rule is about
        // the meaning "stands ON the object", not about "the clue has an object type".
        private static void ValidateOnObjectCluesCanStandOn(LevelData level, List<LevelValidationError> errors)
        {
            for (int i = 0; i < level.Clues.Count; i++)
            {
                // Both classes are IObjectTypeClue, so the cast below is safe.
                if (level.Clues[i] is not (OnObjectClue or NotOnObjectClue))
                    continue;

                string objectTypeId = ((IObjectTypeClue)level.Clues[i]).ObjectTypeId;

                // CanStandOn belongs to the type, so the first object of this type is enough.
                MapObject mapObject = level.Objects.FirstOrDefault(
                    obj => obj.Type.Id == objectTypeId);

                // No object of this type on the map: ClueUnknownObjectType already
                // reports it. One problem, one error.
                if (mapObject == null)
                    continue;

                if (!mapObject.Type.CanStandOn)
                    errors.Add(LevelValidationError.ClueOnBlockedObject(i));
            }
        }

        // Rule 19: every clue is true for the solution of the level designer.
        // A false clue means the level has no correct answer: the player places everybody
        // honestly, and the clue is still red.
        // It is a solution rule: it reads level.Solution, so it runs only without
        // blocking errors (with a broken map or two victims the answers are only noise).
        // Only Violated is an error. Unknown on the full solution means the owner or
        // the other character has no cell or is not in the level, and other rules
        // already report that (CharacterNotInSolution, ClueUnknownCharacter).
        // One problem, one error: a clue that already has an error is skipped.
        // For example, "in room 9" with no room 9 is always false, but ClueUnknownRoom
        // already tells the designer the real reason.
        private static void ValidateCluesTrueForSolution(LevelData level, List<LevelValidationError> errors)
        {
            // "for", not "foreach": we need the index for the error.
            for (int clueIndex = 0; clueIndex < level.Clues.Count; clueIndex++)
            {
                if (HasClueError(clueIndex, errors))
                    continue;

                Clue clue = level.Clues[clueIndex];

                // Each clue knows its own rule, so a new kind of clue needs no change here.
                ClueStatus status = clue.Evaluate(level, level.Solution);

                if (status == ClueStatus.Violated)
                    errors.Add(LevelValidationError.ClueFalseForSolution(clueIndex));
            }
        }

        // Rule 17 (first part): the victim owns no clue.
        // The victim has no clue card: "was alone with the killer" is a fixed UI text,
        // and the victim's room is checked by its own rule (decision 2026-12-10).
        // "A clue NAMES the victim as the other character" is rule 30, not this one.
        // A clue rule, not a solution rule: it does not read the solution, so it runs
        // even with blocking errors. Not a blocking error itself.
        // It runs before rule 19, so a false clue of the victim gives only this error.
        // An owner that is not in the level is not a victim, so it is skipped by itself
        // (ClueUnknownCharacter reports it).
        private static void ValidateVictimHasNoClues(LevelData level, List<LevelValidationError> errors)
        {
            // A set, not one id: with no victim or with two victims (WrongVictimCount,
            // a broken level) the rule still checks every victim and does not throw.
            HashSet<int> victimIds = new HashSet<int>(
                level.Characters
                    .Where(character => character.Role == CharacterRole.Victim)
                    .Select(character => character.Id));

            // "for", not "foreach": we need the index for the error.
            for (int clueIndex = 0; clueIndex < level.Clues.Count; clueIndex++)
            {
                if (victimIds.Contains(level.Clues[clueIndex].CharacterId))
                    errors.Add(LevelValidationError.VictimHasClue(clueIndex));
            }
        }

        // Rule 17 (second part) and rule 29: every suspect owns from MinCluesPerSuspect
        // to MaxCluesPerSuspect clues. One error per suspect, not per extra clue:
        // four clues of Anna are one problem.
        // The victim is not checked here: it must own no clues (ValidateVictimHasNoClues).
        // A clue rule, not a solution rule: it does not read the solution, so it runs
        // even with blocking errors.
        private static void ValidateEverySuspectHasOneToThreeClues(LevelData level, List<LevelValidationError> errors)
        {
            // How many clues each character owns: one pass over the clues,
            // then each suspect is one fast lookup. A character with no clues is not
            // in the dictionary, TryGetValue then gives 0.
            Dictionary<int, int> countCluesById = new Dictionary<int, int>();
            foreach (Clue clue in level.Clues)
            {
                countCluesById.TryGetValue(clue.CharacterId, out int count);
                countCluesById[clue.CharacterId] = ++count;
            }

            // Ids used by two or more characters (the same trick as in ValidateCharacterIdsAreUnique).
            // A clue keeps only an id, so with a repeated id we can not say whose clue it is,
            // and "how many clues has character 1" has no answer.
            HashSet<int> seenIds = new HashSet<int>();
            HashSet<int> repeatedIds = new HashSet<int>();
            foreach (CharacterData character in level.Characters)
            {
                if (!seenIds.Add(character.Id))
                    repeatedIds.Add(character.Id);
            }

            foreach (CharacterData character in level.Characters)
            {
                if (character.Role != CharacterRole.Suspect)
                    continue;

                // Already reported as DuplicateCharacterId: one problem, one error.
                if (repeatedIds.Contains(character.Id))
                    continue;

                countCluesById.TryGetValue(character.Id, out int clueCount);

                if (clueCount < MinCluesPerSuspect || clueCount > MaxCluesPerSuspect)
                    errors.Add(LevelValidationError.SuspectClueCountOutOfRange(character.Id, clueCount));
            }
        }

        // Rule 31: one character has no two clues that say the same thing.
        // A repeat gives a strange card ("was in the kitchen, in the kitchen") and takes
        // one of the 3 places on the card for nothing.
        // One error for each repeat (the later clue), like DuplicateCharacterName:
        // the designer sees which clue to delete. Three equal clues give two errors.
        // Two loops (n * n) are fine: a level has at most 33 clues (11 suspects * 3).
        // A clue rule: it does not read the solution, so it runs even with blocking errors.
        // A repeated clue still counts in rule 17 (it is still on the card),
        // and rules 18 and 19 skip it: if it is false, the first clue is already reported.
        private static void ValidateCluesAreNotRepeated(LevelData level, List<LevelValidationError> errors)
        {
            for (int i = 1; i < level.Clues.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    if (level.Clues[i].IsSameAs(level.Clues[j]))
                    {
                        errors.Add(LevelValidationError.DuplicateClue(i));

                        // One error per clue, even if it repeats two earlier clues.
                        break;
                    }
                }
            }
        }

        // Rule 18: the level has a starting character, so the player knows where to begin.
        // A suspect is a starting one if its clues, read alone, leave exactly one cell
        // (decision 2026-12-12, variant B: the whole card, not one clue - "in a corner
        // of the kitchen" is two clues that give one cell only together).
        // One error for the whole level, not one per suspect: most suspects are
        // not starting ones, and that is normal.
        // It is a solution rule: the solution is not read, but with a broken map
        // (no rooms, not square) the answer would be only noise.
        // Clues that already have an error are skipped, like in rule 19:
        // "in room 9" with no room 9 says Violated everywhere and would remove every cell.
        private static void ValidateStartingCharacter(LevelData level, List<LevelValidationError> errors)
        {
            foreach (CharacterData character in level.Characters)
            {
                // The victim has no clues (rule 17), so it can not be the starting one.
                if (character.Role != CharacterRole.Suspect)
                    continue;

                // The clues of this character without errors, found once and not on every cell.
                // We go by index, because errors know a clue only by its index.
                List<Clue> characterClues = new List<Clue>();
                for (int clueIndex = 0; clueIndex < level.Clues.Count; clueIndex++)
                {
                    Clue clue = level.Clues[clueIndex];
                    if (clue.CharacterId == character.Id && !HasClueError(clueIndex, errors))
                        characterClues.Add(clue);
                }

                // One starting character is enough.
                if (CountPossibleCells(level, character.Id, characterClues) == 1)
                    return;
            }

            errors.Add(LevelValidationError.NoStartingCharacter());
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

        // True if ALL cells of the object are inside the grid. One cell outside is enough for false.
        private static bool IsObjectInsideGrid(GridData grid, MapObject mapObject)
        {
            return mapObject.Positions.All(position => grid.IsInside(position));
        }

        // True if some rule already reported a problem with this clue.
        // Errors that are not about clues have ClueIndex null, and "null == 3" is false,
        // so they never match.
        private static bool HasClueError(int clueIndex, List<LevelValidationError> errors)
        {
            foreach (LevelValidationError error in errors)
            {
                if (error.ClueIndex == clueIndex)
                    return true;
            }

            return false;
        }

        // True if no blocking error was found (see BlockingErrorCodes).
        // Call it only after all map and character rules.
        private static bool IsReadyForSolutionCheck(List<LevelValidationError> errors)
        {
            return !errors.Any(error => BlockingErrorCodes.Contains(error.Code));
        }

        // The characters of the solution that really stand on the grid, with their cells.
        // Most solution rules need exactly this list, so the "who do we skip" logic
        // lives in one place, and all these rules skip the same characters:
        // - unknown characters: we go through level.Characters, so they are not in the loop
        //   (already reported as SolutionUnknownCharacter);
        // - characters without a cell (already reported as CharacterNotInSolution);
        // - characters outside the grid (already reported as SolutionOutsideGrid).
        //   Grid.GetCell throws outside the grid, so the rules can use any cell from this list.
        // The order is the order of level.Characters.
        private static List<(CharacterData character, GridPosition position)> GetSolutionCellsOnGrid(LevelData level)
        {
            List<(CharacterData character, GridPosition position)> cells = new List<(CharacterData character, GridPosition position)>();

            foreach (CharacterData character in level.Characters)
            {
                if (!level.Solution.TryGetPosition(character.Id, out GridPosition position))
                    continue;

                if (!level.Grid.IsInside(position))
                    continue;

                cells.Add((character, position));
            }

            return cells;
        }

        // How many free cells are possible for one character, if it stands alone on the map
        // (everybody else is in the hand, see SingleCharacterPosition).
        // A cell is possible if no clue says Violated there. Unknown does not remove a cell:
        // "in one room with Boris" says nothing while Boris is in the hand.
        // Blocked cells are skipped: nobody can stand there.
        // It stops at 2: rule 18 only asks "exactly one?", so the exact big number is not needed.
        private static int CountPossibleCells(LevelData level, int characterId, IReadOnlyList<Clue> clues)
        {
            int possibleCells = 0;

            for (int x = 0; x < level.Grid.Width; x++)
            {
                for (int y = 0; y < level.Grid.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);

                    if (level.IsBlocked(position))
                        continue;

                    ICharacterPositions characterPositions = new SingleCharacterPosition(characterId, position);

                    // One Violated clue is enough to remove the cell.
                    bool isPossible = true;
                    foreach (Clue clue in clues)
                    {
                        if (clue.Evaluate(level, characterPositions) == ClueStatus.Violated)
                        {
                            isPossible = false;
                            break;
                        }
                    }

                    if (isPossible)
                        possibleCells++;

                    // Two cells already: not a starting character, the rest does not matter.
                    if (possibleCells > 1)
                        return possibleCells;
                }
            }

            return possibleCells;
        }
    }
}
