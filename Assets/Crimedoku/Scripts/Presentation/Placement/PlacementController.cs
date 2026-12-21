using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Moves;
using Crimedoku.Domain.Placement;
using Crimedoku.Presentation.Hand;

namespace Crimedoku.Presentation.Placement
{
    /// <summary>
    /// Decides what a tap on a cell of the map does.
    /// Somebody is selected in the hand: the tap puts this character on the cell.
    /// Nobody is selected: the tap on a character selects it.
    /// The rules of a move (furniture, borders, an occupied cell) are in PlayerMoves.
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

        public void OnCellTapped(GridPosition position)
        {
            int? selectedCharacterId = _handView.SelectedCharacterId;

            if (selectedCharacterId.HasValue)
            {
                TryPlaceCharacter(selectedCharacterId.Value, position);
                return;
            }

            TrySelectCharacterAt(position);
        }

        private void TryPlaceCharacter(int characterId, GridPosition position)
        {
            PlaceResult result = _playerMoves.Place(characterId, position);

            // A wrong cell: the selection stays, so the player can just tap another cell.
            if (result != PlaceResult.Placed)
                return;

            RefreshViews();
        }

        private void TrySelectCharacterAt(GridPosition position)
        {
            if (_playerMoves.Placement.TryGetCharacterAt(position, out int characterId))
                _handView.Select(characterId);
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
