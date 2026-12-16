using System;
using System.Collections.Generic;
using System.Text;
using Crimedoku.Domain.Level;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// The level file can be read, but the level breaks the game rules
    /// (two victims, a false clue...), so it can not be played.
    /// If the file itself is written wrong, it is LevelFormatException.
    /// LevelFormatException stops at the first mistake. Here we have all the problems
    /// that LevelValidator found, so the author can fix them together.
    /// </summary>
    public sealed class InvalidLevelException : Exception
    {
        // For code: the codes and data of the errors. The message is only for people.
        public IReadOnlyList<LevelValidationError> Errors { get; }

        public InvalidLevelException(IReadOnlyList<LevelValidationError> errors)
            : base(CreateMessage(errors))
        {
            Errors = errors;
        }

        // The null check is here, because this method runs before the body of the constructor.
        private static string CreateMessage(IReadOnlyList<LevelValidationError> errors)
        {
            if (errors == null)
                throw new ArgumentNullException(nameof(errors));

            StringBuilder message = new StringBuilder();
            message.AppendLine("Level validation failed:");

            for (int i = 0; i < errors.Count; i++)
                message.AppendLine($"{i + 1}. {errors[i]}");

            return message.ToString();
        }
    }
}
