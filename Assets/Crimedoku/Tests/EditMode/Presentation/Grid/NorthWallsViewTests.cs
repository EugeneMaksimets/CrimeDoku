using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Presentation.Grid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Grid
{
    /// <summary>
    /// Tests for NorthWallsView with the real prefabs and pictures of the game.
    /// Where the strips and the decorations go is tested in NorthWallLayoutTests.
    /// Here we check that the view puts them on the scene with the right size,
    /// and that they are drawn between the floor and the objects.
    /// Showing a second level is not tested: Unity allows Destroy only in Play Mode.
    /// </summary>
    [TestFixture]
    public class NorthWallsViewTests
    {
        private const string FacePrefabPath = "Assets/Crimedoku/Prefabs/NorthWallFace.prefab";
        private const string DecorPrefabPath = "Assets/Crimedoku/Prefabs/NorthWallDecor.prefab";
        private const string CellPrefabPath = "Assets/Crimedoku/Prefabs/GridCell.prefab";
        private const string ObjectPrefabPath = "Assets/Crimedoku/Prefabs/MapObject.prefab";
        private const string ObjectShadowPrefabPath = "Assets/Crimedoku/Prefabs/ObjectShadow.prefab";
        private const string WallPrefabPath = "Assets/Crimedoku/Prefabs/GridWall.prefab";
        private const string DecorFolder = "Assets/Crimedoku/Sprites/Walls/Decor";

        private static readonly string[] LinePrefabPaths =
        {
            "Assets/Crimedoku/Prefabs/GridLineDark.prefab",
            "Assets/Crimedoku/Prefabs/GridLineLight.prefab",
            "Assets/Crimedoku/Prefabs/GridLineGold.prefab",
            "Assets/Crimedoku/Prefabs/GridLineDot.prefab"
        };

        private const float FaceHeight = 0.3f;
        private const float DecorHeight = 0.2f;
        private const float DecorDrop = 0.15f;
        private const float Tolerance = 0.0001f;

        private static readonly MapObjectType Table = new MapObjectType("table", false);

        private SpriteRenderer _facePrefab;
        private SpriteRenderer _decorPrefab;
        private Sprite[] _decorSprites;
        private NorthWallsView _view;

        [SetUp]
        public void SetUp()
        {
            _facePrefab = LoadPrefab(FacePrefabPath);
            _decorPrefab = LoadPrefab(DecorPrefabPath);
            _decorSprites = LoadDecorSprites();

            _view = new GameObject("NorthWallsView").AddComponent<NorthWallsView>();

            // The fields are private, so we fill them like the Inspector does.
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_facePrefab").objectReferenceValue = _facePrefab;
            serializedView.FindProperty("_decorPrefab").objectReferenceValue = _decorPrefab;
            serializedView.FindProperty("_faceHeight").floatValue = FaceHeight;
            serializedView.FindProperty("_decorHeight").floatValue = DecorHeight;
            serializedView.FindProperty("_decorDrop").floatValue = DecorDrop;

            SerializedProperty sprites = serializedView.FindProperty("_decorSprites");
            sprites.arraySize = _decorSprites.Length;

            for (int i = 0; i < _decorSprites.Length; i++)
                sprites.GetArrayElementAtIndex(i).objectReferenceValue = _decorSprites[i];

            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The sprites are children, they go too.
            UnityEngine.Object.DestroyImmediate(_view.gameObject);
        }

        // One room of three cells: one tiled strip, three cells long, as high as asked,
        // its top on the middle of the North wall. The picture is not stretched.
        [Test]
        public void Show_OneRoom_OneStripUnderTheNorthWall()
        {
            // Act
            _view.Show(CreateGrid(3, 1), new List<MapObject>());

            // Assert
            SpriteRenderer face = GetFaces().Single();
            Vector3 scale = face.transform.localScale;

            Assert.AreEqual(SpriteDrawMode.Tiled, face.drawMode);
            Assert.AreEqual(scale.x, scale.y, Tolerance);
            Assert.AreEqual(3f, face.size.x * scale.x, Tolerance);
            Assert.AreEqual(FaceHeight, face.size.y * scale.y, Tolerance);
            Assert.AreEqual(1f, face.transform.localPosition.x, Tolerance);
            Assert.AreEqual(0.5f - FaceHeight * 0.5f, face.transform.localPosition.y, Tolerance);
        }

        // A room of four cells: decorations in the cells 1 and 3, the first two pictures in order.
        [Test]
        public void Show_Decorations_InLayoutCellsOneAfterAnother()
        {
            // Act
            _view.Show(CreateGrid(4, 1), new List<MapObject>());

            // Assert
            List<SpriteRenderer> decorations = GetDecorations();

            Assert.AreEqual(2, decorations.Count);
            Assert.AreEqual(_decorSprites[0], decorations[0].sprite);
            Assert.AreEqual(_decorSprites[1], decorations[1].sprite);
            Assert.AreEqual(1f, decorations[0].transform.localPosition.x, Tolerance);
            Assert.AreEqual(3f, decorations[1].transform.localPosition.x, Tolerance);
            Assert.AreEqual(0.5f - DecorDrop, decorations[0].transform.localPosition.y, Tolerance);
        }

        // More decorated cells than pictures: the pictures start again from the first one.
        [Test]
        public void Show_MoreCellsThanPictures_StartsAgain()
        {
            // Arrange: every room is one column, so every room gets one decoration.
            int width = _decorSprites.Length + 1;

            // Act
            _view.Show(CreateGrid(width, 1, eachColumnOwnRoom: true), new List<MapObject>());

            // Assert
            List<SpriteRenderer> decorations = GetDecorations();

            Assert.AreEqual(width, decorations.Count);
            Assert.AreEqual(_decorSprites[0], decorations.Last().sprite);
        }

        // All decorations get one scale: the tallest is as high as asked, the others keep
        // their size next to it.
        [Test]
        public void Show_Decorations_TallestHasDecorHeight()
        {
            // Act
            _view.Show(CreateGrid(_decorSprites.Length, 1, eachColumnOwnRoom: true), new List<MapObject>());

            // Assert
            List<SpriteRenderer> decorations = GetDecorations();
            float tallest = decorations.Max(decor => decor.sprite.bounds.size.y * decor.transform.localScale.y);

            Assert.AreEqual(DecorHeight, tallest, Tolerance);
            Assert.IsTrue(decorations.All(decor => Mathf.Abs(decor.transform.localScale.x - decorations[0].transform.localScale.x) < Tolerance));
        }

        [Test]
        public void Show_ObjectUnderDecoration_NoDecoration()
        {
            // Arrange
            List<MapObject> objects = new List<MapObject>
            {
                new MapObject(1, Table, new[] { new GridPosition(1, 0) })
            };

            // Act
            _view.Show(CreateGrid(2, 1), objects);

            // Assert
            Assert.AreEqual(0, GetDecorations().Count);
            Assert.AreEqual(1, GetFaces().Count);
        }

        // A season can have no decorations: then only the strips are drawn, without an error.
        [Test]
        public void Show_NoDecorSprites_OnlyStrips()
        {
            // Arrange
            SetField("_decorSprites", property => property.arraySize = 0);

            // Act
            _view.Show(CreateGrid(4, 1), new List<MapObject>());

            // Assert
            Assert.AreEqual(1, GetFaces().Count);
            Assert.AreEqual(0, GetDecorations().Count);
        }

        [Test]
        public void Show_NullGrid_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _view.Show(null, new List<MapObject>()));
        }

        [Test]
        public void Show_NullObjects_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _view.Show(CreateGrid(1, 1), null));
        }

        [TestCase("_facePrefab", "Face Prefab")]
        [TestCase("_decorPrefab", "Decor Prefab")]
        public void Show_NoPrefab_ThrowsClearMessage(string field, string expectedText)
        {
            // Arrange
            SetField(field, property => property.objectReferenceValue = null);

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(CreateGrid(1, 1), new List<MapObject>()));

            // Assert
            StringAssert.Contains(expectedText, exception.Message);
        }

        [Test]
        public void Show_EmptyDecorSlot_ThrowsClearMessage()
        {
            // Arrange
            SetField("_decorSprites", property => property.GetArrayElementAtIndex(0).objectReferenceValue = null);

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(CreateGrid(1, 1), new List<MapObject>()));

            // Assert
            StringAssert.Contains("Decor Sprites", exception.Message);
        }

        [Test]
        public void Show_ZeroDecorHeight_ThrowsClearMessage()
        {
            // Arrange
            SetField("_decorHeight", property => property.floatValue = 0f);

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(CreateGrid(1, 1), new List<MapObject>()));

            // Assert
            StringAssert.Contains("Decor Height", exception.Message);
        }

        // Floor and grid lines < strip < decorations < object shadows and objects < top of the wall.
        // The people stand in front of the wall, and the top of the wall covers the upper edge
        // of the strip. The order is set by hand in several prefabs, so it is easy to break.
        [Test]
        public void Prefabs_AreBetweenFloorAndObjects()
        {
            long face = GetDrawOrder(_facePrefab);
            long decor = GetDrawOrder(_decorPrefab);

            Assert.Greater(face, GetDrawOrder(LoadPrefab(CellPrefabPath)));

            foreach (string linePath in LinePrefabPaths)
                Assert.Greater(face, GetDrawOrder(LoadPrefab(linePath)), linePath);

            Assert.Greater(decor, face);
            Assert.Less(decor, GetDrawOrder(LoadPrefab(ObjectShadowPrefabPath)));
            Assert.Less(decor, GetDrawOrder(AssetDatabase.LoadAssetAtPath<SpriteRenderer>(ObjectPrefabPath)));
            Assert.Less(decor, GetDrawOrder(LoadPrefab(WallPrefabPath)));
        }

        // A tiled sprite repeats correctly only with the mesh type Full Rect,
        // with Tight Unity draws it with holes and a warning.
        [Test]
        public void FacePicture_HasFullRectMesh()
        {
            // Arrange
            string path = AssetDatabase.GetAssetPath(_facePrefab.sprite);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureImporterSettings settings = new TextureImporterSettings();

            // Act
            importer.ReadTextureSettings(settings);

            // Assert
            Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType);
        }

        private List<SpriteRenderer> GetFaces()
        {
            return GetChildren().Where(child => child.sortingOrder == _facePrefab.sortingOrder).ToList();
        }

        private List<SpriteRenderer> GetDecorations()
        {
            return GetChildren().Where(child => child.sortingOrder == _decorPrefab.sortingOrder).ToList();
        }

        // In the order they were made: the order of the layout.
        private List<SpriteRenderer> GetChildren()
        {
            return _view.GetComponentsInChildren<SpriteRenderer>().ToList();
        }

        // The layer first, then the order inside the layer.
        private static long GetDrawOrder(SpriteRenderer renderer)
        {
            return SortingLayer.GetLayerValueFromID(renderer.sortingLayerID) * 100000L + renderer.sortingOrder;
        }

        private static SpriteRenderer LoadPrefab(string path)
        {
            SpriteRenderer prefab = AssetDatabase.LoadAssetAtPath<SpriteRenderer>(path);
            Assert.IsTrue(prefab != null, $"There is no prefab at {path}.");
            Assert.IsTrue(prefab.sprite != null, $"The prefab at {path} has no sprite.");

            return prefab;
        }

        // Sorted by name, so the order is the same on every computer.
        private static Sprite[] LoadDecorSprites()
        {
            Sprite[] sprites = AssetDatabase.FindAssets("t:Sprite", new[] { DecorFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
                .ToArray();

            Assert.Greater(sprites.Length, 1, $"There are not enough decorations in {DecorFolder}.");
            return sprites;
        }

        // One room, or every column its own room (then every column gets a decoration).
        private static GridData CreateGrid(int width, int height, bool eachColumnOwnRoom = false)
        {
            GridCell[,] cells = new GridCell[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                    cells[x, y] = new GridCell(eachColumnOwnRoom ? x + 1 : 1);
            }

            return new GridData(cells);
        }

        private void SetField(string name, Action<SerializedProperty> change)
        {
            SerializedObject serializedView = new SerializedObject(_view);
            change(serializedView.FindProperty(name));
            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
