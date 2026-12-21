using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Moves;
using Crimedoku.Domain.Placement;

namespace Crimedoku.Presentation.Placement
{
    /// <summary>
    /// Remembers which character the player drags and where it was taken, from the start
    /// of a drag to its end. Only one character can be dragged: while it is in the finger,
    /// a second finger cannot take another one.
    /// The move itself is made by PlacementController, so a drag and a tap follow the same rules.
    /// It knows nothing about the finger and the portrait under it, so we can test it without them.
    /// </summary>
    public sealed class DragController
    {
        private readonly PlayerMoves _playerMoves;
        private readonly PlacementController _placementController;

        // null: there is no drag now.
        private int? _draggedId;
        private DragSource _source;

        public DragController(PlayerMoves playerMoves, PlacementController placementController)
        {
            if (playerMoves == null)
                throw new ArgumentNullException(nameof(playerMoves));

            if (placementController == null)
                throw new ArgumentNullException(nameof(placementController));

            _playerMoves = playerMoves;
            _placementController = placementController;
        }

        public bool IsDragging => _draggedId.HasValue;

        // The map and the hand send their own ends of drags. The end must come from the same place
        // as the start: a finger on the hand must not drop the token of a finger on the map.
        public bool IsDraggingFrom(DragSource source)
        {
            return IsDragging && _source == source;
        }

        // Returns false when nobody stands on the cell or another character is already dragged.
        public bool TryStartFromCell(GridPosition position, out int characterId)
        {
            if (IsDragging || !_playerMoves.Placement.TryGetCharacterAt(position, out characterId))
            {
                characterId = default;
                return false;
            }

            Start(characterId, DragSource.Map);
            return true;
        }

        // The character can also stand on the map already: its card stays in the hand, only darker.
        // Returns false when another character is already dragged.
        public bool TryStartFromHand(int characterId)
        {
            if (IsDragging)
                return false;

            Start(characterId, DragSource.Hand);
            return true;
        }

        // Furniture changes nothing: the character stays where it was before the drag.
        // A token dropped outside the house goes back to the hand: the player has thrown it away.
        // A card dropped outside the house changes nothing: it has not got to the house yet.
        public void DropOnCell(GridPosition position)
        {
            if (!TryFinish(out int characterId, out DragSource source))
                return;

            PlaceResult result = _placementController.DropOnCell(characterId, position);

            if (result == PlaceResult.OutsideGrid && source == DragSource.Map)
                _placementController.DropOnHand(characterId);
        }

        // A token goes back to the hand. A card came from the hand, so here the player only gave up
        // the move: nothing changes, also when the character of this card stands on the map.
        public void DropOnHand()
        {
            if (TryFinish(out int characterId, out DragSource source) && source == DragSource.Map)
                _placementController.DropOnHand(characterId);
        }

        private void Start(int characterId, DragSource source)
        {
            _draggedId = characterId;
            _source = source;

            // The card of the character in the finger glows, like after a tap on it.
            _placementController.SelectDragged(characterId);
        }

        // The drag ends before the move: whoever listens to the move sees that nobody is dragged.
        private bool TryFinish(out int characterId, out DragSource source)
        {
            characterId = _draggedId.GetValueOrDefault();
            source = _source;
            bool isDragging = _draggedId.HasValue;
            _draggedId = null;

            return isDragging;
        }
    }
}
