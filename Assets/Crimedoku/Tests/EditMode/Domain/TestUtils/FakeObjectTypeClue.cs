using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Level;

namespace Crimedoku.Tests.Domain.TestUtils
{
    /// <summary>
    /// A clue for tests that names an object type. It plays the role of a new kind of clue
    /// that LevelValidator has never seen: the rules about object types must work for it
    /// through IObjectTypeClue only.
    /// It is always Satisfied, so the rules about the solution stay quiet.
    /// </summary>
    internal sealed class FakeObjectTypeClue : Clue, IObjectTypeClue
    {
        public string ObjectTypeId { get; }

        // In real clues it is always the same for one class. Here the test chooses it.
        public bool IsAboutStandingOn { get; }

        public FakeObjectTypeClue(int characterId, string objectTypeId, bool isAboutStandingOn)
            : base(characterId)
        {
            ObjectTypeId = objectTypeId;
            IsAboutStandingOn = isAboutStandingOn;
        }

        protected override bool HasSameData(Clue other)
        {
            FakeObjectTypeClue otherClue = (FakeObjectTypeClue)other;

            return ObjectTypeId == otherClue.ObjectTypeId
                && IsAboutStandingOn == otherClue.IsAboutStandingOn;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            return ClueStatus.Satisfied;
        }
    }
}
