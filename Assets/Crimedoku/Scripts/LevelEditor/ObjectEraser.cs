using System;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Removes the whole object, not only the touched cell: a sofa without its middle
    /// would be a mistake (an object must be one connected piece).
    /// </summary>
    public sealed class ObjectEraser : IMapBrush
    {
        private readonly LevelDto _level;

        public ObjectEraser(LevelDto level)
        {
            _level = level ?? throw new ArgumentNullException(nameof(level));
        }

        public bool Touch(int x, int y)
        {
            ObjectDto mapObject = LevelObjects.FindAt(_level, x, y);

            return mapObject != null && _level.Objects.Remove(mapObject);
        }
    }
}
