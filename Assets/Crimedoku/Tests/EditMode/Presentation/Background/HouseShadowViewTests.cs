using System;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Presentation.Background;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Background
{
    /// <summary>
    /// Tests for HouseShadowView with the real prefabs of the game.
    /// The rectangle is tested in HouseShadowLayoutTests; here we check that the view puts
    /// one soft shadow of that size on the scene, with the soft edge it was asked for,
    /// and that the shadow lies between the background and the floor.
    /// Showing a second level is not tested: Unity allows Destroy only in Play Mode.
    /// </summary>
    [TestFixture]
    public class HouseShadowViewTests
    {
        private const string ShadowPrefabPath = "Assets/Crimedoku/Prefabs/HouseShadow.prefab";
        private const string BackgroundPrefabPath = "Assets/Crimedoku/Prefabs/Background.prefab";
        private const string CellPrefabPath = "Assets/Crimedoku/Prefabs/GridCell.prefab";

        private const float Spread = 0.3f;
        private const float SoftEdge = 0.5f;
        private static readonly Vector2 Offset = new Vector2(0.1f, -0.2f);
        private const float Tolerance = 0.0001f;

        private SpriteRenderer _prefab;
        private HouseShadowView _view;

        [SetUp]
        public void SetUp()
        {
            _prefab = LoadPrefab(ShadowPrefabPath);

            _view = new GameObject("HouseShadowView").AddComponent<HouseShadowView>();

            // The fields are private, so we fill them like the Inspector does.
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_shadowPrefab").objectReferenceValue = _prefab;
            serializedView.FindProperty("_offset").vector2Value = Offset;
            serializedView.FindProperty("_spread").floatValue = Spread;
            serializedView.FindProperty("_softEdge").floatValue = SoftEdge;
            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The shadow is a child, it goes too.
            UnityEngine.Object.DestroyImmediate(_view.gameObject);
        }

        // On the screen the shadow is exactly the rectangle of HouseShadowLayout.
        [Test]
        public void Show_OneShadowOfLayoutSize()
        {
            // Arrange
            GridData grid = CreateGrid(4, 3);
            Rect expected = HouseShadowLayout.Calculate(grid, Offset, Spread);

            // Act
            _view.Show(grid);

            // Assert
            SpriteRenderer shadow = _view.GetComponentsInChildren<SpriteRenderer>().Single();
            Vector3 scale = shadow.transform.localScale;

            Assert.AreEqual(SpriteDrawMode.Sliced, shadow.drawMode);
            Assert.AreEqual(expected.center.x, shadow.transform.localPosition.x, Tolerance);
            Assert.AreEqual(expected.center.y, shadow.transform.localPosition.y, Tolerance);
            Assert.AreEqual(expected.width, shadow.size.x * scale.x, Tolerance);
            Assert.AreEqual(expected.height, shadow.size.y * scale.y, Tolerance);
        }

        // The soft edge of the 9-slice picture becomes as wide as asked, the same on both axes.
        [Test]
        public void Show_SoftEdgeHasAskedWidth()
        {
            // Act
            _view.Show(CreateGrid(4, 3));

            // Assert
            SpriteRenderer shadow = _view.GetComponentsInChildren<SpriteRenderer>().Single();
            Vector3 scale = shadow.transform.localScale;
            float edge = shadow.sprite.border.x / shadow.sprite.pixelsPerUnit * scale.x;

            Assert.AreEqual(scale.x, scale.y, Tolerance);
            Assert.AreEqual(SoftEdge, edge, Tolerance);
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
            SetField("_shadowPrefab", property => property.objectReferenceValue = null);

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(CreateGrid(2, 2)));

            // Assert
            StringAssert.Contains("Shadow Prefab", exception.Message);
        }

        [Test]
        public void Show_ZeroSoftEdge_ThrowsClearMessage()
        {
            // Arrange
            SetField("_softEdge", property => property.floatValue = 0f);

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(CreateGrid(2, 2)));

            // Assert
            StringAssert.Contains("Soft Edge", exception.Message);
        }

        // Background < shadow < floor: the shadow lies on the background, and the floor covers
        // its middle. The order is set by hand in several prefabs, so it is easy to break.
        [Test]
        public void ShadowPrefab_IsBetweenPavingAndFloor()
        {
            long shadow = GetDrawOrder(_prefab);

            Assert.Greater(shadow, GetDrawOrder(LoadPrefab(BackgroundPrefabPath)));
            Assert.Less(shadow, GetDrawOrder(LoadPrefab(CellPrefabPath)));
        }

        [Test]
        public void ShadowPrefab_HasNineSliceSprite()
        {
            Assert.IsTrue(_prefab.sprite != null, "The shadow prefab has no picture.");
            Assert.AreNotEqual(Vector4.zero, _prefab.sprite.border, "The shadow picture has no 9-slice border.");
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

            return prefab;
        }

        private static GridData CreateGrid(int width, int height)
        {
            GridCell[,] cells = new GridCell[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                    cells[x, y] = new GridCell(1);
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
