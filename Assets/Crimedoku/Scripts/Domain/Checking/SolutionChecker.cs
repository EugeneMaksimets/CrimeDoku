using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Checking
{
    /// <summary>
    /// Checks the player's placement against the rules of the solution:
    /// rows, columns, clues and the victim's room.
    /// It does not check the level itself (that is LevelValidator) and it does not
    /// forbid any move: the player may make mistakes, the UI only highlights them.
    /// It always returns the full result. How much of it the player sees
    /// depends on the level difficulty and is decided by the UI.
    /// It takes ICharacterPositions, not PlacementState, so it also works
    /// with the Solution of the level and later with the solver.
    /// </summary>
    public static class SolutionChecker
    {
        public static SolutionCheckResult Check(LevelData level, ICharacterPositions positions)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level), "Level cannot be null");

            if (positions == null)
                throw new ArgumentNullException(nameof(positions), "Positions cannot be null");

            // Found once and given to every rule, so all rules count the same characters.
            List<(CharacterData character, GridPosition position)> placedCharacters = GetPlacedCharacters(level, positions);

            // Found in one place for the victim's rule and for IsSolved, so they never disagree.
            // A character outside the grid is not in placedCharacters, so it is "not placed".
            bool allPlaced = placedCharacters.Count == level.Characters.Count;

            // Order of violations: all rows first (0, 1, 2...), then all columns,
            // then clues (in the order of level.Clues), then the victim's room.
            // The UI and the tests rely on this order.
            List<SolutionViolation> violations = new List<SolutionViolation>();

            AddLineConflicts(
                level.Grid.Height,
                placedCharacters,
                position => position.Y,
                SolutionViolation.RowConflict,
                violations);

            AddLineConflicts(
                level.Grid.Width,
                placedCharacters,
                position => position.X,
                SolutionViolation.ColumnConflict,
                violations);

            List<ClueStatus> clueStatuses = EvaluateClues(level, positions, violations);
            ClueStatus victimRoomStatus = EvaluateVictimRoom(level, positions, placedCharacters, allPlaced, violations);

            return new SolutionCheckResult(violations, clueStatuses, victimRoomStatus, allPlaced);
        }

        // Rule: the victim is alone with the killer, so the victim's room has exactly
        // LevelValidator.VictimRoomCharacterCount people (the victim too).
        // The same constant as in LevelValidator, so the level and the game never disagree.
        // Like a clue, the answer is final only when characters placed later can not change it.
        // Characters only come from the hand, nobody leaves a room:
        // - the victim is in the hand -> Unknown;
        // - the victim is on a cell without a room (a broken level) -> Violated;
        // - 3 or more in the room -> Violated at once (nobody can leave);
        // - somebody is still in the hand -> Unknown (somebody can still come);
        // - exactly 2 and everybody placed -> Satisfied;
        // - the victim alone and everybody placed -> Violated (nobody can come).
        // A level without a victim or with two victims is a mistake of the level designer
        // (LevelValidator reports it). We do not throw here: no victim gives Unknown,
        // with two victims we take the first one, like LevelValidator.
        private static ClueStatus EvaluateVictimRoom(
            LevelData level,
            ICharacterPositions positions,
            List<(CharacterData character, GridPosition position)> placedCharacters,
            bool allPlaced,
            List<SolutionViolation> violations)
        {
            CharacterData victim = null;

            // This value is never used: if the victim is not found, we return before.
            int victimRoomId = GridCell.NoRoom;

            foreach ((CharacterData character, GridPosition position) in placedCharacters)
            {
                if (character.Role == CharacterRole.Victim)
                {
                    victim = character;
                    victimRoomId = level.Grid.GetCell(position).RoomId;
                    break;
                }
            }

            if (victim == null)
                return ClueStatus.Unknown;

            // A broken level: the victim stands on a cell without a room.
            // Then it is in no room, so it can not be "alone with the killer in a room".
            // Broken data never makes a rule true. No violation is added: there is no code
            // for it, and IsSolved is false anyway, because it needs Satisfied here.
            // This check must be before RoomHeadcount.Take: it throws for NoRoom.
            if (victimRoomId == GridCell.NoRoom)
                return ClueStatus.Violated;

            // The counting lives in RoomHeadcount, one place for all rules:
            // a character on a table is counted, a cell without a room is not.
            // We use only CharacterIds from it, not AnyoneInHand: allPlaced also treats
            // a character outside the grid as "not placed", like IsSolved does.
            RoomHeadcount headcount = RoomHeadcount.Take(level, positions, victimRoomId);
            IReadOnlyList<int> idsInRoom = headcount.CharacterIds;

            // This check is first: "too many" is final even when somebody is in the hand.
            if (idsInRoom.Count > LevelValidator.VictimRoomCharacterCount)
            {
                violations.Add(SolutionViolation.TooManyInVictimRoom(victimRoomId, idsInRoom));
                return ClueStatus.Violated;
            }

            if (!allPlaced)
                return ClueStatus.Unknown;

            if (idsInRoom.Count == LevelValidator.VictimRoomCharacterCount)
                return ClueStatus.Satisfied;

            violations.Add(SolutionViolation.VictimAlone(victimRoomId, victim.Id));
            return ClueStatus.Violated;
        }

        // Rule: every clue is true for the placement.
        // Returns the status of every clue and adds a violation for every false clue.
        // - The status is added for every clue, so index i of the list is clue i.
        // - Only Violated is a violation. Unknown is not: the character
        //   may still be in the hand, so we can not say yet.
        // - We do not stop at the first false clue: the result is always full.
        // Each clue knows its own rule (Clue.Evaluate), so a new kind of clue
        // does not need any change here.
        private static List<ClueStatus> EvaluateClues(
            LevelData level,
            ICharacterPositions positions,
            List<SolutionViolation> violations)
        {
            List<ClueStatus> clueStatuses = new List<ClueStatus>(level.Clues.Count);

            // "for" and not "foreach": the violation needs the index of the clue,
            // so the UI can find the clue card.
            for (int clueIndex = 0; clueIndex < level.Clues.Count; clueIndex++)
            {
                Clue clue = level.Clues[clueIndex];
                ClueStatus status = clue.Evaluate(level, positions);
                clueStatuses.Add(status);

                if (status == ClueStatus.Violated)
                    violations.Add(SolutionViolation.ClueViolated(clueIndex, clue.CharacterId));
            }

            return clueStatuses;
        }

        // Rule: no row (or column) has more than one character.
        // Rows and columns use the same code, only two things are different,
        // so the caller gives them:
        // - getLine: which line a cell is in (Y for a row, X for a column);
        // - createViolation: which violation to make (RowConflict or ColumnConflict).
        // One violation for each bad line, not for each extra character:
        // three characters in one row are still one problem, like in LevelValidator.
        private static void AddLineConflicts(
            int lineCount,
            List<(CharacterData character, GridPosition position)> placedCharacters,
            Func<GridPosition, int> getLine,
            Func<int, IEnumerable<int>, SolutionViolation> createViolation,
            List<SolutionViolation> violations)
        {
            // All placed cells are inside the grid (see GetPlacedCharacters),
            // so the line is always from 0 to lineCount - 1 and can be the index.
            // new List<int>[n] is an array of nulls, so we create each list here.
            List<int>[] idsByLine = new List<int>[lineCount];
            for (int line = 0; line < lineCount; line++)
                idsByLine[line] = new List<int>();

            foreach ((CharacterData character, GridPosition position) in placedCharacters)
                idsByLine[getLine(position)].Add(character.Id);

            // Going through the array gives the violations in the order of lines: 0, 1, 2...
            for (int line = 0; line < lineCount; line++)
            {
                if (idsByLine[line].Count > 1)
                    violations.Add(createViolation(line, idsByLine[line]));
            }
        }

        // The characters that stand on the grid, with their cells,
        // in the order of level.Characters. We skip:
        // - characters in the hand (TryGetPosition returns false);
        // - characters outside the grid. PlacementService never allows it,
        //   but the positions can come from somewhere else (a Solution with a mistake),
        //   so we skip them like LevelValidator does, instead of throwing.
        //   Then the rules can use any cell from this list as an array index.
        private static List<(CharacterData character, GridPosition position)> GetPlacedCharacters(
            LevelData level,
            ICharacterPositions positions)
        {
            List<(CharacterData character, GridPosition position)> placedCharacters =
                new List<(CharacterData character, GridPosition position)>();

            foreach (CharacterData character in level.Characters)
            {
                if (!positions.TryGetPosition(character.Id, out GridPosition position))
                    continue;

                if (!level.Grid.IsInside(position))
                    continue;

                placedCharacters.Add((character, position));
            }

            return placedCharacters;
        }
    }
}
