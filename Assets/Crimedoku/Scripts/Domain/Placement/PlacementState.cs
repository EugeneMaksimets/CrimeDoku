using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Placement
{
    /// <summary>
    /// Where each character is: on a cell or in the hand (not placed yet).
    /// Rule: one cell can have only one character.
    /// It does not check game rules (blocked cells, grid borders) - PlacementService does it.
    /// </summary>
    public sealed class PlacementState : ICharacterPositions
    {
        private readonly HashSet<int> _characterIds;

        private readonly Dictionary<GridPosition, int> _characterIdByPosition;
        private readonly Dictionary<int, GridPosition> _positionByCharacterId;

        public PlacementState(LevelData level)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level), "Level cannot be null");

            if (level.Characters.Count == 0)
                throw new ArgumentException("Characters cannot be empty", nameof(level));

            _characterIdByPosition = new Dictionary<GridPosition, int>();
            _positionByCharacterId = new Dictionary<int, GridPosition>();
            _characterIds = new HashSet<int>();

            foreach (CharacterData character in level.Characters)
            {
                if (!_characterIds.Add(character.Id))
                    throw new ArgumentException($"Character id {character.Id} duplicated", nameof(level));
            }
        }

        // How many characters stand on the grid now.
        public int PlacedCount => _positionByCharacterId.Count;

        public bool TryGetCharacterAt(GridPosition position, out int characterId)
        {
            return _characterIdByPosition.TryGetValue(position, out characterId);
        }

        // Part of ICharacterPositions: false means "in the hand".
        // Unlike IsInHand, it does not throw for an unknown id - it returns false,
        // like Solution does, so readers of the interface see the same behaviour.
        public bool TryGetPosition(int characterId, out GridPosition position)
        {
            return _positionByCharacterId.TryGetValue(characterId, out position);
        }

        public bool IsInHand(int characterId)
        {
            EnsureKnown(characterId);

            return !TryGetPosition(characterId, out _);
        }

        public bool HasCharacter(int characterId)
        {
            return _characterIds.Contains(characterId);
        }

        // Returns a new list each time, so changing it does not change the state.
        // The list is sorted by id, so the hand always looks the same in the UI.
        public IReadOnlyList<int> GetCharactersInHand()
        {
            List<int> ids = new List<int>();
            foreach (int id in _characterIds)
            {
                if (!_positionByCharacterId.ContainsKey(id))
                    ids.Add(id);
            }

            ids.Sort();

            return ids;
        }

        public void Place(int characterId, GridPosition position)
        {
            EnsureKnown(characterId);

            if (TryGetCharacterAt(position, out int idOnCell))
            {
                // Already on this cell: nothing to change.
                if (idOnCell == characterId)
                    return;

                // Freeing the cell is the job of PlacementService, not of this class.
                throw new InvalidOperationException($"Cell {position} is occupied by character {idOnCell}");
            }

            // If the character stands on another cell, that cell becomes free.
            // If the character is in the hand, this does nothing.
            ClearPosition(characterId);
            SetPosition(position, characterId);
        }

        public void ReturnToHand(int characterId)
        {
            EnsureKnown(characterId);

            // If the character is already in the hand, this does nothing.
            ClearPosition(characterId);
        }

        // Used by Restart and by undo (BoardSnapshot.RestoreTo).
        // Both dictionaries are cleared together, so they always agree.
        public void ReturnAllToHand()
        {
            _characterIdByPosition.Clear();
            _positionByCharacterId.Clear();
        }

        // An unknown id is a bug in the calling code, not a normal game situation,
        // so we throw instead of returning false.
        private void EnsureKnown(int characterId)
        {
            if (!_characterIds.Contains(characterId))
                throw new ArgumentException($"Character id {characterId} is not in this level", nameof(characterId));
        }

        // The two dictionaries are changed only here and in ClearPosition,
        // so they always say the same thing.
        private void SetPosition(GridPosition position, int characterId)
        {
            _characterIdByPosition.Add(position, characterId);
            _positionByCharacterId.Add(characterId, position);
        }

        private void ClearPosition(int characterId)
        {
            if (TryGetPosition(characterId, out GridPosition position))
            {
                _characterIdByPosition.Remove(position);
                _positionByCharacterId.Remove(characterId);
            }
        }
    }
}
