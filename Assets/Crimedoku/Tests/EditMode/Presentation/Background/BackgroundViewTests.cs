using System;
using System.Linq;
using Crimedoku.Presentation.Background;
using Crimedoku.Presentation.Grid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Background
{
    /// <summary>
    /// Tests for BackgroundView with the real prefabs of the game.
    /// The numbers are tested in BackgroundLayoutTests; here we check that the view
    /// puts one tiled background on the scene where the camera looks.
    /// Showing a second level is not tested: Unity allows Destroy only in Play Mode.
    /// </summary>
    [TestFixture]
    public class BackgroundViewTests
    {
        private const string BackgroundPrefabPath = "Assets/Crimedoku/Prefabs/Background.prefab";
        private const string CellPrefabPath = "Assets/Crimedoku/Prefabs/GridCell.prefab";
        private const float Tolerance = 0.0001f;

        private SpriteRenderer _prefab;
        private BackgroundView _view;

        [SetUp]
        public void SetUp()
        {
            _prefab = LoadPrefab(BackgroundPrefabPath);

            _view = new GameObject("BackgroundView").AddComponent<BackgroundView>();

            // The field is private, so we fill it like the Inspector does.
            SetPrefab(_prefab);
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The background is a child, it goes too.
            UnityEngine.Object.DestroyImmediate(_view.gameObject);
        }

        [Test]
        public void Show_MakesOneTiledBackground()
        {
            // Act
            _view.Show(new GridCameraLayout(new Vector2(2f, 3f), 6f), 0.5f);

            // Assert
            SpriteRenderer[] renderers = _view.GetComponentsInChildren<SpriteRenderer>();
            Assert.AreEqual(1, renderers.Length);
            Assert.AreEqual(SpriteDrawMode.Tiled, renderers[0].drawMode);
        }

        // The size and the center are the same as BackgroundLayout gives.
        [Test]
        public void Show_UsesSizeAndCenterOfLayout()
        {
            // Arrange
            GridCameraLayout camera = new GridCameraLayout(new Vector2(2f, 3f), 6f);
            BackgroundLayoutResult expected = BackgroundLayout.Calculate(camera, 0.5f, _prefab.sprite.bounds.size);

            // Act
            _view.Show(camera, 0.5f);

            // Assert
            SpriteRenderer background = _view.GetComponentsInChildren<SpriteRenderer>().Single();
            Assert.AreEqual(expected.Size.x, background.size.x, Tolerance);
            Assert.AreEqual(expected.Size.y, background.size.y, Tolerance);
            Assert.AreEqual(expected.Center.x, background.transform.position.x, Tolerance);
            Assert.AreEqual(expected.Center.y, background.transform.position.y, Tolerance);
        }

        // The background follows the camera: if the view object was moved on the scene by
        // mistake, the background must still be where the camera looks.
        [Test]
        public void Show_MovedView_BackgroundStaysUnderCamera()
        {
            // Arrange
            _view.transform.position = new Vector3(10f, 20f, 0f);
            GridCameraLayout camera = new GridCameraLayout(new Vector2(2f, 3f), 6f);

            // Act
            _view.Show(camera, 0.5f);

            // Assert
            SpriteRenderer background = _view.GetComponentsInChildren<SpriteRenderer>().Single();
            Assert.AreEqual(2f, background.transform.position.x, Tolerance);
            Assert.AreEqual(3f, background.transform.position.y, Tolerance);
        }

        [Test]
        public void Show_NoPrefab_ThrowsClearMessage()
        {
            // Arrange
            SetPrefab(null);

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(new GridCameraLayout(Vector2.zero, 5f), 1f));

            // Assert
            StringAssert.Contains("Background Prefab", exception.Message);
        }

        // The order of layers is set by hand in prefabs, so it is easy to break.
        // A smaller layer value is drawn earlier, so under the others.
        [Test]
        public void BackgroundPrefab_IsDrawnUnderFloor()
        {
            // Arrange
            SpriteRenderer floor = LoadPrefab(CellPrefabPath);

            // Act
            int backgroundLayer = SortingLayer.GetLayerValueFromID(_prefab.sortingLayerID);
            int floorLayer = SortingLayer.GetLayerValueFromID(floor.sortingLayerID);

            // Assert
            Assert.Less(backgroundLayer, floorLayer);
        }

        // A tiled sprite repeats correctly only with the mesh type Full Rect.
        [Test]
        public void BackgroundPicture_HasFullRectMesh()
        {
            // Arrange
            string path = AssetDatabase.GetAssetPath(_prefab.sprite);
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

        private void SetPrefab(SpriteRenderer prefab)
        {
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_backgroundPrefab").objectReferenceValue = prefab;
            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
