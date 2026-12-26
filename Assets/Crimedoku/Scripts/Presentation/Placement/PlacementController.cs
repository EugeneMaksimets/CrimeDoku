using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Marks;
using Crimedoku.Domain.Moves;
using Crimedoku.Domain.Placement;
using Crimedoku.Presentation.Hand;

namespace Crimedoku.Presentation.Placement
{
    /// <summary>
    /// Decides what a tap on a cell of the map does, and makes the move at the end of a drag.
    /// Somebody is selected in the hand: the tap puts this character on the cell.
    /// Nobody is selected: the tap on a character selects it, the tap on an empty cell
    /// puts a mark (a cross) there or takes it away.
    /// A drag over the cells puts or removes many marks, and one Undo takes them all back.
    /// A drag does not look at the selection: the player already holds the character.
    /// The rules of a move (furniture, borders, an occupied cell) are in PlayerMoves.
    /// Undo takes back the last move, whether it was made by a tap or by a drag.
    /// It does not draw the map, it only says that the board has changed.
    /// </summary>
    public sealed class PlacementController
    {
        private readonly PlayerMoves _playerMoves;
        private readonly HandView _handView;

        // The board has changed: whoever draws it must draw it again.
        public event Action BoardChanged;

        public PlacementController(PlayerMoves playerMoves, HandView handView)
        {
            if (playerMoves == null)
                throw new ArgumentNullException(nameof(playerMoves));

            if (handView == null)
                throw new ArgumentNullException(nameof(handView));

            _playerMoves = playerMoves;
            _handView = handView;
        }

        // A drag of the finger that puts or removes marks: one move for Undo.
        // MarkDrag calls these three, it decides the mode and the cells.
        public void BeginMarkDrag()
        {
            _playerMoves.BeginMoveGroup();
        }

        // The marks change at once, but there is no BoardChanged here: the finger moves
        // every frame, and the tokens, the hand and the buttons do not need to be drawn again.
        // Returns the cells that really changed, in the order of the finger: who draws the marks
        // uses them (later for an animation).
        public IReadOnlyList<GridPosition> MarkAlongDrag(IEnumerable<GridPosition> cells, bool marked)
        {
            return _playerMoves.SetMarked(cells, marked);
        }

        // One BoardChanged for the whole drag, like after one move.
        // A drag that changed nothing (only over characters or outside the house) is not a move: no event.
        public void EndMarkDrag()
        {
            if (_playerMoves.EndMoveGroup())
                RefreshViews();
        }

        public void OnCellTapped(GridPosition position)
        {
            int? selectedCharacterId = _handView.SelectedCharacterId;

            if (selectedCharacterId.HasValue)
            {
                TryPlaceCharacter(selectedCharacterId.Value, position);
                return;
            }

            if (TrySelectCharacterAt(position))
                return;

            TryToggleMark(position);
        }

        // A drag has started: the card of this character glows, like after a tap on it.
        // If the drop is wrong, the character stays selected, like after a wrong tap.
        public void SelectDragged(int characterId)
        {
            _handView.Select(characterId);
        }

        // The end of a drag over the map. The same move as a tap with a selected character.
        // The result tells DragController what to do when the cell is outside the house.
        public PlaceResult DropOnCell(int characterId, GridPosition position)
        {
            return TryPlaceCharacter(characterId, position);
        }

        // The end of a drag over the hand: the character leaves the map.
        public void DropOnHand(int characterId)
        {
            _playerMoves.ReturnToHand(characterId);
            RefreshViews();
        }

        // False when there is nothing to undo: then the board and the selection stay as they are.
        // After an undo nobody is selected, like after any other move.
        public bool Undo()
        {
            if (!_playerMoves.Undo())
                return false;

            RefreshViews();
            return true;
        }

        private PlaceResult TryPlaceCharacter(int characterId, GridPosition position)
        {
            PlaceResult result = _playerMoves.Place(characterId, position);

            // A wrong cell: nothing has changed. The selection stays, so the player can just tap another cell.
            if (result == PlaceResult.Placed)
                RefreshViews();

            return result;
        }

        // A mark is a move like the others: Undo takes it back, and the views are drawn again.
        // A cell outside the house changes nothing, so there is no event,
        // like after a wrong move of a character.
        private void TryToggleMark(GridPosition position)
        {
            MarkResult result = _playerMoves.ToggleMark(position);

            switch (result)
            {
                case MarkResult.Marked:
                case MarkResult.Unmarked:
                    RefreshViews();
                    break;

                // OccupiedCell does not come here: a tap on a character selects it.
                // It is in the list anyway, so every known result is handled.
                case MarkResult.OutsideGrid:
                case MarkResult.OccupiedCell:
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(result), result, "Unknown mark result.");
            }
        }

        // False if nobody stands on the cell: then the tap is for a mark.
        private bool TrySelectCharacterAt(GridPosition position)
        {
            if (!_playerMoves.Placement.TryGetCharacterAt(position, out int characterId))
                return false;

            _handView.Select(characterId);
            return true;
        }

        private void RefreshViews()
        {
            _handView.Refresh(_playerMoves.Placement);

            // The move is done. If the character stayed selected, the next tap would move it again.
            _handView.Select(null);

            // The last step: the listeners must see the board after the move.
            BoardChanged?.Invoke();
        }
    }
}
