using System;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Calculates the camera so that the map takes the full width of the screen.
    /// It does not use the real Camera, only numbers, so we can test it without a scene.
    /// </summary>
    public static class GridCameraFitter
    {
        // aspect = screen width / screen height. horizontalMargin is in units, for each side.
        public static GridCameraLayout Calculate(int gridWidth, int gridHeight, float aspect, float horizontalMargin)
        {
            if (gridWidth <= 0)
                throw new ArgumentOutOfRangeException(nameof(gridWidth));

            if (gridHeight <= 0)
                throw new ArgumentOutOfRangeException(nameof(gridHeight));

            if (aspect <= 0f)
                throw new ArgumentOutOfRangeException(nameof(aspect));

            if (horizontalMargin < 0f)
                throw new ArgumentOutOfRangeException(nameof(horizontalMargin));

            // orthographicSize is half of the HEIGHT, but we fit the WIDTH.
            // width = height * aspect, so height = width / aspect.
            float halfWidth = gridWidth * 0.5f + horizontalMargin;
            float orthographicSize = halfWidth / aspect;

            // The centers of the cells go from 0 to width - 1, so the middle of the map
            // is (width - 1) / 2 and not width / 2.
            Vector2 center = new Vector2(
                (gridWidth - 1) * 0.5f,
                (gridHeight - 1) * 0.5f);

            return new GridCameraLayout(center, orthographicSize);
        }
    }
}
