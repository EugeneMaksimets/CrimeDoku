using System;
using Crimedoku.Presentation.Background;
using Crimedoku.Presentation.Grid;
using NUnit.Framework;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Background
{
    [TestFixture]
    public class BackgroundLayoutTests
    {
        // A simple tile of 2 x 2 units. The real picture can have any size: the view reads it from the sprite.
        private static readonly Vector2 TileSize = new Vector2(2f, 2f);

        // Float numbers are not exact, so we compare them with a small allowed difference.
        private const float Tolerance = 0.0001f;

        // A phone in portrait (9 : 19.5), a square and a wide screen;
        // camera centers on a cell center and on a cell border.
        [TestCase(9f / 19.5f, 2f, 3f)]
        [TestCase(9f / 19.5f, 2.5f, 3.5f)]
        [TestCase(1f, 2.5f, 2f)]
        [TestCase(16f / 9f, 0f, 0f)]
        public void Calculate_CoversEverythingTheCameraSees(float aspect, float centerX, float centerY)
        {
            // Arrange
            GridCameraLayout camera = new GridCameraLayout(new Vector2(centerX, centerY), 7.3f);
            Rect visible = GetVisibleRect(camera, aspect);

            // Act
            Rect background = ToRect(BackgroundLayout.Calculate(camera, aspect, TileSize));

            // Assert
            Assert.LessOrEqual(background.xMin, visible.xMin);
            Assert.LessOrEqual(background.yMin, visible.yMin);
            Assert.GreaterOrEqual(background.xMax, visible.xMax);
            Assert.GreaterOrEqual(background.yMax, visible.yMax);
        }

        // An even number of tiles, so a border between tiles is in the center
        // and the pattern does not jump when the screen size changes.
        [TestCase(9f / 19.5f, 4.1f)]
        [TestCase(1f, 3f)]
        [TestCase(16f / 9f, 10.7f)]
        public void Calculate_SizeIsEvenNumberOfTiles(float aspect, float orthographicSize)
        {
            // Arrange
            GridCameraLayout camera = new GridCameraLayout(Vector2.zero, orthographicSize);

            // Act
            Vector2 size = BackgroundLayout.Calculate(camera, aspect, TileSize).Size;

            // Assert
            AssertEvenNumberOfTiles(size.x, TileSize.x);
            AssertEvenNumberOfTiles(size.y, TileSize.y);
        }

        // The center is on a cell center (whole numbers), so the slab joints
        // of the picture are on the lines between cells.
        [TestCase(2f, 3f, 2f, 3f)]
        [TestCase(2.5f, 3.5f, 2f, 4f)]
        [TestCase(0.4f, -0.4f, 0f, 0f)]
        public void Calculate_CenterIsOnCellCenter(float cameraX, float cameraY, float expectedX, float expectedY)
        {
            // Arrange
            GridCameraLayout camera = new GridCameraLayout(new Vector2(cameraX, cameraY), 5f);

            // Act
            Vector2 center = BackgroundLayout.Calculate(camera, 1f, TileSize).Center;

            // Assert: Mathf.Round rounds x.5 to the even number, like 2.5 -> 2 and 3.5 -> 4.
            Assert.AreEqual(expectedX, center.x, Tolerance);
            Assert.AreEqual(expectedY, center.y, Tolerance);
        }

        // The tile does not have to be square: each axis uses its own tile size.
        [Test]
        public void Calculate_NotSquareTile_UsesSizeOfEachAxis()
        {
            // Arrange
            GridCameraLayout camera = new GridCameraLayout(Vector2.zero, 5f);
            Vector2 tile = new Vector2(3f, 1f);

            // Act
            Vector2 size = BackgroundLayout.Calculate(camera, 1f, tile).Size;

            // Assert
            AssertEvenNumberOfTiles(size.x, tile.x);
            AssertEvenNumberOfTiles(size.y, tile.y);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void Calculate_WrongAspect_Throws(float aspect)
        {
            GridCameraLayout camera = new GridCameraLayout(Vector2.zero, 5f);

            Assert.Throws<ArgumentOutOfRangeException>(() => BackgroundLayout.Calculate(camera, aspect, TileSize));
        }

        [TestCase(0f, 2f)]
        [TestCase(2f, 0f)]
        [TestCase(-2f, 2f)]
        public void Calculate_WrongTileSize_Throws(float width, float height)
        {
            GridCameraLayout camera = new GridCameraLayout(Vector2.zero, 5f);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => BackgroundLayout.Calculate(camera, 1f, new Vector2(width, height)));
        }

        [TestCase(0f)]
        [TestCase(-3f)]
        public void Calculate_CameraSeesNothing_Throws(float orthographicSize)
        {
            GridCameraLayout camera = new GridCameraLayout(Vector2.zero, orthographicSize);

            Assert.Throws<ArgumentOutOfRangeException>(() => BackgroundLayout.Calculate(camera, 1f, TileSize));
        }

        private static Rect GetVisibleRect(GridCameraLayout camera, float aspect)
        {
            float height = camera.OrthographicSize * 2f;
            float width = height * aspect;

            return new Rect(camera.Center.x - width / 2f, camera.Center.y - height / 2f, width, height);
        }

        private static Rect ToRect(BackgroundLayoutResult layout)
        {
            return new Rect(layout.Center - layout.Size / 2f, layout.Size);
        }

        private static void AssertEvenNumberOfTiles(float size, float tile)
        {
            float tiles = size / tile;

            Assert.AreEqual(Mathf.Round(tiles), tiles, Tolerance, "Not a whole number of tiles.");
            Assert.AreEqual(0, (int)Mathf.Round(tiles) % 2, "Not an even number of tiles.");
        }
    }
}
