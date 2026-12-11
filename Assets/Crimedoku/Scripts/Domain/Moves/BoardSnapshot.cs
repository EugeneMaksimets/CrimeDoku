using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Marks;
using Crimedoku.Domain.Placement;

namespace Crimedoku.Domain.Moves
{
    /// <summary>
    /// A copy of the board at one moment: where the characters stand and which cells have marks.
    /// Undo saves a snapshot before each move and later puts the board back from it.
    /// The snapshot never changes after Capture, so an old snapshot is always safe to restore.
    /// </summary>
    public sealed class BoardSnapshot
    {
        // Only characters on the grid. A character that is not here was in the hand.
        private readonly Dictionary<int, GridPosition> _placedCharacters;
        private readonly HashSet<GridPosition> _cellMarkPositions;

        private BoardSnapshot(Dictionary<int, GridPosition> placedCharacters, HashSet<GridPosition> cellMarkPositions)
        {
            _placedCharacters = placedCharacters;
            _cellMarkPositions = cellMarkPositions;
        }

        // We copy the data into new collections, so later moves on the board
        // do not change this snapshot.
        public static BoardSnapshot Capture(LevelData level, PlacementState placement, CellMarks marks)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (placement == null)
                throw new ArgumentNullException(nameof(placement));

            if (marks == null)
                throw new ArgumentNullException(nameof(marks));

            Dictionary<int, GridPosition> placedCharacters = new Dictionary<int, GridPosition>();
            HashSet<GridPosition> cellMarkPositions = new HashSet<GridPosition>(marks.GetMarkedPositions());

            // PlacementState does not give a list of placed characters,
            // so we ask about every character of the level.
            foreach (CharacterData character in level.Characters)
            {
                if (placement.TryGetPosition(character.Id, out GridPosition position))
                    placedCharacters.Add(character.Id, position);
            }

            return new BoardSnapshot(placedCharacters, cellMarkPositions);
        }

        // We change the state directly and do not use PlacementService or MarkService:
        // the snapshot was a correct board, so there are no rules to check again.
        // A service could also refuse a move (for example, a mark under a character)
        // and the board would come back only half restored.
        public void RestoreTo(PlacementState placement, CellMarks marks)
        {
            if (placement == null)
                throw new ArgumentNullException(nameof(placement));

            if (marks == null)
                throw new ArgumentNullException(nameof(marks));

            // Clear first, then place: so a character placed after the snapshot
            // goes back to the hand, and Place never finds an occupied cell.
            placement.ReturnAllToHand();
            foreach ((int characterId, GridPosition position) in _placedCharacters)
            {
                placement.Place(characterId, position);
            }

            marks.ClearAll();
            foreach (GridPosition markPosition in _cellMarkPositions)
            {
                marks.Mark(markPosition);
            }
        }

        // Undo uses it to skip moves that changed nothing.
        // We do not override Equals: two snapshots are different objects,
        // we only want to know if the boards on them look the same.
        public bool HasSameContent(BoardSnapshot other)
        {
            if (other == null)
                throw new ArgumentNullException(nameof(other));

            // The loop below checks only our characters. If other has one more
            // character, only this Count check can see it.
            if (_placedCharacters.Count != other._placedCharacters.Count)
                return false;

            foreach ((int characterId, GridPosition position) in _placedCharacters)
            {
                if (!other._placedCharacters.TryGetValue(characterId, out GridPosition otherPosition))
                    return false;

                if (position != otherPosition)
                    return false;
            }

            // SetEquals compares the content. Equals would compare the objects
            // and always return false for two different sets.
            return _cellMarkPositions.SetEquals(other._cellMarkPositions);
        }
    }
}
