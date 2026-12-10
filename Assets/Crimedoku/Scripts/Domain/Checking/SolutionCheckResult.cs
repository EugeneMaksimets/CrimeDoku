using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Clues;

namespace Crimedoku.Domain.Checking
{
    /// <summary>
    /// What SolutionChecker found in the player's placement.
    /// It always has the full answer: every violation and the status of every rule.
    /// How much of it the player sees (now, after "Accuse", or only
    /// "something is wrong") depends on the level difficulty and is decided by the UI.
    /// IsSolved is the win check. It checks the rules, it does not compare
    /// the placement with level.Solution: the solver makes sure the solution is unique,
    /// so the answer is the same, but if the solver has a bug, a player with
    /// an honest placement still wins.
    /// </summary>
    public sealed class SolutionCheckResult
    {
        // Read-only copy: code that gets the result can not add or remove violations.
        public IReadOnlyList<SolutionViolation> Violations { get; }

        // Same order as LevelData.Clues: index i is the status of clue i.
        // The UI uses it to paint each clue green (Satisfied) or red (Violated).
        public IReadOnlyList<ClueStatus> ClueStatuses { get; }

        // The rule "the victim is alone with the killer" (exactly 2 people in the victim's room).
        // It uses ClueStatus because the meaning is the same: a final answer or "not known yet".
        public ClueStatus VictimRoomStatus { get; }

        // True when every character of the level stands on the grid (nobody in the hand).
        // The UI needs it too: the "Accuse" button is active only then.
        public bool AllCharactersPlaced { get; }

        // The level is solved only when all four are true:
        // - every character is on the grid;
        // - there are no violations;
        // - the victim's rule is Satisfied;
        // - every clue is Satisfied.
        // "Not Violated" is not enough, it must be Satisfied: Unknown with everybody
        // on the grid means a bug (in a clue, or a level without a victim).
        // Then "not solved" is the safe answer: a wrong win is worse than no win.
        // A level without clues can be solved: All() on an empty list is true.
        public bool IsSolved { get; }

        public SolutionCheckResult(
            IEnumerable<SolutionViolation> violations,
            IEnumerable<ClueStatus> clueStatuses,
            ClueStatus victimRoomStatus,
            bool allCharactersPlaced)
        {
            if (violations == null)
                throw new ArgumentNullException(nameof(violations));

            if (clueStatuses == null)
                throw new ArgumentNullException(nameof(clueStatuses));

            SolutionViolation[] violationCopy = violations.ToArray();

            // A null item is a bug in SolutionChecker. Better to fail here
            // than to get a NullReferenceException later in the UI.
            if (violationCopy.Contains(null))
                throw new ArgumentException("Violations cannot contain null", nameof(violations));

            Violations = Array.AsReadOnly(violationCopy);
            ClueStatuses = Array.AsReadOnly(clueStatuses.ToArray());
            VictimRoomStatus = victimRoomStatus;
            AllCharactersPlaced = allCharactersPlaced;

            // Found once here, like LevelValidationResult.IsValid:
            // the result never changes, so there is no reason to count it again.
            IsSolved =
                AllCharactersPlaced
                && Violations.Count == 0
                && VictimRoomStatus == ClueStatus.Satisfied
                && ClueStatuses.All(status => status == ClueStatus.Satisfied);
        }
    }
}
