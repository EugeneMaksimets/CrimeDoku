using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;
using UnityEngine;

namespace Crimedoku.Presentation.MapObjects
{
    /// <summary>
    /// Draws the objects of a level (sofas, tables...) with the pictures of the season.
    /// One picture for the whole object, in the center of its rectangle.
    /// If the season has no picture of this size for the type, every cell of the object
    /// gets a gray placeholder: the player must still see where nobody can stand.
    /// SeasonTests find such objects, so a missing picture is found before a release.
    /// Under every picture lies a soft shadow (ObjectShadowLayout), except for flat looks
    /// like rugs. A placeholder gets no shadow: it is only a mark, not a thing in the room.
    /// A one-cell object next to a wall stands against it (ObjectWallSnapLayout), and its
    /// shadow goes with it. Flat looks stay in the middle: a rug lies on the floor, it does
    /// not stand against a wall.
    /// </summary>
    public sealed class MapObjectsView : MonoBehaviour
    {
        // A SpriteRenderer on the sorting layer Object: above the floor, under the walls.
        [SerializeField]
        private SpriteRenderer _objectPrefab;

        // A 1 x 1 unit sprite, for an object without a picture.
        [SerializeField]
        private Sprite _placeholderSprite;

        [SerializeField]
        private Color _placeholderColor = new Color(0.35f, 0.35f, 0.35f, 0.9f);

        // A soft rectangle (a 9-slice sprite) on the sorting layer Object with a lower
        // order than the objects: every shadow is under every object, also under its neighbours.
        [Header("Shadow")]
        [SerializeField]
        private SpriteRenderer _shadowPrefab;

        // Dark warm brown, not black: on a brown wooden floor black looks like a hole.
        [SerializeField]
        private Color _shadowColor = new Color(0.08f, 0.04f, 0.02f, 0.45f);

        // To the right and down, because the light in the pictures comes from the top-left.
        [SerializeField]
        private Vector2 _shadowOffset = new Vector2(0.04f, -0.03f);

        [SerializeField, Min(0f)]
        private float _shadowSpread = 0.03f;

        [SerializeField, Range(0f, 0.9f)]
        private float _shadowTopCut = 0.4f;

        // An empty space between an object and the wall it stands against, in units.
        [Header("Walls")]
        [SerializeField, Min(0f)]
        private float _wallGap = 0f;

        // We remember the pictures and their shadows to remove them when another level is shown.
        private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();

        // The catalog is a parameter, like the floor catalog of GridView:
        // it comes from the season of the level.
        // wallThickness: the thickness of the walls on the screen (GridWallsView.WallThickness),
        // a parameter and not a field here, so there is only one number for it in the scene.
        public void Show(LevelData level, ObjectSpriteCatalog catalog, float wallThickness)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));

            if (_objectPrefab == null)
                throw new InvalidOperationException("Object Prefab is not assigned.");

            if (_placeholderSprite == null)
                throw new InvalidOperationException("Placeholder Sprite is not assigned.");

            if (_shadowPrefab == null)
                throw new InvalidOperationException("Shadow Prefab is not assigned.");

            if (wallThickness <= 0f || wallThickness >= 1f)
                throw new ArgumentOutOfRangeException(nameof(wallThickness), "The wall must be thinner than a cell.");

            Clear();

            foreach (MapObject mapObject in level.Objects)
            {
                MapObjectArea area = MapObjectArea.Of(mapObject.Positions);

                if (catalog.TryGetSprite(mapObject.Type.Id, mapObject.LookId, area.Width, area.Height, out Sprite sprite))
                {
                    Vector3 center = new Vector3(area.CenterX, area.CenterY, 0f);
                    bool flat = catalog.IsFlat(sprite);

                    if (!flat && area.Width == 1 && area.Height == 1)
                        center += (Vector3)GetWallOffset(level.Grid, mapObject.Positions[0], sprite, wallThickness);

                    if (!flat)
                        ShowShadow(sprite, center);

                    ShowPicture(sprite, center);
                }
                else
                    ShowPlaceholder(mapObject);
            }
        }

        private void ShowPicture(Sprite sprite, Vector3 center)
        {
            // The picture is already as big as its cells (512 px per cell,
            // 512 Pixels Per Unit), so it is not scaled.
            SpriteRenderer objectRenderer = Create(_objectPrefab, sprite, center);
            objectRenderer.color = Color.white;
        }

        // Objects on two or more cells fill their cells, so only one-cell objects are moved.
        private Vector2 GetWallOffset(GridData grid, GridPosition position, Sprite sprite, float wallThickness)
        {
            return ObjectWallSnapLayout.Calculate(
                grid,
                position,
                ObjectShadowLayout.GetContentRect(sprite),
                wallThickness,
                _wallGap);
        }

        private void ShowShadow(Sprite objectSprite, Vector3 objectCenter)
        {
            Rect shadow = ObjectShadowLayout.Calculate(
                ObjectShadowLayout.GetContentRect(objectSprite),
                _shadowOffset,
                _shadowSpread,
                _shadowTopCut);

            Vector3 center = objectCenter + new Vector3(shadow.center.x, shadow.center.y, 0f);
            SpriteRenderer shadowRenderer = Create(_shadowPrefab, _shadowPrefab.sprite, center);

            // Sliced: the soft edges keep their width, only the middle is stretched.
            shadowRenderer.drawMode = SpriteDrawMode.Sliced;
            shadowRenderer.size = shadow.size;
            shadowRenderer.color = _shadowColor;
        }

        // One square for each cell, not one big square: it shows the real cells of the object.
        private void ShowPlaceholder(MapObject mapObject)
        {
            foreach (GridPosition position in mapObject.Positions)
            {
                SpriteRenderer placeholder = Create(_objectPrefab, _placeholderSprite, new Vector3(position.X, position.Y, 0f));
                placeholder.color = _placeholderColor;
            }
        }

        private SpriteRenderer Create(SpriteRenderer prefab, Sprite sprite, Vector3 localPosition)
        {
            SpriteRenderer objectRenderer = Instantiate(prefab, transform);

            // Local position: if we move the view, all objects move with it.
            objectRenderer.transform.localPosition = localPosition;
            objectRenderer.sprite = sprite;

            _renderers.Add(objectRenderer);
            return objectRenderer;
        }

        private void Clear()
        {
            foreach (SpriteRenderer objectRenderer in _renderers)
                Destroy(objectRenderer.gameObject);

            _renderers.Clear();
        }
    }
}
