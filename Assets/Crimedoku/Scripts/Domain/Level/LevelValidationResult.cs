using System;
using System.Collections.Generic;
using System.Linq;

namespace Crimedoku.Domain.Level
{
    /// <summary>
    /// What LevelValidator found: the list of problems in a level.
    /// An empty list means the level is valid.
    /// </summary>
    public sealed class LevelValidationResult
    {
        public bool IsValid { get; }

        // Read-only copy: code that gets the result can not add or remove errors.
        public IReadOnlyList<LevelValidationError> Errors { get; }

        public LevelValidationResult(IEnumerable<LevelValidationError> errors)
        {
            if (errors == null)
                throw new ArgumentNullException(nameof(errors));

            Errors = Array.AsReadOnly(errors.ToArray());
            IsValid = Errors.Count == 0;
        }
    }
}
