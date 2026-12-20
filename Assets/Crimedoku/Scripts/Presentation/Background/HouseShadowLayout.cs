using System;
using Crimedoku.Domain.Grid;
using UnityEngine;

namespace Crimedoku.Presentation.Background
{
    /// <summary>
    /// Where the soft shadow under the whole house lies on the background around the house.
    /// The house is the whole grid: a correct level has a room in every cell
    /// (LevelValidator), so the shadow is one rectangle.
    /// Like the shadow of an object, it is a little bigger than the house and moved to the right
    /// and down, because the light comes from the top-left. But it grows on all four sides:
    /// ObjectShadowLayout keeps the top of a tall object without shadow, the house is flat.
    /// It does not use Unity objects, only numbers, so we can test it without a scene.
    /// </summary>
    public static class HouseShadowLayout
    {
        // From the center of a cell to its side.
        private const float HalfCell = 0.5f;

        public static Rect Calculate(GridData grid, Vector2 offset, float spread)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            if (spread < 0f)
                throw new ArgumentOutOfRangeException(nameof(spread), "The spread can not be negative.");

            // The cell (0, 0) has its center at (0, 0), so the map starts half a cell before it.
            return Rect.MinMaxRect(
                -HalfCell - spread + offset.x,
                -HalfCell - spread + offset.y,
                grid.Width - HalfCell + spread + offset.x,
                grid.Height - HalfCell + spread + offset.y);
        }
    }
}
