using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// A clue about one character, for example "was in the kitchen".
    /// A clue is only data (which character, which room...), it has no text.
    /// The UI builds the text of the card from this data, with a template for each
    /// kind of clue. So the text can never say something different from the rule.
    /// Each kind of clue is a child class (InRoomClue, OnObjectClue...): it keeps
    /// only its own data and knows how to check itself.
    /// </summary>
    public abstract class Clue
    {
        // The character this clue is about. The clue is shown on this character's card.
        public int CharacterId { get; }

        // Protected: nobody can create a plain Clue, only a child class can call this.
        // We do not check if the character exists in the level or if it is the victim:
        // a clue does not know the level. Such mistakes of the level designer
        // are found by LevelValidator, like for Solution.
        protected Clue(int characterId)
        {
            // Ids start from 1, 0 means "no character" (see CharacterData).
            if (characterId <= 0)
                throw new ArgumentOutOfRangeException(nameof(characterId), "Character id must be positive");

            CharacterId = characterId;
        }

        // The one method that everyone calls: LevelValidator (with the Solution),
        // the game (with PlacementState) and later the solver.
        // It is not virtual on purpose ("template method" pattern): the null checks
        // live here once, and child classes can not skip them.
        // A child class writes only its own rule in EvaluateCore.
        public ClueStatus Evaluate(LevelData level, ICharacterPositions positions)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (positions == null)
                throw new ArgumentNullException(nameof(positions));

            return EvaluateCore(level, positions);
        }

        // True if the other clue says the same thing about the same character:
        // the same kind of clue (class), the same owner and the same data.
        // LevelValidator uses it for rule 31 (no repeated clues on one card).
        // Not Equals on purpose: Equals would also change how lists and dictionaries
        // compare clues, and that would surprise a reader.
        public bool IsSameAs(Clue other)
        {
            if (other == null)
                throw new ArgumentNullException(nameof(other));

            // GetType, not "is": a NotInRoomClue must never be the same as an InRoomClue.
            return other.GetType() == GetType()
                && other.CharacterId == CharacterId
                && HasSameData(other);
        }

        // Compares only the own data of a child class (room, object type...).
        // "other" is always an object of the same class, so a child can cast it
        // without a check. Abstract on purpose: a new kind of clue can not forget
        // to compare its data. A clue without own data returns true.
        protected abstract bool HasSameData(Clue other);

        // The rule of one kind of clue. Both arguments are never null here.
        // Return Violated only when characters placed later can not fix it
        // (see ClueStatus).
        protected abstract ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions);
    }
}
