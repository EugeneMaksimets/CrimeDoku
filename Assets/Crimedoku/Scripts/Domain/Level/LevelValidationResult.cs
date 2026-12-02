using System;
using System.Collections.Generic;
using System.Linq;

namespace Crimedoku.Domain.Level
{
    public sealed class LevelValidationResult
    {
        public bool IsValid { get; }
        public IReadOnlyList<string> Errors { get; }

        public LevelValidationResult(IEnumerable<string> errors)
        {
            if (errors == null)
                throw new ArgumentNullException(nameof(errors));

            Errors = Array.AsReadOnly(errors.ToArray());
            IsValid = Errors.Count == 0;
        }
    }
}
