using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Level;

namespace Crimedoku.Tests.Domain.TestUtils
{
    /// <summary>
    /// A clue for tests that wraps a real clue and counts how many times it was evaluated.
    /// It answers exactly like the inner clue, so the level stays the same.
    /// Tests use the count to see how much work the solver did: the pruning does not
    /// change the answer, only the number of tries, so only a count can catch it.
    /// </summary>
    internal sealed class CountingClue : Clue
    {
        private readonly Clue _inner;

        public int EvaluateCount { get; private set; }

        // The same owner and text key as the inner clue.
        public CountingClue(Clue inner)
            : base(inner.CharacterId, inner.TextKey)
        {
            _inner = inner;
        }

        // Two counting clues are the same if their inner clues are the same (rule 31).
        protected override bool HasSameData(Clue other)
        {
            return _inner.IsSameAs(((CountingClue)other)._inner);
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            EvaluateCount++;
            return _inner.Evaluate(level, positions);
        }
    }
}
