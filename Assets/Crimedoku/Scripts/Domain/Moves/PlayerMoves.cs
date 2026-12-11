using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Marks;
using Crimedoku.Domain.Placement;

namespace Crimedoku.Domain.Moves
{
    /// <summary>
    /// The one entry point for all player moves on the board.
    /// Every move goes through RecordMove, so undo works the same way for all of them.
    /// It creates its own state and services, so nobody outside can change
    /// the board without going into the history.
    /// </summary>
    public sealed class PlayerMoves
    {
        private readonly LevelData _level;
        private readonly PlacementState _placement;
        private readonly CellMarks _marks;
        private readonly PlacementService _placementService;
        private readonly MarkService _markService;
        // A stack: undo always takes back the last move first.
        // Each snapshot is the board BEFORE one move.
        private readonly Stack<BoardSnapshot> _history = new Stack<BoardSnapshot>();

        // For reading only (UI, SolutionChecker). Change the board only through
        // the methods of this class: a direct change does not go into the history.
        public PlacementState Placement => _placement;
        public CellMarks Marks => _marks;
        public bool CanUndo => _history.Count > 0;

        public PlayerMoves(LevelData level)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            _level = level;
            _placement = new PlacementState(_level);
            _marks = new CellMarks();
            _placementService = new PlacementService(_level, _placement);
            _markService = new MarkService(_level, _placement, _marks);
        }

        // A move to an occupied cell sends the other character to the hand.
        // It is still one move, so one Undo brings both characters back.
        public PlaceResult Place(int characterId, GridPosition position)
        {
            // The lambda writes the result into this local variable (a closure),
            // because RecordMove takes an Action, which returns nothing.
            PlaceResult result = default;
            RecordMove(() => result = _placementService.Place(characterId, position));
            return result;
        }

        public void ReturnToHand(int characterId)
        {
            RecordMove(() => _placementService.ReturnToHand(characterId));
        }

        public MarkResult ToggleMark(GridPosition position)
        {
            MarkResult result = default;
            RecordMove(() => result = _markService.Toggle(position));
            return result;
        }

        // A drag over many cells is one move: one Undo removes all of its marks.
        public IReadOnlyList<GridPosition> SetMarked(IEnumerable<GridPosition> positions, bool marked)
        {
            IReadOnlyList<GridPosition> result = default;
            RecordMove(() => result = _markService.SetMarked(positions, marked));
            return result;
        }

        // Returns false when there is nothing to undo, so the UI can just ignore it.
        public bool Undo()
        {
            if (!CanUndo)
                return false;

            BoardSnapshot snapshot = _history.Pop();
            snapshot.RestoreTo(_placement, _marks);
            return true;
        }

        // "Start again": the board becomes empty and the history is cleared.
        // Restart cannot be undone: if we kept the history, Undo would bring
        // the old board back. The UI asks the player to confirm it first.
        public void Restart()
        {
            _placement.ReturnAllToHand();
            _marks.ClearAll();
            _history.Clear();
        }

        // A move goes into the history only if it changed the board.
        // So a wrong move (a blocked cell) or a move that changes nothing
        // does not make an empty Undo step.
        // If the move throws, Push is never reached and the history stays the same.
        private void RecordMove(Action move)
        {
            BoardSnapshot before = BoardSnapshot.Capture(_level, _placement, _marks);
            move();
            BoardSnapshot after = BoardSnapshot.Capture(_level, _placement, _marks);

            if (!before.HasSameContent(after))
                _history.Push(before);
        }
    }
}
