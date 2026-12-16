using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Checking;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Solving
{
    /// <summary>
    /// Answers the question "does this level have exactly one solution?".
    /// It tries placements with backtracking: put a character on a cell, check the rules,
    /// go to the next character; if the rules are broken, take the character back
    /// and try the next cell. It stops at the second solution: for uniqueness
    /// "two" and "a thousand" mean the same (decisions 2026-12-13, Architecture).
    /// It does not read level.Solution: it looks for solutions by the rules only.
    /// A broken level does not throw: the solver honestly finds 0, 1 or 2 solutions,
    /// and LevelValidator reports what is wrong.
    /// </summary>
    public static class UniquenessSolver
    {
        // More is never needed: two solutions already mean "not unique".
        private const int MaxSolutions = 2;

        // A null level is a bug in the code, so we throw.
        // With weak clues on a big grid the search can take minutes. The level editor runs it
        // in another thread and stops it with the token: then it throws
        // OperationCanceledException. Without a token it always works to the end.
        public static UniquenessResult Solve(LevelData level, CancellationToken cancellationToken = default)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            // Rows and columns use one size in SearchPositions, so a not square grid
            // can not be searched. LevelValidator reports it (NotSquare).
            if (level.Grid.Width != level.Grid.Height)
                return new UniquenessResult(Array.Empty<Solution>());

            // Two characters with one id would break the dictionary below.
            // LevelValidator reports it (DuplicateCharacterId).
            // Ids 0 or less are impossible: CharacterData does not allow them.
            if (HasDuplicateIds(level.Characters))
                return new UniquenessResult(Array.Empty<Solution>());

            // Candidate cells of every character, found once before the search:
            // its own clues with the character alone on the map (see CandidateCells).
            // The victim has no clues, so all free cells are its candidates.
            Dictionary<int, IReadOnlyList<GridPosition>> candidatesByCharacter =
                new Dictionary<int, IReadOnlyList<GridPosition>>();

            foreach (CharacterData character in level.Characters)
            {
                IReadOnlyList<Clue> characterClues = level.Clues
                    .Where(clue => clue.CharacterId == character.Id)
                    .ToList();

                IReadOnlyList<GridPosition> candidates =
                    CandidateCells.Find(level, character.Id, characterClues);

                // Nowhere to stand: no solution at all, the search is not needed.
                if (candidates.Count == 0)
                    return new UniquenessResult(Array.Empty<Solution>());

                candidatesByCharacter.Add(character.Id, candidates);
            }

            // The character with the fewest cells goes first: a small choice at the top
            // makes the whole tree of tries smaller.
            // OrderBy in LINQ is stable: with the same count the order of level.Characters
            // stays, so the search is the same every time.
            List<CharacterData> order = level.Characters
                .OrderBy(character => candidatesByCharacter[character.Id].Count)
                .ToList();

            // Without a victim the victim's room is never Satisfied, so nothing can be
            // solved (LevelValidator reports WrongVictimCount). With two victims
            // the first one is used, like everywhere (LevelData.TryGetVictim).
            if (!level.TryGetVictim(out CharacterData victim))
                return new UniquenessResult(Array.Empty<Solution>());

            SearchPositions positions = new SearchPositions(level.Grid.Width);

            List<Solution> solutions = new List<Solution>(MaxSolutions);

            // A local function, not a static field: every Solve call has its own
            // positions and solutions, so two calls never disturb each other.
            void Search(int index)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (solutions.Count >= MaxSolutions)
                    return;

                // Everybody is placed. Every step on the way had no violations,
                // but only now the victim's room can be "Satisfied" (exactly 2 people),
                // so IsSolved is asked here.
                if (index == order.Count)
                {
                    SolutionCheckResult result = SolutionChecker.Check(level, positions);

                    if (result.IsSolved)
                        solutions.Add(positions.CreateSolution());

                    return;
                }

                CharacterData character = order[index];

                IReadOnlyList<GridPosition> candidates = candidatesByCharacter[character.Id];

                foreach (GridPosition position in candidates)
                {
                    if (solutions.Count >= MaxSolutions)
                        return;

                    // One character per row and per column: a busy line is skipped
                    // before Place, because Place throws for it.
                    if (!positions.IsRowFree(position.Y) ||
                        !positions.IsColumnFree(position.X))
                        continue;

                    positions.Place(character.Id, position);

                    // finally: the character always goes back, even after a "return"
                    // in a deeper call. Place is before "try": if it throws,
                    // there is nobody to remove.
                    try
                    {
                        SolutionCheckResult result = SolutionChecker.Check(level, positions);

                        // Pruning: a branch with a violation is thrown away at once.
                        // It is safe because Violated is final (decision 2026-12-10):
                        // characters placed later can not make a broken clue true again,
                        // and 3 people in the victim's room stay 3. So no solution is lost.
                        // IsSolved can not be used here: it is false while somebody
                        // is in the hand, and the search would stop at the first character.
                        // The second check is the early victim's room check, see below.
                        if (result.Violations.Count == 0
                            && CanVictimStillHaveCompany(level, victim, candidatesByCharacter, positions))
                            Search(index + 1);
                    }
                    finally
                    {
                        positions.Remove(character.Id);
                    }
                }
            }

            Search(0);

            return new UniquenessResult(solutions);
        }

        // HashSet.Add returns false when the id is already in the set.
        private static bool HasDuplicateIds(IReadOnlyList<CharacterData> characters)
        {
            HashSet<int> ids = new HashSet<int>();

            foreach (CharacterData character in characters)
            {
                if (!ids.Add(character.Id))
                    return true;
            }

            return false;
        }

        // Early check of the victim's room: can the victim still get company?
        // Without it VictimAlone is found only when everybody is placed, and the whole
        // tree under a hopeless branch is tried (8x8 without clues took 5.6 minutes).
        // Returns false only when the branch is surely dead: the victim is alone in its
        // room and nobody in the hand has a candidate cell in that room with a free row
        // and a free column. It is safe (no solution is lost): deeper in the search rows
        // and columns only get busy, never free, so such a cell can not appear later.
        private static bool CanVictimStillHaveCompany(
            LevelData level,
            CharacterData victim,
            Dictionary<int, IReadOnlyList<GridPosition>> candidatesByCharacter,
            SearchPositions positions)
        {
            // The victim is not placed yet, so we cannot know its room.
            if (!positions.TryGetPosition(victim.Id, out GridPosition victimPosition))
                return true;

            int victimRoomId = level.Grid.GetCell(victimPosition).RoomId;

            // A broken level: the victim stands on a cell without a room. It is in no room,
            // so it can never be "alone with the killer in a room": the branch is dead.
            // SolutionChecker adds no violation for it (only IsSolved is false),
            // so we must check it here. Also RoomHeadcount.Take throws for NoRoom.
            if (victimRoomId == GridCell.NoRoom)
                return false;

            RoomHeadcount headcount = RoomHeadcount.Take(level, positions, victimRoomId);

            // The victim already has company (CharacterIds counts the victim too).
            // Too many characters are found by SolutionChecker (TooManyInVictimRoom).
            if (headcount.CharacterIds.Count >= LevelValidator.VictimRoomCharacterCount)
                return true;

            // Check whether at least one character in hand can still enter
            // the victim's room using a free row and a free column.
            // The candidates were found before the search, so it is cheap.
            foreach (CharacterData character in level.Characters)
            {
                if (positions.TryGetPosition(character.Id, out _))
                    continue;

                IReadOnlyList<GridPosition> candidates =
                    candidatesByCharacter[character.Id];

                foreach (GridPosition candidate in candidates)
                {
                    if (level.Grid.GetCell(candidate).RoomId != victimRoomId)
                        continue;

                    if (!positions.IsRowFree(candidate.Y))
                        continue;

                    if (!positions.IsColumnFree(candidate.X))
                        continue;

                    return true;
                }
            }

            return false;
        }
    }
}
