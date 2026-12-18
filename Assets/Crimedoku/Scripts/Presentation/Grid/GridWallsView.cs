using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Draws the walls of a map: one wall prefab for each piece from GridData.GetWalls.
    /// Which walls exist is decided in Domain, here we only place and stretch the sprites.
    /// It is a separate component from GridView, so each class has one job.
    /// </summary>
    public sealed class GridWallsView : MonoBehaviour
    {
        [SerializeField]
        private SpriteRenderer _wallPrefab;

        // In units (1 cell = 1 unit). The outer walls go out of the map by half of it,
        // so the horizontal margin of the camera must be at least half of the thickness.
        [SerializeField]
        private float _wallThickness = 0.12f;

        // We remember the walls to remove them when another level is shown.
        private readonly List<SpriteRenderer> _walls = new List<SpriteRenderer>();

        public void Show(GridData grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            if (_wallPrefab == null)
                throw new InvalidOperationException("Wall Prefab is not assigned.");

            // The value comes from the Inspector, so it is a mistake in the scene,
            // not a wrong argument: the same exception as for the prefab.
            if (_wallThickness <= 0f)
                throw new InvalidOperationException("Wall Thickness must be greater than zero.");

            Clear();

            foreach (GridWall wall in grid.GetWalls())
            {
                GridWallLayoutResult layout = GridWallLayout.Calculate(wall, _wallThickness);

                SpriteRenderer wallRenderer = Instantiate(_wallPrefab, transform);
                Transform wallTransform = wallRenderer.transform;

                // Local position: if we move the GridWallsView, all walls move with it.
                wallTransform.localPosition = new Vector3(layout.CenterX, layout.CenterY, 0f);

                // The sprite is 1 x 1 unit, so the scale is the size of the wall in units.
                wallTransform.localScale = new Vector3(layout.Width, layout.Height, 1f);

                _walls.Add(wallRenderer);
            }
        }

        private void Clear()
        {
            foreach (SpriteRenderer wall in _walls)
                // wall.gameObject, not wall: Destroy(wall) removes only the SpriteRenderer
                // and leaves an empty object of the old wall on the scene.
                Destroy(wall.gameObject);

            _walls.Clear();
        }
    }
}
