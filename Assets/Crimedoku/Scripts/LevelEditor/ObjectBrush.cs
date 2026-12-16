using System;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// One stroke makes one object: a click is a chair, a stroke over two cells is a sofa.
    /// If the stroke begins on an object of the same type, that object gets longer.
    /// Cells with other objects are skipped: two objects can not be in one cell.
    /// </summary>
    public sealed class ObjectBrush : IMapBrush
    {
        private readonly LevelDto _level;
        private readonly string _type;

        // The object of this stroke. null = the stroke has not found a free cell yet.
        private ObjectDto _mapObject;

        public ObjectBrush(LevelDto level, string type)
        {
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _type = type;
        }

        public bool Touch(int x, int y)
        {
            ObjectDto objectHere = LevelObjects.FindAt(_level, x, y);

            if (objectHere != null)
            {
                if (_mapObject == null && objectHere.Type == _type)
                    _mapObject = objectHere;

                return false;
            }

            if (_mapObject == null)
                _mapObject = LevelObjects.Add(_level, _type, x, y);
            else
                LevelObjects.AddCell(_mapObject, x, y);

            return true;
        }
    }
}
