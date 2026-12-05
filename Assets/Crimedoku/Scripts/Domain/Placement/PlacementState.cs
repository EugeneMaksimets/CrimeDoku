using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Placement
{
    /// <summary>
    /// Where each character is: on a cell or in the hand (not placed yet).
    /// Rule: one cell can have only one character.
    /// It does not check game rules (blocked cells, grid borders) - PlacementService does it.
    /// </summary>
    public sealed class PlacementState
    {
        private readonly HashSet<int> _characterIds;

        private readonly Dictionary<GridPosition, int> _characterIdByPosition;
        private readonly Dictionary<int, GridPosition> _positionByCharacterId;

        public PlacementState(IReadOnlyCollection<CharacterData> characters)
        {
            if (characters == null)
                throw new ArgumentNullException(nameof(characters), "Characters cannot be null");

            if (characters.Count == 0)
                throw new ArgumentException("Characters cannot be empty", nameof(characters));

            _characterIdByPosition = new Dictionary<GridPosition, int>();
            _positionByCharacterId = new Dictionary<int, GridPosition>();
            _characterIds = new HashSet<int>();

            foreach (CharacterData character in characters)
            {
                if (character == null)
                    throw new ArgumentException("Characters collection cannot contain null elements.", nameof(characters));

                if (!_characterIds.Add(character.Id))
                    throw new ArgumentException($"Character id {character.Id} duplicated", nameof(characters));
            }

        }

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

        public bool TryGetCharacterAt(GridPosition position, out int characterId)
        {
            return _characterIdByPosition.TryGetValue(position, out characterId);
        }

        public bool TryGetPosition(int characterId, out GridPosition position)
        {
            return _positionByCharacterId.TryGetValue(characterId, out position);
        }

        // An unknown id is a bug in the calling code, not a normal game situation,
        // so we throw instead of returning false.
        private void EnsureKnown(int characterId)
        {
            if (!_characterIds.Contains(characterId))
                throw new ArgumentException($"Character id {characterId} is not in this level", nameof(characterId));
        }

        public bool IsInHand(int characterId)
        {
            EnsureKnown(characterId);

            return !TryGetPosition(characterId, out _);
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
    }
}