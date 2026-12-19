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

        // We remember the pictures to remove them when another level is shown.
        private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();

        // The catalog is a parameter, like the floor catalog of GridView:
        // it comes from the season of the level.
        public void Show(LevelData level, ObjectSpriteCatalog catalog)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));

            if (_objectPrefab == null)
                throw new InvalidOperationException("Object Prefab is not assigned.");

            if (_placeholderSprite == null)
                throw new InvalidOperationException("Placeholder Sprite is not assigned.");

            Clear();

            foreach (MapObject mapObject in level.Objects)
            {
                MapObjectArea area = MapObjectArea.Of(mapObject.Positions);

                if (catalog.TryGetSprite(mapObject.Type.Id, mapObject.LookId, area.Width, area.Height, out Sprite sprite))
                    ShowPicture(sprite, area);
                else
                    ShowPlaceholder(mapObject);
            }
        }

        private void ShowPicture(Sprite sprite, MapObjectArea area)
        {
            // The picture is already area.Width x area.Height units (512 px per cell,
            // 512 Pixels Per Unit), so it is not scaled.
            SpriteRenderer objectRenderer = Create(sprite, new Vector3(area.CenterX, area.CenterY, 0f));
            objectRenderer.color = Color.white;
        }

        // One square for each cell, not one big square: it shows the real cells of the object.
        private void ShowPlaceholder(MapObject mapObject)
        {
            foreach (GridPosition position in mapObject.Positions)
            {
                SpriteRenderer placeholder = Create(_placeholderSprite, new Vector3(position.X, position.Y, 0f));
                placeholder.color = _placeholderColor;
            }
        }

        private SpriteRenderer Create(Sprite sprite, Vector3 localPosition)
        {
            SpriteRenderer objectRenderer = Instantiate(_objectPrefab, transform);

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
