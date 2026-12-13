using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Solving
{
    /// <summary>
    /// What UniquenessSolver found: 0, 1 or 2 solutions.
    /// 0 - the clues contradict each other; 1 - the level is good;
    /// 2 - "two or more": the solver stops at the second one.
    /// Two solutions are kept, not just a count: the level editor can show
    /// how they differ, so the designer knows which clue to add.
    /// </summary>
    public sealed class UniquenessResult
    {
        public IReadOnlyList<Solution> Solutions { get; }

        public bool IsUnique => Solutions.Count == 1;

        // A null list or more than 2 solutions is a bug in the solver, so we throw.
        public UniquenessResult(IEnumerable<Solution> solutions)
        {
            if (solutions == null)
                throw new ArgumentNullException(nameof(solutions));

            // We copy the list, like LevelData copies its lists: if the caller
            // changes their list later, our result must not change.
            Solution[] copy = solutions.ToArray();

            if (copy.Length > 2)
                throw new ArgumentException(
                    "UniquenessResult cannot contain more than two solutions.",
                    nameof(solutions));

            // AsReadOnly, not the array itself: nobody can cast it back
            // to an array and change it.
            Solutions = Array.AsReadOnly(copy);
        }
    }
}
