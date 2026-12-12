using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// A clue about one character, for example "was in the kitchen".
    /// A clue is data (which character, which room...) plus a key of the story text
    /// that the player reads. The solver and the generator read the data, the player
    /// reads the story.
    /// Each kind of clue is a child class (InRoomClue, OnObjectClue...): it keeps
    /// only its own data and knows how to check itself.
    /// </summary>
    public abstract class Clue
    {
        // The character this clue is about. The clue is shown on this character's card.
        public int CharacterId { get; }

        // A key, not the text itself, like CharacterData.BiographyKey.
        public string TextKey { get; }

        // Protected: nobody can create a plain Clue, only a child class can call this.
        // We do not check if the character exists in the level or if it is the victim:
        // a clue does not know the level. Such mistakes of the level designer
        // are found by LevelValidator, like for Solution.
        protected Clue(int characterId, string textKey)
        {
            // Ids start from 1, 0 means "no character" (see CharacterData).
            if (characterId <= 0)
                throw new ArgumentOutOfRangeException(nameof(characterId), "Character id must be positive");

            if (string.IsNullOrWhiteSpace(textKey))
                throw new ArgumentException("Text key cannot be empty", nameof(textKey));

            CharacterId = characterId;
            TextKey = textKey;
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
        // TextKey is not compared: it is only the story text, two keys can tell
        // the same fact in different words. LevelValidator uses it for rule 31.
        // Not Equals on purpose: Equals would make two clues with different texts
        // "equal" inside lists and dictionaries, and that would surprise a reader.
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
