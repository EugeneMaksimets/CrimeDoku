using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;
using Crimedoku.Presentation.Floors;
using Crimedoku.Presentation.Grid;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.Grid
{
    /// <summary>
    /// Tests for GridLinesView with the real prefabs of the game.
    /// Where the lines are is tested in GridLinesLayoutTests. Here we check that the view
    /// puts them on the scene with the right size, that every room gets the line
    /// of its floor tone, and that the prefabs are drawn over the floor and under the objects.
    /// The floor catalog is made in memory, so the tests do not depend on the real floors.
    /// Showing a second level is not tested: Unity allows Destroy only in Play Mode.
    /// </summary>
    [TestFixture]
    public class GridLinesViewTests
    {
        private const string LightLinePrefabPath = "Assets/Crimedoku/Prefabs/GridLineLight.prefab";
        private const string DarkLinePrefabPath = "Assets/Crimedoku/Prefabs/GridLineDark.prefab";
        private const string GoldLinePrefabPath = "Assets/Crimedoku/Prefabs/GridLineGold.prefab";
        private const string DotPrefabPath = "Assets/Crimedoku/Prefabs/GridLineDot.prefab";
        private const string CellPrefabPath = "Assets/Crimedoku/Prefabs/GridCell.prefab";
        private const string ShadowPrefabPath = "Assets/Crimedoku/Prefabs/ObjectShadow.prefab";

        private const float LineWidth = 0.02f;
        private const float DotSize = 0.08f;
        private const float Tolerance = 0.0001f;

        // Things made by a test. Not the real assets: we must never destroy those.
        private readonly List<Object> _created = new List<Object>();

        private GridLinesView _view;

        // "oak" is dark and the default floor, "marble" is light, "checker" is mixed.
        private FloorCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _view = new GameObject("GridLinesView").AddComponent<GridLinesView>();
            _created.Add(_view.gameObject);

            // The fields are private, so we fill them like the Inspector does.
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_lightLinePrefab").objectReferenceValue = LoadPrefab(LightLinePrefabPath);
            serializedView.FindProperty("_darkLinePrefab").objectReferenceValue = LoadPrefab(DarkLinePrefabPath);
            serializedView.FindProperty("_goldLinePrefab").objectReferenceValue = LoadPrefab(GoldLinePrefabPath);
            serializedView.FindProperty("_dotPrefab").objectReferenceValue = LoadPrefab(DotPrefabPath);
            serializedView.FindProperty("_lineWidth").floatValue = LineWidth;
            serializedView.FindProperty("_dotSize").floatValue = DotSize;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            _catalog = CreateCatalog("oak", ("oak", FloorTone.Dark), ("marble", FloorTone.Light), ("checker", FloorTone.Mixed));
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The lines are children, they go too.
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        [Test]
        public void Show_Level_OneSpriteForEachLineAndDot()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(2, (2, 0), (2, 1), (2, 2))
                .WithBackgroundRoom(1)
                .Build();

            // Act
            _view.Show(level, _catalog);

            // Assert
            int expected = GridLinesLayout.CalculateLines(level.Grid).Count
                + GridLinesLayout.CalculateDots(level.Grid).Count;
            Assert.AreEqual(expected, GetChildren().Count);
        }

        // A 2 x 2 room: the vertical line between the bottom cells is at (0.5, 0),
        // the horizontal one between the left cells is at (0, 0.5), the dot is in the middle.
        [Test]
        public void Show_Room2x2_LinesAndDotHaveRightPlaceAndSize()
        {
            // Act
            _view.Show(new LevelBuilder(2, 2).WithBackgroundRoom(1).Build(), _catalog);

            // Assert
            List<Transform> children = GetChildren();
            AssertChild(children, new Vector2(0.5f, 0f), new Vector2(LineWidth, 1f));
            AssertChild(children, new Vector2(0f, 0.5f), new Vector2(1f, LineWidth));
            AssertChild(children, new Vector2(0.5f, 0.5f), new Vector2(DotSize, DotSize));
        }

        // Room 1 has the dark oak, room 2 the light marble.
        [Test]
        public void Show_DarkAndLightFloor_EachRoomGetsLineOfItsTone()
        {
            // Arrange
            LevelData level = new LevelBuilder(4, 1)
                .WithRoom(1, (0, 0), (1, 0))
                .WithRoom(2, (2, 0), (3, 0))
                .WithRoomInfos(new RoomInfo(1, "room.hall", "oak"), new RoomInfo(2, "room.bath", "marble"))
                .Build();

            // Act
            _view.Show(level, _catalog);

            // Assert
            Assert.AreEqual(LoadPrefab(LightLinePrefabPath).color, GetRendererAt(new Vector2(0.5f, 0f)).color);
            Assert.AreEqual(LoadPrefab(DarkLinePrefabPath).color, GetRendererAt(new Vector2(2.5f, 0f)).color);
        }

        // On a checkerboard a dark line disappears on the black squares and a light line
        // on the cream ones, so a mixed floor gets the gold line.
        [Test]
        public void Show_MixedFloor_GetsGoldLine()
        {
            // Arrange
            LevelData level = new LevelBuilder(2, 1)
                .WithBackgroundRoom(1)
                .WithRoomInfos(new RoomInfo(1, "room.kitchen", "checker"))
                .Build();

            // Act
            _view.Show(level, _catalog);

            // Assert
            Assert.AreEqual(LoadPrefab(GoldLinePrefabPath).color, GetRendererAt(new Vector2(0.5f, 0f)).color);
        }

        // A room without its own floor shows the default floor, so it gets the tone of that floor.
        [Test]
        public void Show_RoomWithoutFloor_GetsLineOfDefaultFloor()
        {
            // Arrange
            FloorCatalog lightDefault = CreateCatalog("marble", ("oak", FloorTone.Dark), ("marble", FloorTone.Light));
            LevelData level = new LevelBuilder(2, 1).WithBackgroundRoom(1).Build();

            // Act
            _view.Show(level, lightDefault);

            // Assert
            Assert.AreEqual(LoadPrefab(DarkLinePrefabPath).color, GetRendererAt(new Vector2(0.5f, 0f)).color);
        }

        [Test]
        public void Show_MovedView_LinesMoveWithIt()
        {
            // Arrange
            _view.transform.position = new Vector3(10f, 20f);

            // Act
            _view.Show(new LevelBuilder(2, 1).WithBackgroundRoom(1).Build(), _catalog);

            // Assert
            Assert.AreEqual(new Vector3(10.5f, 20f), GetChildren().Single().position);
        }

        [Test]
        public void Show_Null_Throws()
        {
            LevelData level = new LevelBuilder(2, 1).WithBackgroundRoom(1).Build();

            Assert.Throws<ArgumentNullException>(() => _view.Show(null, _catalog));
            Assert.Throws<ArgumentNullException>(() => _view.Show(level, null));
        }

        [TestCase("_lightLinePrefab", "Light Line Prefab")]
        [TestCase("_darkLinePrefab", "Dark Line Prefab")]
        [TestCase("_goldLinePrefab", "Gold Line Prefab")]
        [TestCase("_dotPrefab", "Dot Prefab")]
        public void Show_NoPrefab_ThrowsClearMessage(string field, string message)
        {
            // Arrange
            SetField(field, property => property.objectReferenceValue = null);

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(new LevelBuilder(2, 1).WithBackgroundRoom(1).Build(), _catalog));

            // Assert
            StringAssert.Contains(message, exception.Message);
        }

        [TestCase("_lineWidth", "Line Width")]
        [TestCase("_dotSize", "Dot Size")]
        public void Show_ZeroSize_ThrowsClearMessage(string field, string message)
        {
            // Arrange
            SetField(field, property => property.floatValue = 0f);

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(new LevelBuilder(2, 1).WithBackgroundRoom(1).Build(), _catalog));

            // Assert
            StringAssert.Contains(message, exception.Message);
        }

        // The grid must be over the floor but under the shadows and the objects.
        // The order is set by hand in several prefabs, so it is easy to break.
        [TestCase(LightLinePrefabPath)]
        [TestCase(DarkLinePrefabPath)]
        [TestCase(GoldLinePrefabPath)]
        [TestCase(DotPrefabPath)]
        public void Prefab_IsDrawnOverFloorAndUnderShadows(string path)
        {
            // Arrange
            SpriteRenderer grid = LoadPrefab(path);
            SpriteRenderer floor = LoadPrefab(CellPrefabPath);
            SpriteRenderer shadow = LoadPrefab(ShadowPrefabPath);

            // Assert
            Assert.Greater(GetDrawOrder(grid), GetDrawOrder(floor));
            Assert.Less(GetDrawOrder(grid), GetDrawOrder(shadow));
        }

        // The dot covers the place where two lines cross, so it is drawn after the lines.
        [TestCase(LightLinePrefabPath)]
        [TestCase(DarkLinePrefabPath)]
        [TestCase(GoldLinePrefabPath)]
        public void DotPrefab_IsDrawnOverLines(string linePath)
        {
            Assert.Greater(GetDrawOrder(LoadPrefab(DotPrefabPath)), GetDrawOrder(LoadPrefab(linePath)));
        }

        // The two prefabs can be swapped by mistake in the Inspector or in the files.
        [Test]
        public void LinePrefabs_DarkLineIsDarkerThanLightLine()
        {
            float light = LoadPrefab(LightLinePrefabPath).color.grayscale;
            float dark = LoadPrefab(DarkLinePrefabPath).color.grayscale;

            Assert.Less(dark, light);
        }

        // The gold line must be seen on the black and on the cream squares,
        // so its brightness is between the dark and the light line.
        [Test]
        public void LinePrefabs_GoldLineIsBetweenDarkAndLight()
        {
            float light = LoadPrefab(LightLinePrefabPath).color.grayscale;
            float dark = LoadPrefab(DarkLinePrefabPath).color.grayscale;
            float gold = LoadPrefab(GoldLinePrefabPath).color.grayscale;

            Assert.Greater(gold, dark);
            Assert.Less(gold, light);
        }

        // The scale is the size in units only if the sprite is 1 unit.
        [TestCase(LightLinePrefabPath)]
        [TestCase(DarkLinePrefabPath)]
        [TestCase(GoldLinePrefabPath)]
        [TestCase(DotPrefabPath)]
        public void Prefab_SpriteIsOneUnit(string path)
        {
            Vector2 size = LoadPrefab(path).sprite.bounds.size;

            Assert.AreEqual(1f, size.x, Tolerance);
            Assert.AreEqual(1f, size.y, Tolerance);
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

        // The fields are private, so we fill them like the Inspector does.
        private FloorCatalog CreateCatalog(string defaultId, params (string id, FloorTone tone)[] entries)
        {
            FloorCatalog catalog = ScriptableObject.CreateInstance<FloorCatalog>();
            _created.Add(catalog);

            SerializedObject serializedCatalog = new SerializedObject(catalog);
            serializedCatalog.FindProperty("_defaultFloorId").stringValue = defaultId;

            SerializedProperty list = serializedCatalog.FindProperty("_entries");
            list.arraySize = entries.Length;

            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_id").stringValue = entries[i].id;
                entry.FindPropertyRelative("_sprite").objectReferenceValue = CreateSprite(entries[i].id);
                entry.FindPropertyRelative("_tone").enumValueIndex = (int)entries[i].tone;
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        // A catalog skips an entry without a sprite, so every test floor needs one.
        private Sprite CreateSprite(string spriteName)
        {
            Texture2D texture = new Texture2D(1, 1);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            sprite.name = spriteName;

            _created.Add(sprite);
            _created.Add(texture);
            return sprite;
        }

        private void SetField(string name, Action<SerializedProperty> change)
        {
            SerializedObject serializedView = new SerializedObject(_view);
            change(serializedView.FindProperty(name));
            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }

        private List<Transform> GetChildren()
        {
            return _view.transform.Cast<Transform>().ToList();
        }

        private SpriteRenderer GetRendererAt(Vector2 center)
        {
            return GetChildren()
                .Single(child => Vector2.Distance(child.localPosition, center) < Tolerance)
                .GetComponent<SpriteRenderer>();
        }

        private static void AssertChild(List<Transform> children, Vector2 center, Vector2 size)
        {
            bool found = children.Any(child =>
                Vector2.Distance(child.localPosition, center) < Tolerance
                && Vector2.Distance(child.localScale, size) < Tolerance);

            Assert.IsTrue(found, $"There is no sprite at {center} with the size {size}.");
        }
    }
}
