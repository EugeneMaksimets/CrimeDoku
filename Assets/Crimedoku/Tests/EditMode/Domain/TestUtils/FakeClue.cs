using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Level;

namespace Crimedoku.Tests.Domain.TestUtils
{
    /// <summary>
    /// A clue for tests. Clue is abstract, so tests need a child class to create one.
    /// It does not check anything: it returns the status it got in the constructor
    /// and remembers if EvaluateCore was called. So tests can check the base class
    /// (Clue) alone, without the rules of a real clue.
    /// </summary>
    internal sealed class FakeClue : Clue
    {
        private readonly ClueStatus _status;

        public bool WasEvaluated { get; private set; }

        public FakeClue(int characterId, string textKey, ClueStatus status = ClueStatus.Satisfied)
            : base(characterId, textKey)
        {
            _status = status;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            WasEvaluated = true;
            return _status;
        }
    }
}
