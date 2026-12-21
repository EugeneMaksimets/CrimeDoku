using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Moves;

namespace Crimedoku.Presentation.Placement
{
    /// <summary>
    /// Remembers which character the player drags, from the start of a drag to its end.
    /// The move itself is made by PlacementController, so a drag and a tap follow the same rules.
    /// It knows nothing about the finger and the portrait under it, so we can test it without them.
    /// </summary>
    public sealed class DragController
    {
        private readonly PlayerMoves _playerMoves;
        private readonly PlacementController _placementController;

        // null: the drag started from a cell without a character, or there is no drag now.
        private int? _draggedId;

        public DragController(PlayerMoves playerMoves, PlacementController placementController)
        {
            if (playerMoves == null)
                throw new ArgumentNullException(nameof(playerMoves));

            if (placementController == null)
                throw new ArgumentNullException(nameof(placementController));

            _playerMoves = playerMoves;
            _placementController = placementController;
        }

        // Returns false when nobody stands on the cell: then there is nothing to drag.
        public bool TryStartFromCell(GridPosition position, out int characterId)
        {
            bool isFound = _playerMoves.Placement.TryGetCharacterAt(position, out characterId);

            // null also when nobody is found: a character of an old drag must not be dropped.
            _draggedId = isFound ? characterId : (int?)null;

            return isFound;
        }

        // A wrong cell changes nothing: the character stays where it was before the drag.
        public void DropOnCell(GridPosition position)
        {
            if (TryFinish(out int characterId))
                _placementController.DropOnCell(characterId, position);
        }

        public void DropOnHand()
        {
            if (TryFinish(out int characterId))
                _placementController.DropOnHand(characterId);
        }

        // The drag ends before the move: whoever listens to the move sees that nobody is dragged.
        private bool TryFinish(out int characterId)
        {
            characterId = _draggedId.GetValueOrDefault();
            bool isDragging = _draggedId.HasValue;
            _draggedId = null;

            return isDragging;
        }
    }
}
