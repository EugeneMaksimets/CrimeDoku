using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Draws the walls of a map: long runs of the wall picture, a post on every corner
    /// and junction, and a soft shadow under every run.
    /// Which walls exist is decided in Domain (GridData.GetWalls), where the runs and posts
    /// are is decided in GridWallRunsLayout, here we only place the sprites.
    /// It is a separate component from GridView, so each class has one job.
    /// </summary>
    public sealed class GridWallsView : MonoBehaviour
    {
        // A SpriteRenderer with a horizontal wall picture that repeats along its length
        // (Mesh Type Full Rect). A vertical wall is the same picture turned by 90 degrees,
        // so the picture must look the same from both sides.
        [SerializeField]
        private SpriteRenderer _wallPrefab;

        // A square post, above the walls (a higher Order in Layer on the same layer).
        [SerializeField]
        private SpriteRenderer _postPrefab;

        // In units (1 cell = 1 unit). The outer walls and posts go out of the map by half
        // of their size, so the horizontal margin of the camera must be at least half of the post size.
        [SerializeField]
        private float _wallThickness = 0.15f;

        // A post is a little wider than the wall, so it covers the ends of the runs.
        [SerializeField]
        private float _postSize = 0.21f;

        // A soft rectangle (a 9-slice sprite) under the objects, like the shadows of the objects.
        [Header("Shadow")]
        [SerializeField]
        private SpriteRenderer _shadowPrefab;

        [SerializeField]
        private Color _shadowColor = new Color(0.08f, 0.04f, 0.02f, 0.45f);

        // To the right and down, because the light in the pictures comes from the top-left.
        [SerializeField]
        private Vector2 _shadowOffset = new Vector2(0.035f, -0.035f);

        [SerializeField, Min(0f)]
        private float _shadowSpread = 0.02f;

        // We remember the sprites to remove them when another level is shown.
        private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();

        // MapObjectsView needs it to put objects against the walls: one number in the scene,
        // so the objects and the walls always agree.
        public float WallThickness => _wallThickness;

        public void Show(GridData grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            CheckSettings();
            Clear();

            IReadOnlyList<GridWall> walls = grid.GetWalls();

            foreach (GridWallRun run in GridWallRunsLayout.CalculateRuns(walls))
            {
                ShowShadow(run);
                ShowWall(run);
            }

            foreach (Vector2 post in GridWallRunsLayout.CalculatePosts(walls))
                ShowPost(post);
        }

        // The values come from the Inspector, so a wrong value is a mistake in the scene,
        // not a wrong argument.
        private void CheckSettings()
        {
            if (_wallPrefab == null)
                throw new InvalidOperationException("Wall Prefab is not assigned.");

            if (_postPrefab == null)
                throw new InvalidOperationException("Post Prefab is not assigned.");

            if (_shadowPrefab == null)
                throw new InvalidOperationException("Shadow Prefab is not assigned.");

            if (_wallThickness <= 0f)
                throw new InvalidOperationException("Wall Thickness must be greater than zero.");

            if (_postSize <= 0f)
                throw new InvalidOperationException("Post Size must be greater than zero.");
        }

        private void ShowWall(GridWallRun run)
        {
            SpriteRenderer wall = Create(_wallPrefab, run.Center);
            Vector2 pictureSize = wall.sprite.bounds.size;

            // The same scale on both axes, so the picture is not stretched:
            // the height of the picture becomes the thickness of the wall.
            float scale = _wallThickness / pictureSize.y;
            wall.transform.localScale = new Vector3(scale, scale, 1f);

            // Tiled: the picture repeats along the run. The size is in the units
            // of the not scaled sprite, so the length is divided by the scale.
            wall.drawMode = SpriteDrawMode.Tiled;
            wall.size = new Vector2(run.Length / scale, pictureSize.y);

            if (run.IsVertical)
                wall.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        private void ShowPost(Vector2 point)
        {
            SpriteRenderer post = Create(_postPrefab, point);
            float scale = _postSize / post.sprite.bounds.size.x;
            post.transform.localScale = new Vector3(scale, scale, 1f);
        }

        // The shadow goes under the posts at both ends too, so every corner gets a shadow.
        private void ShowShadow(GridWallRun run)
        {
            SpriteRenderer shadow = Create(_shadowPrefab, run.Center + _shadowOffset);

            float along = run.Length + _postSize;
            float across = _wallThickness + _shadowSpread * 2f;

            // Sliced: the soft edges keep their width, only the middle is stretched.
            shadow.drawMode = SpriteDrawMode.Sliced;
            shadow.size = run.IsVertical ? new Vector2(across, along) : new Vector2(along, across);
            shadow.color = _shadowColor;
        }

        private SpriteRenderer Create(SpriteRenderer prefab, Vector2 localPosition)
        {
            SpriteRenderer spriteRenderer = Instantiate(prefab, transform);

            // Local position: if we move the GridWallsView, all walls move with it.
            spriteRenderer.transform.localPosition = localPosition;

            _renderers.Add(spriteRenderer);
            return spriteRenderer;
        }

        private void Clear()
        {
            foreach (SpriteRenderer spriteRenderer in _renderers)
                // spriteRenderer.gameObject, not spriteRenderer: Destroy(spriteRenderer) removes
                // only the component and leaves an empty object of the old wall on the scene.
                Destroy(spriteRenderer.gameObject);

            _renderers.Clear();
        }
    }
}
