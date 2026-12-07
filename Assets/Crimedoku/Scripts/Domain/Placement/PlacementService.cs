using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Placement
{
    /// <summary>
    /// Game rules for moving characters. It works on top of PlacementState:
    /// the state only stores who stands where, the service decides if a move is allowed.
    /// A wrong move by the player is a normal game situation, so it returns a PlaceResult
    /// instead of throwing. Exceptions are only for bugs in the code (unknown id, null).
    /// </summary>
    public sealed class PlacementService
    {
        private readonly LevelData _levelData;
        private readonly PlacementState _state;

        // The service gets the state from outside and does not create it.
        // So tests can check the state directly, and later undo can use the same state.
        public PlacementService(LevelData levelData, PlacementState state)
        {
            if (levelData == null)
                throw new ArgumentNullException(nameof(levelData), "Level data cannot be null");

            if (state == null)
                throw new ArgumentNullException(nameof(state), "Placement state cannot be null");

            _levelData = levelData;
            _state = state;
        }

        // Puts a character on a cell. Works for a character from the hand
        // and for a character that already stands on another cell (a move).
        public PlaceResult Place(int characterId, GridPosition position)
        {
            // An unknown id is a bug. We check it first, so the bug is not hidden
            // behind a normal answer like OutsideGrid.
            if (!_state.HasCharacter(characterId))
                throw new ArgumentException($"Character id {characterId} is not in this level", nameof(characterId));

            // All checks come before any change. So a wrong move changes nothing:
            // a character that already stands on the grid stays on its old cell.
            // This check is first: outside the grid the player must get OutsideGrid.
            // IsBlocked does not check the bounds, it would just say "not blocked".
            if (!_levelData.Grid.IsInside(position))
                return PlaceResult.OutsideGrid;

            // Physical rule: nobody can stand on a table, a plant... (see MapObjectType.CanStandOn).
            if (_levelData.IsBlocked(position))
                return PlaceResult.BlockedCell;

            // Game rule: if another character stands on this cell, it goes back to the hand.
            // We call the state here, not our own ReturnToHand: this is a part of one move,
            // not a separate move of the player.
            if (_state.TryGetCharacterAt(position, out int idOnCell) && idOnCell != characterId)
                _state.ReturnToHand(idOnCell);

            _state.Place(characterId, position);

            return PlaceResult.Placed;
        }

        // The player takes a character from the grid back to the hand.
        // The UI should call the service, not the state, so all player moves go through one place.
        public void ReturnToHand(int characterId)
        {
            _state.ReturnToHand(characterId);
        }
    }
}
