using System;
using UnityEngine;

namespace Crimedoku.Presentation
{
    /// <summary>
    /// Where a UI element is on the screen, in pixels from the bottom of the screen.
    /// The camera uses it to keep the map above the UI at the bottom (the card, the hand, the buttons).
    /// Works for a Screen Space - Overlay canvas, where the world corners of a UI element
    /// are its screen points.
    /// </summary>
    public static class ScreenRects
    {
        public static float GetTop(RectTransform rectTransform)
        {
            if (rectTransform == null)
                throw new ArgumentNullException(nameof(rectTransform));

            // The layout of the canvas may not be counted yet in the first frame.
            Canvas.ForceUpdateCanvases();

            Vector3[] corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);

            // 0 bottom left, 1 top left, 2 top right, 3 bottom right.
            return corners[1].y;
        }
    }
}
