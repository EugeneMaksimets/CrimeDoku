using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.MapObjects;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Draws the height of the north walls: a strip of wallpaper and wood under the top of
    /// every wall above a room, and small decorations (pictures, a clock...) on it.
    /// Where the strips and the decorations are is decided in NorthWallLayout, here we only
    /// place the sprites. The top of the wall (GridWallsView) is drawn over the upper edge
    /// of the strip, so the strip seems to go down from it.
    /// </summary>
    public sealed class NorthWallsView : MonoBehaviour
    {
        // A SpriteRenderer with a horizontal picture that repeats along its length
        // (Mesh Type Full Rect). On the Floor layer above the floor and the grid lines,
        // but under the objects and the people: they stand in front of the wall.
        [SerializeField]
        private SpriteRenderer _facePrefab;

        // In cells, from the middle of the wall down. The strip covers the top of the upper
        // row of the room, so a big value makes the cells there hard to see.
        [SerializeField, Range(0.05f, 0.9f)]
        private float _faceHeight = 0.35f;

        // A SpriteRenderer above the strip (a higher Order in Layer on the same layer).
        [Header("Decorations")]
        [SerializeField]
        private SpriteRenderer _decorPrefab;

        // Hung one after another, from the first one. Empty: the walls have no decorations.
        [SerializeField]
        private Sprite[] _decorSprites = Array.Empty<Sprite>();

        // In cells: the height of the tallest decoration. All of them get the same scale,
        // so a small clock stays smaller than a big mirror, like in the pictures.
        [SerializeField]
        private float _decorHeight = 0.16f;

        // In cells: from the middle of the wall down to the center of a decoration.
        [SerializeField]
        private float _decorDrop = 0.16f;

        // We remember the sprites to remove them when another level is shown.
        private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();

        // The objects are needed to hang nothing above them (NorthWallLayout).
        public void Show(GridData grid, IReadOnlyList<MapObject> objects)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            if (objects == null)
                throw new ArgumentNullException(nameof(objects));

            CheckSettings();
            Clear();

            foreach (GridWallRun face in NorthWallLayout.CalculateFaces(grid))
                ShowFace(face);

            if (_decorSprites.Length == 0)
                return;

            float decorScale = _decorHeight / GetTallestDecorHeight();
            IReadOnlyList<GridPosition> decorCells = NorthWallLayout.CalculateDecorCells(grid, objects);

            for (int i = 0; i < decorCells.Count; i++)
                ShowDecor(decorCells[i], _decorSprites[i % _decorSprites.Length], decorScale);
        }

        // The values come from the Inspector, so a wrong value is a mistake in the scene,
        // not a wrong argument.
        private void CheckSettings()
        {
            if (_facePrefab == null)
                throw new InvalidOperationException("Face Prefab is not assigned.");

            if (_facePrefab.sprite == null)
                throw new InvalidOperationException("Face Prefab has no picture.");

            if (_faceHeight <= 0f || _faceHeight >= 1f)
                throw new InvalidOperationException("Face Height must be between 0 and 1 cell.");

            if (_decorSprites == null || _decorSprites.Length == 0)
                return;

            if (_decorPrefab == null)
                throw new InvalidOperationException("Decor Prefab is not assigned.");

            // A loop with == and not Array.IndexOf: an empty slot in the Inspector is a Unity
            // "fake null" object, only the == of Unity sees that it is empty.
            foreach (Sprite sprite in _decorSprites)
            {
                if (sprite == null)
                    throw new InvalidOperationException("Decor Sprites has an empty slot.");
            }

            if (_decorHeight <= 0f)
                throw new InvalidOperationException("Decor Height must be greater than zero.");
        }

        private void ShowFace(GridWallRun face)
        {
            Vector2 center = new Vector2(face.Center.x, face.Center.y - _faceHeight * 0.5f);
            SpriteRenderer strip = Create(_facePrefab, _facePrefab.sprite, center);
            Vector2 pictureSize = strip.sprite.bounds.size;

            // The same scale on both axes, so the picture is not stretched:
            // the height of the picture becomes the height of the strip.
            float scale = _faceHeight / pictureSize.y;
            strip.transform.localScale = new Vector3(scale, scale, 1f);

            // Tiled: the picture repeats along the wall. The size is in the units
            // of the not scaled sprite, so the length is divided by the scale.
            strip.drawMode = SpriteDrawMode.Tiled;
            strip.size = new Vector2(face.Length / scale, pictureSize.y);
        }

        private void ShowDecor(GridPosition cell, Sprite sprite, float scale)
        {
            Vector2 center = new Vector2(cell.X, cell.Y + 0.5f - _decorDrop);
            SpriteRenderer decor = Create(_decorPrefab, sprite, center);
            decor.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private float GetTallestDecorHeight()
        {
            float tallest = 0f;

            foreach (Sprite sprite in _decorSprites)
                tallest = Mathf.Max(tallest, sprite.bounds.size.y);

            return tallest;
        }

        private SpriteRenderer Create(SpriteRenderer prefab, Sprite sprite, Vector2 localPosition)
        {
            SpriteRenderer spriteRenderer = Instantiate(prefab, transform);

            // Local position: if we move the view, the walls move with it.
            spriteRenderer.transform.localPosition = localPosition;
            spriteRenderer.sprite = sprite;

            _renderers.Add(spriteRenderer);
            return spriteRenderer;
        }

        private void Clear()
        {
            foreach (SpriteRenderer spriteRenderer in _renderers)
                Destroy(spriteRenderer.gameObject);

            _renderers.Clear();
        }
    }
}
