using System;
using System.Linq;
using Crimedoku.Domain.Level;
using Crimedoku.Presentation.Lighting;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.Lighting
{
    /// <summary>
    /// Tests for RoomLightsView with the real prefab of the game, so they also find
    /// a prefab that is not a point light or does not light some sorting layer.
    /// Showing a second level is not tested here: the view removes the old lamps
    /// with Destroy, and Unity allows Destroy only in Play Mode.
    /// </summary>
    [TestFixture]
    public class RoomLightsViewTests
    {
        private const string PrefabPath = "Assets/Crimedoku/Prefabs/RoomLight.prefab";

        // Float numbers are not exact, so we compare them with a small allowed difference.
        private const float Tolerance = 0.0001f;

        private RoomLightsView _view;

        [SetUp]
        public void SetUp()
        {
            _view = new GameObject("RoomLightsView").AddComponent<RoomLightsView>();

            // The field is private, so we fill it like the Inspector does.
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_lightPrefab").objectReferenceValue = LoadPrefab();
            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The lamps are children, they go too.
            Object.DestroyImmediate(_view.gameObject);
        }

        [Test]
        public void Show_TwoRooms_LampOfLayoutInEachRoom()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(2)
                .Build();

            // Act
            _view.Show(level.Grid);

            // Assert
            Light2D[] lamps = _view.GetComponentsInChildren<Light2D>();
            RoomLight[] expected = RoomLightLayout.Calculate(level.Grid).ToArray();
            Assert.AreEqual(expected.Length, lamps.Length);

            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i].Center.x, lamps[i].transform.localPosition.x, Tolerance);
                Assert.AreEqual(expected[i].Center.y, lamps[i].transform.localPosition.y, Tolerance);
                Assert.AreEqual(expected[i].Radius, lamps[i].pointLightOuterRadius, Tolerance);
                Assert.Less(lamps[i].pointLightInnerRadius, lamps[i].pointLightOuterRadius);
            }
        }

        [Test]
        public void Show_MovedView_LampsMoveWithIt()
        {
            // Arrange
            _view.transform.position = new Vector3(10, 20);
            LevelData level = new LevelBuilder(3, 1).WithBackgroundRoom(1).Build();

            // Act
            _view.Show(level.Grid);

            // Assert
            Vector3 position = _view.GetComponentsInChildren<Light2D>().Single().transform.position;
            Assert.AreEqual(11f, position.x, Tolerance);
            Assert.AreEqual(20f, position.y, Tolerance);
        }

        [Test]
        public void Prefab_IsPointLight()
        {
            Assert.AreEqual(Light2D.LightType.Point, LoadPrefab().lightType);
        }

        // A sorting layer that the lamp does not light stays dark in the room,
        // for example the walls or, later, the characters.
        [Test]
        public void Prefab_LightsEverySortingLayer()
        {
            Light2D prefab = LoadPrefab();

            foreach (SortingLayer layer in SortingLayer.layers)
                CollectionAssert.Contains(prefab.targetSortingLayers, layer.id, $"The lamp does not light the layer '{layer.name}'.");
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
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_lightPrefab").objectReferenceValue = null;
            serializedView.ApplyModifiedPropertiesWithoutUndo();
            LevelData level = new LevelBuilder(3, 3).WithBackgroundRoom(1).Build();

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(level.Grid));

            // Assert
            StringAssert.Contains("Light Prefab", exception.Message);
        }

        private static Light2D LoadPrefab()
        {
            Light2D prefab = AssetDatabase.LoadAssetAtPath<Light2D>(PrefabPath);
            Assert.IsTrue(prefab != null, $"There is no Light2D at {PrefabPath}.");
            return prefab;
        }
    }
}
