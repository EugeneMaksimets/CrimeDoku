using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Moves;
using Crimedoku.Domain.Placement;
using Crimedoku.Presentation.Characters;
using Crimedoku.Presentation.Hand;

namespace Crimedoku.Presentation.Placement
{
    public sealed class PlacementController
    {
        private readonly LevelData _level;
        private readonly PlayerMoves _playerMoves;
        private readonly HandView _handView;
        private readonly CharacterTokensView _tokensView;
        private readonly PortraitCatalog _portraitCatalog;

        public PlacementController(LevelData level, PlayerMoves playerMoves, HandView handView, CharacterTokensView tokensView, PortraitCatalog portraitCatalog)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (playerMoves == null)
                throw new ArgumentNullException(nameof(playerMoves));

            if (handView == null)
                throw new ArgumentNullException(nameof(handView));

            if (tokensView == null)
                throw new ArgumentNullException(nameof(tokensView));

            if (portraitCatalog == null)
                throw new ArgumentNullException(nameof(portraitCatalog));

            _level = level;
            _playerMoves = playerMoves;
            _handView = handView;
            _tokensView = tokensView;
            _portraitCatalog = portraitCatalog;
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

            if (result != PlaceResult.Placed)
                return;

            RefreshViews();
        }

        private void TrySelectCharacterAt(GridPosition position)
        {
            if(_playerMoves.Placement.TryGetCharacterAt(position, out int characterId))
                _handView.Select(characterId);
        }

        private void RefreshViews()
        {
            _tokensView.Show(_level, _playerMoves.Placement, _portraitCatalog);

            _handView.Refresh(_playerMoves.Placement);
            _handView.Select(null);
        }
    }
}
