using System;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// The level file is written wrong, so a LevelData can not be made from it:
    /// an unknown object type, a cell without two numbers, an unsupported version...
    /// The message is for the author of the level: it says what to fix and where.
    /// It is not about game rules. A level that can be read but breaks the rules
    /// (two victims, a false clue...) is reported by LevelValidator.
    /// </summary>
    public sealed class LevelFormatException : Exception
    {
        public LevelFormatException(string message)
            : base(message)
        {
        }

        // innerException keeps the first error, so a programmer can see where it came from.
        public LevelFormatException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
