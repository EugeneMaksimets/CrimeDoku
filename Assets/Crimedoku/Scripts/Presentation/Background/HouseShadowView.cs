using System;
using Crimedoku.Domain.Grid;
using UnityEngine;

namespace Crimedoku.Presentation.Background
{
    /// <summary>
    /// Draws a soft dark shadow under the whole house, on the background around it,
    /// so the house stands on the ground and does not get lost on the dark background.
    /// Where the shadow is comes from HouseShadowLayout; here we only place the sprite.
    /// The floor covers the middle of the shadow, so only its soft edge around the house is seen.
    /// </summary>
    public sealed class HouseShadowView : MonoBehaviour
    {
        // A soft rectangle (a 9-slice sprite) on the sorting layer Background,
        // above the background (a higher Order in Layer) and under the floor.
        [SerializeField]
        private SpriteRenderer _shadowPrefab;

        // To the right and down, because the light in the pictures comes from the top-left.
        [SerializeField]
        private Vector2 _offset = new Vector2(0.12f, -0.15f);

        // How much bigger than the house the shadow is on every side, in units.
        // More than half of a post (GridWallsView), so the shadow comes out from under the walls.
        [SerializeField, Min(0f)]
        private float _spread = 0.35f;

        // The width of the soft edge in units. The 9-slice picture has its own edge
        // (border / Pixels Per Unit), made for small objects; the house needs a wider one,
        // so the sprite is scaled.
        [SerializeField]
        private float _softEdge = 0.5f;

        // We remember the shadow to remove it when another level is shown.
        private SpriteRenderer _shadow;

        public void Show(GridData grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            if (_shadowPrefab == null)
                throw new InvalidOperationException("Shadow Prefab is not assigned.");

            if (_softEdge <= 0f)
                throw new InvalidOperationException("Soft Edge must be greater than zero.");

            Sprite sprite = _shadowPrefab.sprite;

            if (sprite == null || sprite.border.x <= 0f)
                throw new InvalidOperationException("Shadow Prefab needs a 9-slice sprite with a border.");

            Rect shadow = HouseShadowLayout.Calculate(grid, _offset, _spread);

            Clear();

            _shadow = Instantiate(_shadowPrefab, transform);
            _shadow.transform.localPosition = new Vector3(shadow.center.x, shadow.center.y, 0f);

            // The same scale on both axes keeps the edge soft and round in the corners.
            float pictureEdge = sprite.border.x / sprite.pixelsPerUnit;
            float scale = _softEdge / pictureEdge;
            _shadow.transform.localScale = new Vector3(scale, scale, 1f);

            // Sliced: the soft edges keep their width, only the middle is stretched.
            // The size is in the units of the not scaled sprite, so it is divided by the scale.
            _shadow.drawMode = SpriteDrawMode.Sliced;
            _shadow.size = shadow.size / scale;
        }

        private void Clear()
        {
            if (_shadow == null)
                return;

            // _shadow.gameObject, not _shadow: Destroy(_shadow) removes only the SpriteRenderer
            // and leaves an empty object on the scene.
            Destroy(_shadow.gameObject);
            _shadow = null;
        }
    }
}
