using System;
using UnityEngine;

namespace Crimedoku.Presentation.Input
{
    /// <summary>
    /// How big the token under the finger is. The map is drawn by the camera and the token
    /// by the Canvas, so the size of a cell goes from units to pixels and then to Canvas units.
    /// It does not use Unity objects, only numbers, so we can test it without a scene.
    /// </summary>
    public static class DragTokenLayout
    {
        // Bigger than the token on the map (0.8 of a cell): the player sees that it is lifted.
        public const float SizeInCells = 1.2f;

        // In Canvas units, about one centimeter on a phone. On a big map the cells are smaller
        // than a finger, and the finger would cover the whole portrait.
        public const float MinSize = 160f;

        // One cell is one unit, and the camera sees orthographicSize * 2 units from the bottom
        // to the top of the screen.
        public static float CalculateCellPixels(float orthographicSize, float screenHeight)
        {
            if (orthographicSize <= 0f)
                throw new ArgumentOutOfRangeException(nameof(orthographicSize));

            if (screenHeight <= 0f)
                throw new ArgumentOutOfRangeException(nameof(screenHeight));

            return screenHeight / (orthographicSize * 2f);
        }

        // canvasScale: how many pixels are in one unit of the Canvas (Canvas.scaleFactor).
        public static float CalculateSize(float cellPixels, float canvasScale)
        {
            if (cellPixels <= 0f)
                throw new ArgumentOutOfRangeException(nameof(cellPixels));

            if (canvasScale <= 0f)
                throw new ArgumentOutOfRangeException(nameof(canvasScale));

            return Mathf.Max(MinSize, cellPixels * SizeInCells / canvasScale);
        }
    }
}
