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
    /// Which walls exist is tested in GridDataTests, the runs and posts in GridWallRunsLayoutTests.
    /// Here we check that the view puts them on the scene with the right size.
    /// Showing a second level is not tested: Unity allows Destroy only in Play Mode.
    /// </summary>
    [TestFixture]
    public class GridWallsViewTests
    {
        private const string WallPrefabPath = "Assets/Crimedoku/Prefabs/GridWall.prefab";
        private const string PostPrefabPath = "Assets/Crimedoku/Prefabs/GridWallPost.prefab";
        private const string ShadowPrefabPath = "Assets/Crimedoku/Prefabs/ObjectShadow.prefab";
        private const string CellPrefabPath = "Assets/Crimedoku/Prefabs/GridCell.prefab";
        private const float Thickness = 0.1f;
        private const float PostSize = 0.2f;
        private static readonly Vector2 ShadowOffset = new Vector2(0.04f, -0.04f);
        private const float Tolerance = 0.0001f;
        private const float AngleTolerance = 0.01f;

        private SpriteRenderer _wallPrefab;
        private SpriteRenderer _postPrefab;
        private SpriteRenderer _shadowPrefab;
        private GridWallsView _view;

        [SetUp]
        public void SetUp()
        {
            _wallPrefab = LoadPrefab(WallPrefabPath);
            _postPrefab = LoadPrefab(PostPrefabPath);
            _shadowPrefab = LoadPrefab(ShadowPrefabPath);

            _view = new GameObject("GridWallsView").AddComponent<GridWallsView>();

            // The fields are private, so we fill them like the Inspector does.
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_wallPrefab").objectReferenceValue = _wallPrefab;
            serializedView.FindProperty("_postPrefab").objectReferenceValue = _postPrefab;
            serializedView.FindProperty("_shadowPrefab").objectReferenceValue = _shadowPrefab;
            serializedView.FindProperty("_wallThickness").floatValue = Thickness;
            serializedView.FindProperty("_postSize").floatValue = PostSize;
            serializedView.FindProperty("_shadowOffset").vector2Value = ShadowOffset;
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
        public void Show_Grid_MakesSpritesForEveryRunPostAndShadow()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 2, 2 },
                { 1, 2, 2 }
            });
            IReadOnlyList<GridWall> walls = grid.GetWalls();

            // Act
            _view.Show(grid);

            // Assert
            Assert.AreEqual(GridWallRunsLayout.CalculateRuns(walls).Count, GetWalls().Count);
            Assert.AreEqual(GridWallRunsLayout.CalculatePosts(walls).Count, GetPosts().Count);
            Assert.AreEqual(GetWalls().Count, GetShadows().Count);
        }

        // One room of three cells: the North wall is one tiled sprite three cells long
        // and as thick as the wall. The same scale on X and Y: the picture is not stretched.
        [Test]
        public void Show_LongWall_IsOneTiledSpriteAsLongAsItsRun()
        {
            // Act
            _view.Show(CreateGrid(new[,] { { 1, 1, 1 } }));

            // Assert
            SpriteRenderer north = GetWalls().Single(wall => Vector2.Distance(wall.transform.localPosition, new Vector2(1f, 0.5f)) < Tolerance);
            Vector3 scale = north.transform.localScale;

            Assert.AreEqual(SpriteDrawMode.Tiled, north.drawMode);
            Assert.AreEqual(scale.x, scale.y, Tolerance);
            Assert.AreEqual(3f, north.size.x * scale.x, Tolerance);
            Assert.AreEqual(Thickness, north.size.y * scale.y, Tolerance);
            Assert.AreEqual(0f, north.transform.localEulerAngles.z, AngleTolerance);
        }

        // A vertical wall is the same picture turned by 90 degrees.
        [Test]
        public void Show_VerticalWall_IsTurned()
        {
            // Act
            _view.Show(CreateGrid(new[,] { { 1 } }));

            // Assert
            SpriteRenderer east = GetWalls().Single(wall => Vector2.Distance(wall.transform.localPosition, new Vector2(0.5f, 0f)) < Tolerance);
            Assert.AreEqual(90f, east.transform.localEulerAngles.z, AngleTolerance);
            Assert.AreEqual(1f, east.size.x * east.transform.localScale.x, Tolerance);
        }

        [Test]
        public void Show_OneCell_PostOnEveryCornerWithPostSize()
        {
            // Act
            _view.Show(CreateGrid(new[,] { { 1 } }));

            // Assert
            List<SpriteRenderer> posts = GetPosts();
            Assert.AreEqual(4, posts.Count);

            foreach (Vector2 corner in new[] { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f) })
                Assert.IsTrue(posts.Any(post => Vector2.Distance(post.transform.localPosition, corner) < Tolerance), $"No post at {corner}.");

            SpriteRenderer anyPost = posts[0];
            Assert.AreEqual(PostSize, anyPost.sprite.bounds.size.x * anyPost.transform.localScale.x, Tolerance);
        }

        // The shadow is moved to the right and down and goes under the posts at both ends.
        [Test]
        public void Show_Shadow_IsMovedAndCoversPosts()
        {
            // Act
            _view.Show(CreateGrid(new[,] { { 1, 1, 1 } }));

            // Assert
            Vector2 expectedCenter = new Vector2(1f, 0.5f) + ShadowOffset;
            SpriteRenderer shadow = GetShadows().Single(s => Vector2.Distance(s.transform.localPosition, expectedCenter) < Tolerance);

            Assert.AreEqual(SpriteDrawMode.Sliced, shadow.drawMode);
            Assert.AreEqual(3f + PostSize, shadow.size.x, Tolerance);
            Assert.Greater(shadow.size.y, Thickness);
        }

        [Test]
        public void Show_MovedView_WallsMoveWithIt()
        {
            // Arrange
            _view.transform.position = new Vector3(10f, 20f);

            // Act
            _view.Show(CreateGrid(new[,] { { 1 } }));

            // Assert
            Assert.IsTrue(GetWalls().Any(wall => wall.transform.position == new Vector3(10f, 20.5f)));
        }

        [Test]
        public void Show_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _view.Show(null));
        }

        [TestCase("_wallPrefab", "Wall Prefab")]
        [TestCase("_postPrefab", "Post Prefab")]
        [TestCase("_shadowPrefab", "Shadow Prefab")]
        public void Show_NoPrefab_ThrowsClearMessage(string field, string expectedText)
        {
            // Arrange
            SetField(field, property => property.objectReferenceValue = null);

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(CreateGrid(new[,] { { 1 } })));

            // Assert
            StringAssert.Contains(expectedText, exception.Message);
        }

        [TestCase("_wallThickness", "Wall Thickness")]
        [TestCase("_postSize", "Post Size")]
        public void Show_ZeroSize_ThrowsClearMessage(string field, string expectedText)
        {
            // Arrange
            SetField(field, property => property.floatValue = 0f);

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(CreateGrid(new[,] { { 1 } })));

            // Assert
            StringAssert.Contains(expectedText, exception.Message);
        }

        // The order of layers is set by hand in prefabs, so it is easy to break.
        // A bigger layer value is drawn later, so on top.
        [Test]
        public void WallPrefab_IsDrawnAboveFloor()
        {
            // Arrange
            SpriteRenderer floor = LoadPrefab(CellPrefabPath);

            // Act
            int wallLayer = SortingLayer.GetLayerValueFromID(_wallPrefab.sortingLayerID);
            int floorLayer = SortingLayer.GetLayerValueFromID(floor.sortingLayerID);

            // Assert
            Assert.Greater(wallLayer, floorLayer);
        }

        // The posts hide the joints of the runs, so they must be above the walls.
        [Test]
        public void PostPrefab_IsDrawnAboveWalls()
        {
            Assert.AreEqual(_wallPrefab.sortingLayerID, _postPrefab.sortingLayerID);
            Assert.Greater(_postPrefab.sortingOrder, _wallPrefab.sortingOrder);
        }

        // A tiled sprite repeats correctly only with the mesh type Full Rect,
        // with Tight Unity draws it with holes and a warning.
        [Test]
        public void WallPicture_HasFullRectMesh()
        {
            // Arrange
            string path = AssetDatabase.GetAssetPath(_wallPrefab.sprite);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureImporterSettings settings = new TextureImporterSettings();

            // Act
            importer.ReadTextureSettings(settings);

            // Assert
            Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType);
        }

        private static SpriteRenderer LoadPrefab(string path)
        {
            SpriteRenderer prefab = AssetDatabase.LoadAssetAtPath<SpriteRenderer>(path);
            Assert.IsTrue(prefab != null, $"There is no prefab at {path}.");
            Assert.IsTrue(prefab.sprite != null, $"The prefab at {path} has no sprite.");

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

        // Walls, posts and shadows are told apart by their pictures.
        private List<SpriteRenderer> GetWalls() => GetChildrenWith(_wallPrefab.sprite);

        private List<SpriteRenderer> GetPosts() => GetChildrenWith(_postPrefab.sprite);

        private List<SpriteRenderer> GetShadows() => GetChildrenWith(_shadowPrefab.sprite);

        private List<SpriteRenderer> GetChildrenWith(Sprite sprite)
        {
            return _view.GetComponentsInChildren<SpriteRenderer>()
                .Where(child => child.sprite == sprite)
                .ToList();
        }
    }
}
