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

        // Only for tests: it tells two FakeClues of one character apart (see HasSameData).
        private readonly string _name;

        public bool WasEvaluated { get; private set; }

        public FakeClue(int characterId, string name, ClueStatus status = ClueStatus.Satisfied)
            : base(characterId)
        {
            _name = name;
            _status = status;
        }

        // A fake clue has no real data, so its name plays the role of the data:
        // two FakeClues of one character are the same only with the same name.
        // So tests can give one character several FakeClues ("clue.1", "clue.2"...).
        protected override bool HasSameData(Clue other)
        {
            return _name == ((FakeClue)other)._name;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            WasEvaluated = true;
            return _status;
        }
    }
}
