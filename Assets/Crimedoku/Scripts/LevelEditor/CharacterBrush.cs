using System;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Puts the chosen character on its cell in the solution. During a stroke the character
    /// goes with the mouse. A click on the cell where it already stands takes it off the map.
    /// </summary>
    public sealed class CharacterBrush : IMapBrush
    {
        private readonly LevelDto _level;
        private readonly int _characterId;

        private bool _isFirstTouch = true;

        // The character was taken off the map. The mouse can still move a little
        // before the button is released, and this must not put the character back.
        private bool _isFinished;

        public CharacterBrush(LevelDto level, int characterId)
        {
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _characterId = characterId;
        }

        public bool Touch(int x, int y)
        {
            if (_isFinished)
                return false;

            bool isFirstTouch = _isFirstTouch;
            _isFirstTouch = false;

            if (LevelCells.IsAt(LevelCharacters.FindCell(_level, _characterId), x, y))
            {
                if (!isFirstTouch)
                    return false;

                LevelCharacters.RemoveCell(_level, _characterId);
                _isFinished = true;

                return true;
            }

            LevelCharacters.SetCell(_level, _characterId, x, y);

            return true;
        }
    }
}
