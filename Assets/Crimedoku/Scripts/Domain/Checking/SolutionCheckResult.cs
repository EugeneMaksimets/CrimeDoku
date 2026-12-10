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

        public SolutionCheckResult(
            IEnumerable<SolutionViolation> violations,
            IEnumerable<ClueStatus> clueStatuses,
            ClueStatus victimRoomStatus)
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
        }
    }
}
