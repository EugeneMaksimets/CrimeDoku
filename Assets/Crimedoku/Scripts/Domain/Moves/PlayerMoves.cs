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

        // The board before the open move group. null: no group is open.
        private BoardSnapshot _groupStart;

        // For reading only (UI, SolutionChecker). Change the board only through
        // the methods of this class: a direct change does not go into the history.
        public PlacementState Placement => _placement;
        public CellMarks Marks => _marks;
        public bool CanUndo => _history.Count > 0;
        public bool IsInMoveGroup => _groupStart != null;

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

        // One call is one move: one Undo removes all of its marks.
        // A drag of the finger calls it many times, inside a move group (see BeginMoveGroup).
        public IReadOnlyList<GridPosition> SetMarked(IEnumerable<GridPosition> positions, bool marked)
        {
            IReadOnlyList<GridPosition> result = default;
            RecordMove(() => result = _markService.SetMarked(positions, marked));
            return result;
        }

        // A move group: several moves that one Undo takes back together.
        // A drag of the finger over many cells is one action for the player, but the marks
        // must change at once under the finger (later with an animation), not only at the end.
        // So the board changes at every call, and the history gets one step at EndMoveGroup.
        // Groups do not go one inside another: there is only one finger that marks.
        public void BeginMoveGroup()
        {
            if (IsInMoveGroup)
                throw new InvalidOperationException("A move group is already open.");

            _groupStart = BoardSnapshot.Capture(_level, _placement, _marks);
        }

        // Returns true if the group changed the board and became one step of the history.
        // Like a single move, a group that changed nothing (a drag over characters only)
        // does not make an empty Undo step.
        public bool EndMoveGroup()
        {
            if (!IsInMoveGroup)
                throw new InvalidOperationException("No move group is open.");

            BoardSnapshot now = BoardSnapshot.Capture(_level, _placement, _marks);
            bool isChanged = !_groupStart.HasSameContent(now);

            if (isChanged)
                _history.Push(_groupStart);

            _groupStart = null;
            return isChanged;
        }

        // Returns false when there is nothing to undo, so the UI can just ignore it.
        // Not in an open group: the board under the finger would go back, and then
        // EndMoveGroup would put a step into the history that does not fit it.
        // The UI does not let it happen, so here it is a bug in the code.
        public bool Undo()
        {
            if (IsInMoveGroup)
                throw new InvalidOperationException("Cannot undo while a move group is open.");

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
            if (IsInMoveGroup)
                throw new InvalidOperationException("Cannot restart while a move group is open.");

            _placement.ReturnAllToHand();
            _marks.ClearAll();
            _history.Clear();
        }

        // A move goes into the history only if it changed the board.
        // So a wrong move (a blocked cell) or a move that changes nothing
        // does not make an empty Undo step.
        // If the move throws, Push is never reached and the history stays the same.
        // In an open group the move is only made: the group puts one step at its end.
        private void RecordMove(Action move)
        {
            if (IsInMoveGroup)
            {
                move();
                return;
            }

            BoardSnapshot before = BoardSnapshot.Capture(_level, _placement, _marks);
            move();
            BoardSnapshot after = BoardSnapshot.Capture(_level, _placement, _marks);

            if (!before.HasSameContent(after))
                _history.Push(before);
        }
    }
}
