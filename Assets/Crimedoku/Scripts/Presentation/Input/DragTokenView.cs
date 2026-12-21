using System;
using UnityEngine;
using UnityEngine.UI;

namespace Crimedoku.Presentation.Input
{
    /// <summary>
    /// The round portrait that follows the finger while the player drags a character.
    /// It is in the Canvas and not on the map: the hand is drawn over the map and would hide it.
    /// It must be the last child of the Canvas, to be in front of the hand.
    /// The object is turned off in the scene and is on only during a drag. Do not hide it in Awake:
    /// Awake of a turned off object is called at the first Show and would hide it at once.
    /// </summary>
    public sealed class DragTokenView : MonoBehaviour
    {
        [SerializeField]
        private Image _portrait;

        // cellPixels: the size of a map cell on the screen, the token is a little bigger.
        public void Show(Sprite portrait, float cellPixels)
        {
            if (portrait == null)
                throw new ArgumentNullException(nameof(portrait));

            if (_portrait == null)
                throw new InvalidOperationException("Portrait is not assigned.");

            // true: this object is turned off now.
            Canvas canvas = GetComponentInParent<Canvas>(true);

            if (canvas == null)
                throw new InvalidOperationException("DragTokenView is not in a Canvas.");

            _portrait.sprite = portrait;

            // Only the root gets a size: the mask, the portrait and the ring are stretched with it.
            float size = DragTokenLayout.CalculateSize(cellPixels, canvas.scaleFactor);
            ((RectTransform)transform).sizeDelta = new Vector2(size, size);

            gameObject.SetActive(true);
        }

        // In a Screen Space - Overlay canvas the world position of a UI element is its screen point.
        public void MoveTo(Vector2 screenPoint)
        {
            transform.position = screenPoint;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
