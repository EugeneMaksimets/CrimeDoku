using System;
using Crimedoku.Presentation.Grid;
using UnityEngine;

namespace Crimedoku.Presentation.Background
{
    /// <summary>
    /// Draws the plum plaster wall around the house: one tiled sprite that covers
    /// everything the camera sees. Its size and place come from BackgroundLayout.
    /// The background follows the camera, not the map, so it is placed in world units.
    /// </summary>
    public sealed class BackgroundView : MonoBehaviour
    {
        // A SpriteRenderer on the sorting layer Background (under Floor).
        // The picture must have the mesh type Full Rect, or Tiled does not work well.
        [SerializeField]
        private SpriteRenderer _backgroundPrefab;

        // We remember the background to remove it when another level is shown.
        private SpriteRenderer _background;

        public void Show(GridCameraLayout cameraLayout, float aspect)
        {
            if (_backgroundPrefab == null)
                throw new InvalidOperationException("Background Prefab is not assigned.");

            if (_backgroundPrefab.sprite == null)
                throw new InvalidOperationException("Background Prefab has no Sprite assigned.");

            Vector2 tileSize = _backgroundPrefab.sprite.bounds.size;
            BackgroundLayoutResult layout = BackgroundLayout.Calculate(cameraLayout, aspect, tileSize);

            Clear();

            _background = Instantiate(_backgroundPrefab, transform);

            // Tiled: the picture repeats, it is not stretched.
            _background.drawMode = SpriteDrawMode.Tiled;
            _background.size = layout.Size;

            // position, not localPosition: the center is where the camera looks,
            // and it must not move if the BackgroundView object is moved on the scene.
            _background.transform.position = new Vector3(layout.Center.x, layout.Center.y, 0f);
        }

        private void Clear()
        {
            if (_background == null)
                return;

            // _background.gameObject, not _background: Destroy(_background) removes
            // only the SpriteRenderer and leaves an empty object on the scene.
            Destroy(_background.gameObject);
            _background = null;
        }
    }
}
