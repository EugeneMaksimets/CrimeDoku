using System;
using Crimedoku.Presentation.Grid;
using UnityEngine;

namespace Crimedoku.Presentation.Background
{
    /// <summary>
    /// Calculates where the background behind the map is and how big it is.
    /// The background must cover everything the camera sees, on any screen shape.
    /// It does not use Unity objects, only numbers, so we can test it without a scene.
    /// </summary>
    public static class BackgroundLayout
    {
        // One more tile on every side than the screen needs: the center is moved a little
        // to a cell center (see SnapToCellCenter), and the edge of the background must not
        // come into the screen after that.
        private const int ExtraTilesPerSide = 1;

        /// <summary>
        /// camera: what the camera sees (GridCameraFitter), aspect: screen width / screen height,
        /// tileSize: the size of one background picture in units.
        /// </summary>
        public static BackgroundLayoutResult Calculate(GridCameraLayout camera, float aspect, Vector2 tileSize)
        {
            if (camera.OrthographicSize <= 0f)
                throw new ArgumentOutOfRangeException(nameof(camera), "The camera must see something.");

            if (aspect <= 0f)
                throw new ArgumentOutOfRangeException(nameof(aspect));

            if (tileSize.x <= 0f || tileSize.y <= 0f)
                throw new ArgumentOutOfRangeException(nameof(tileSize));

            float visibleHeight = camera.OrthographicSize * 2f;
            float visibleWidth = visibleHeight * aspect;

            float width = CalculateEvenSize(visibleWidth, tileSize.x);
            float height = CalculateEvenSize(visibleHeight, tileSize.y);

            Vector2 center = new Vector2(SnapToCellCenter(camera.Center.x), SnapToCellCenter(camera.Center.y));

            return new BackgroundLayoutResult(center, new Vector2(width, height));
        }

        // An even number of tiles: then a border between two tiles is exactly in the center
        // of the background, so the pattern is in the same place for every screen size.
        private static float CalculateEvenSize(float visibleSize, float tileSize)
        {
            float requiredSize = visibleSize + ExtraTilesPerSide * 2f * tileSize;

            int tileCount = Mathf.CeilToInt(requiredSize / tileSize);
            int evenTileCount = Mathf.CeilToInt(tileCount / 2f) * 2;

            return evenTileCount * tileSize;
        }

        // The picture is 2 x 2 cells with slab joints at 1/4 and 3/4 of it, so the joints are
        // half a cell away from the borders of the tiles. With the center of the background
        // (a border of tiles) on a cell center, the joints are on the lines between cells:
        // the house stands on the same grid as the stone slabs around it.
        // The camera center is a cell center or a cell border, so the move is at most 0.5.
        private static float SnapToCellCenter(float coordinate)
        {
            return Mathf.Round(coordinate);
        }
    }
}
