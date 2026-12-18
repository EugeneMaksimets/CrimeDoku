using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Presentation.Grid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Grid
{
    /// <summary>
    /// Tests for GridWallsView with the real prefabs of the game.
    /// Which walls exist is tested in GridDataTests, the numbers in GridWallLayoutTests.
    /// Here we check that the view puts these walls on the scene.
    /// Showing a second level is not tested: Unity allows Destroy only in Play Mode.
    /// </summary>
    [TestFixture]
    public class GridWallsViewTests
    {
        private const string WallPrefabPath = "Assets/Crimedoku/Prefabs/GridWall.prefab";
        private const string CellPrefabPath = "Assets/Crimedoku/Prefabs/GridCell.prefab";
        private const float Thickness = 0.1f;
        private const float Tolerance = 0.0001f;

        private GridWallsView _view;

        [SetUp]
        public void SetUp()
        {
            SpriteRenderer prefab = LoadPrefab(WallPrefabPath);

            _view = new GameObject("GridWallsView").AddComponent<GridWallsView>();

            // The fields are private, so we fill them like the Inspector does.
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_wallPrefab").objectReferenceValue = prefab;
            serializedView.FindProperty("_wallThickness").floatValue = Thickness;
            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The walls are children, they go too.
            UnityEngine.Object.DestroyImmediate(_view.gameObject);
        }

        // Two rooms: the left column is room 1, the rest is room 2.
        [Test]
        public void Show_Grid_MakesOneObjectForEachWall()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 1 },
                { 2, 2 },
                { 2, 2 }
            });

            // Act
            _view.Show(grid);

            // Assert
            Assert.AreEqual(grid.GetWalls().Count, GetWalls().Count);
        }

        // One cell = four walls around the point (0, 0). The vertical ones are higher than wide.
        [Test]
        public void Show_OneCell_PutsWallsAroundIt()
        {
            // Act
            _view.Show(CreateGrid(new[,] { { 1 } }));

            // Assert
            List<Transform> walls = GetWalls();
            Assert.AreEqual(4, walls.Count);

            AssertWall(walls, new Vector2(0f, 0.5f), new Vector2(1.1f, 0.1f));  // North
            AssertWall(walls, new Vector2(0f, -0.5f), new Vector2(1.1f, 0.1f)); // South
            AssertWall(walls, new Vector2(0.5f, 0f), new Vector2(0.1f, 1.1f));  // East
            AssertWall(walls, new Vector2(-0.5f, 0f), new Vector2(0.1f, 1.1f)); // West
        }

        [Test]
        public void Show_MovedView_WallsMoveWithIt()
        {
            // Arrange
            _view.transform.position = new Vector3(10f, 20f);

            // Act
            _view.Show(CreateGrid(new[,] { { 1 } }));

            // Assert
            Assert.IsTrue(GetWalls().Any(wall => wall.position == new Vector3(10f, 20.5f)));
        }

        [Test]
        public void Show_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _view.Show(null));
        }

        [Test]
        public void Show_NoPrefab_ThrowsClearMessage()
        {
            // Arrange
            SetField("_wallPrefab", property => property.objectReferenceValue = null);

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(CreateGrid(new[,] { { 1 } })));

            // Assert
            StringAssert.Contains("Wall Prefab", exception.Message);
        }

        [Test]
        public void Show_ZeroThickness_ThrowsClearMessage()
        {
            // Arrange
            SetField("_wallThickness", property => property.floatValue = 0f);

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(CreateGrid(new[,] { { 1 } })));

            // Assert
            StringAssert.Contains("Wall Thickness", exception.Message);
        }

        // The order of layers is set by hand in two prefabs, so it is easy to break.
        // A bigger layer value is drawn later, so on top.
        [Test]
        public void WallPrefab_IsDrawnAboveFloor()
        {
            // Arrange
            SpriteRenderer wall = LoadPrefab(WallPrefabPath);
            SpriteRenderer floor = LoadPrefab(CellPrefabPath);

            // Act
            int wallLayer = SortingLayer.GetLayerValueFromID(wall.sortingLayerID);
            int floorLayer = SortingLayer.GetLayerValueFromID(floor.sortingLayerID);

            // Assert
            Assert.Greater(wallLayer, floorLayer);
        }

        private static SpriteRenderer LoadPrefab(string path)
        {
            SpriteRenderer prefab = AssetDatabase.LoadAssetAtPath<SpriteRenderer>(path);
            Assert.IsTrue(prefab != null, $"There is no prefab at {path}.");

            return prefab;
        }

        // The rows of the array go from the North, like in a level file,
        // so the test map looks the same as the picture in the code.
        private static GridData CreateGrid(int[,] rows)
        {
            int height = rows.GetLength(0);
            int width = rows.GetLength(1);
            GridCell[,] cells = new GridCell[width, height];

            for (int row = 0; row < height; row++)
            {
                for (int x = 0; x < width; x++)
                    cells[x, height - 1 - row] = new GridCell(rows[row, x]);
            }

            return new GridData(cells);
        }

        private void SetField(string name, Action<SerializedProperty> change)
        {
            SerializedObject serializedView = new SerializedObject(_view);
            change(serializedView.FindProperty(name));
            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }

        private List<Transform> GetWalls()
        {
            return _view.transform.Cast<Transform>().ToList();
        }

        private static void AssertWall(List<Transform> walls, Vector2 center, Vector2 size)
        {
            bool found = walls.Any(wall =>
                Vector2.Distance(wall.localPosition, center) < Tolerance
                && Vector2.Distance(wall.localScale, size) < Tolerance);

            Assert.IsTrue(found, $"There is no wall at {center} with the size {size}.");
        }
    }
}
