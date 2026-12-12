using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character was to the [side] of another character",
    /// for example "was south of Anna" or "was east of Boris".
    /// One class with a Direction, not four classes: the rule is the same,
    /// only the axis changes (decision 2026-12-12).
    /// "South of" means any row below, not only the next one (Game Concept).
    /// The other axis does not matter: "south of" says nothing about the column.
    /// The answer depends only on the cells of these two characters.
    /// Characters placed later from the hand can not move them,
    /// so both Satisfied and Violated are final.
    /// </summary>
    public sealed class DirectionFromCharacterClue : Clue, IOtherCharacterClue
    {
        // The id of the other character, like in SameRoomAsClue.
        public int OtherCharacterId { get; }

        // Where THIS character is, compared to the other one.
        // South = this character is south of the other one (a smaller Y).
        public Direction Direction { get; }

        // A clue about the character itself can be found without the level, so it is
        // a bug in the code and throws. We do not check that the other character exists
        // or that it is not the victim: LevelValidator reports such mistakes.
        public DirectionFromCharacterClue(int characterId, string textKey, int otherCharacterId, Direction direction)
            : base(characterId, textKey)
        {
            // Ids start from 1, 0 means "no character" (see CharacterData).
            if (otherCharacterId <= 0)
                throw new ArgumentOutOfRangeException(nameof(otherCharacterId), "Other character id must be positive");

            // Not "out of range": the id itself is fine, the problem is that it is the same character.
            // ArgumentException takes the message first and the parameter name second.
            if (otherCharacterId == characterId)
                throw new ArgumentException("A clue can not be about the character and itself", nameof(otherCharacterId));

            // A cast can turn any int into a Direction, for example (Direction)99 from a broken file.
            if (!Enum.IsDefined(typeof(Direction), direction))
                throw new ArgumentOutOfRangeException(nameof(direction), "Direction is not a valid direction");

            OtherCharacterId = otherCharacterId;
            Direction = direction;
        }

        // "South of Anna" and "north of Anna" are different clues: both fields count.
        protected override bool HasSameData(Clue other)
        {
            DirectionFromCharacterClue otherClue = (DirectionFromCharacterClue)other;
            return OtherCharacterId == otherClue.OtherCharacterId
                && Direction == otherClue.Direction;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            // If either character is still in the hand, we can not say yet.
            // An unknown other id (not in the level) also gives Unknown: LevelValidator reports it.
            if (!positions.TryGetPosition(CharacterId, out GridPosition characterPosition)
                || !positions.TryGetPosition(OtherCharacterId, out GridPosition otherCharacterPosition))
                return ClueStatus.Unknown;

            // Only a broken Solution can have a cell outside the grid.
            // Broken data never makes a clue true.
            // There is no "cell has no room" check on purpose: this clue is about
            // coordinates, not rooms, so a cell without a room still has a correct X and Y.
            if (!level.Grid.IsInside(characterPosition)
                || !level.Grid.IsInside(otherCharacterPosition))
                return ClueStatus.Violated;

            // Strictly bigger or smaller: in the same row "south of" is false.
            // Y grows to the north, X grows to the east (see Direction).
            bool isOnThatSide = Direction switch
            {
                Direction.North => characterPosition.Y > otherCharacterPosition.Y,
                Direction.South => characterPosition.Y < otherCharacterPosition.Y,
                Direction.East => characterPosition.X > otherCharacterPosition.X,
                Direction.West => characterPosition.X < otherCharacterPosition.X,
                // The constructor allows only the four directions, so we never get here.
                // If somebody adds a fifth direction, this throws, so the bug is easy to see.
                _ => throw new InvalidOperationException($"Unknown direction {Direction}")
            };

            return isOnThatSide ? ClueStatus.Satisfied : ClueStatus.Violated;
        }
    }
}
