using System;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Calculates the camera so that the map takes the full width of the screen.
    /// The bottom part of the screen can be kept for the UI (the hand): then the map is
    /// placed in the middle of the free part above it, and if the map is too high for
    /// that part, the camera sees more, so nothing of the map is under the UI.
    /// It does not use the real Camera, only numbers, so we can test it without a scene.
    /// </summary>
    public static class GridCameraFitter
    {
        // aspect = screen width / screen height. horizontalMargin is in units, for each side;
        // the same margin is kept above and under the map.
        // bottomReserved: the part of the screen height under the UI, from 0 (no UI) to less than 1.
        public static GridCameraLayout Calculate(
            int gridWidth,
            int gridHeight,
            float aspect,
            float horizontalMargin,
            float bottomReserved = 0f)
        {
            if (gridWidth <= 0)
                throw new ArgumentOutOfRangeException(nameof(gridWidth));

            if (gridHeight <= 0)
                throw new ArgumentOutOfRangeException(nameof(gridHeight));

            if (aspect <= 0f)
                throw new ArgumentOutOfRangeException(nameof(aspect));

            if (horizontalMargin < 0f)
                throw new ArgumentOutOfRangeException(nameof(horizontalMargin));

            if (bottomReserved < 0f || bottomReserved >= 1f)
                throw new ArgumentOutOfRangeException(nameof(bottomReserved));

            // orthographicSize is half of the HEIGHT, but we fit the WIDTH.
            // width = height * aspect, so height = width / aspect.
            float halfWidth = gridWidth * 0.5f + horizontalMargin;
            float orthographicSize = halfWidth / aspect;

            // The free part of the screen is (1 - bottomReserved) of its height.
            // A tall map on a wide screen does not fit in it: then we fit the height.
            float halfHeight = gridHeight * 0.5f + horizontalMargin;
            orthographicSize = Mathf.Max(orthographicSize, halfHeight / (1f - bottomReserved));

            // The centers of the cells go from 0 to width - 1, so the middle of the map
            // is (width - 1) / 2 and not width / 2.
            Vector2 mapCenter = new Vector2(
                (gridWidth - 1) * 0.5f,
                (gridHeight - 1) * 0.5f);

            // The free part goes from (bottom of the screen + reserved part) to the top.
            // Its middle is orthographicSize * bottomReserved above the camera center,
            // so the camera goes down by that much to put the map in that middle.
            Vector2 center = new Vector2(mapCenter.x, mapCenter.y - orthographicSize * bottomReserved);

            return new GridCameraLayout(center, orthographicSize);
        }
    }
}
