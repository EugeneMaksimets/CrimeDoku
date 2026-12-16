using System;
using System.Linq;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Finds, adds and removes objects of a level (sofa, table...).
    /// ObjectBrush and ObjectEraser use it.
    /// </summary>
    public static class LevelObjects
    {
        // null = no object in this cell.
        public static ObjectDto FindAt(LevelDto level, int x, int y)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            return level.Objects.FirstOrDefault(
                item => item?.Cells != null && item.Cells.Any(cell => LevelCells.IsAt(cell, x, y)));
        }

        public static ObjectDto Add(LevelDto level, string type, int x, int y)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (string.IsNullOrWhiteSpace(type))
                throw new ArgumentException("Object type cannot be empty.", nameof(type));

            ObjectDto mapObject = new ObjectDto
            {
                Id = level.Objects.Where(item => item != null).Select(item => item.Id).Append(0).Max() + 1,
                Type = type,
                Cells = new[] { new[] { x, y } }
            };

            level.Objects.Add(mapObject);

            return mapObject;
        }

        public static void AddCell(ObjectDto mapObject, int x, int y)
        {
            if (mapObject == null)
                throw new ArgumentNullException(nameof(mapObject));

            mapObject.Cells = mapObject.Cells.Append(new[] { x, y }).ToArray();
        }
    }
}
