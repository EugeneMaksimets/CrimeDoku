using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Level;
using Crimedoku.Presentation.MapObjects;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.MapObjects
{
    /// <summary>
    /// Tests for MapObjectsView with the real prefab of the game, so they also find
    /// a prefab that lost its SpriteRenderer or its sorting layer.
    /// The catalog is made in the test, not the real one: the tests must not
    /// break when an artist changes the pictures of a season.
    /// Showing a second level is not tested here: the view removes the old objects
    /// with Destroy, and Unity allows Destroy only in Play Mode.
    /// </summary>
    [TestFixture]
    public class MapObjectsViewTests
    {
        private const string PrefabPath = "Assets/Crimedoku/Prefabs/MapObject.prefab";
        private const string ShadowPrefabPath = "Assets/Crimedoku/Prefabs/ObjectShadow.prefab";
        private const float WallThickness = 0.15f;
        private const float Tolerance = 0.0001f;

        // A one-cell object stands against a wall: its drawn part goes to the inner edge
        // of the wall, 0.5 - 0.15 / 2 = 0.425 from the center of the cell.
        private const float WallInnerEdge = 0.5f - WallThickness / 2f;

        private readonly List<Object> _created = new List<Object>();

        private MapObjectsView _view;
        private Sprite _placeholder;
        private Sprite _sofa;
        private Sprite _rug;
        private Sprite _smallSofa;
        private Sprite _smallRug;
        private SpriteRenderer _shadowPrefab;
        private ObjectSpriteCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            SpriteRenderer prefab = AssetDatabase.LoadAssetAtPath<SpriteRenderer>(PrefabPath);
            Assert.IsTrue(prefab != null, $"There is no SpriteRenderer at {PrefabPath}.");

            _shadowPrefab = AssetDatabase.LoadAssetAtPath<SpriteRenderer>(ShadowPrefabPath);
            Assert.IsTrue(_shadowPrefab != null, $"There is no SpriteRenderer at {ShadowPrefabPath}.");

            _view = new GameObject("MapObjectsView").AddComponent<MapObjectsView>();
            _placeholder = CreateSprite(1, 1);
            _sofa = CreateSprite(2, 1);
            _rug = CreateSprite(2, 1);
            _smallSofa = CreateSmallSprite();
            _smallRug = CreateSmallSprite();

            // The fields are private, so we fill them like the Inspector does.
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_objectPrefab").objectReferenceValue = prefab;
            serializedView.FindProperty("_placeholderSprite").objectReferenceValue = _placeholder;
            serializedView.FindProperty("_shadowPrefab").objectReferenceValue = _shadowPrefab;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            _catalog = ScriptableObject.CreateInstance<ObjectSpriteCatalog>();
            _created.Add(_catalog);

            SerializedObject serializedCatalog = new SerializedObject(_catalog);
            SerializedProperty looks = serializedCatalog.FindProperty("_looks");
            looks.arraySize = 4;
            FillLook(looks.GetArrayElementAtIndex(0), "green_sofa", _sofa, false);

            // A flat look of the same type and size: a test chooses it with the look id.
            FillLook(looks.GetArrayElementAtIndex(1), "sofa_rug", _rug, true);

            // One-cell looks: the first one is the default look of a 1x1 sofa.
            FillLook(looks.GetArrayElementAtIndex(2), "small_sofa", _smallSofa, false);
            FillLook(looks.GetArrayElementAtIndex(3), "small_rug", _smallRug, true);
            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The objects are children, they go too.
            Object.DestroyImmediate(_view.gameObject);

            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        [Test]
        public void Show_ObjectWithPicture_OnePictureInCenterOfItsCells()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Sofa, (1, 2), (2, 2))
                .Build();

            // Act
            _view.Show(level, _catalog, WallThickness);

            // Assert
            SpriteRenderer sofa = GetRenderers().Single();
            Assert.AreSame(_sofa, sofa.sprite);
            Assert.AreEqual(new Vector3(1.5f, 2f), sofa.transform.localPosition);
            Assert.AreEqual(Color.white, sofa.color, "A tinted picture looks wrong.");
        }

        // The season has no 1x1 sofa: the player must still see the cell of the object.
        [Test]
        public void Show_NoPictureOfThisSize_PlaceholderOnEveryCell()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithBlockedCell(1, (0, 0), (2, 1))
                .Build();

            // Act
            _view.Show(level, _catalog, WallThickness);

            // Assert
            // WithBlockedCell puts a 1x1 table on each cell, and the catalog has no tables.
            CollectionAssert.AreEquivalent(
                new[] { new Vector3(0, 0), new Vector3(2, 1) },
                GetRenderers().Select(item => item.transform.localPosition));
            Assert.IsTrue(GetRenderers().All(item => item.sprite == _placeholder));
        }

        [Test]
        public void Show_MovedView_ObjectsMoveWithIt()
        {
            // Arrange
            _view.transform.position = new Vector3(10, 20);
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .Build();

            // Act
            _view.Show(level, _catalog, WallThickness);

            // Assert
            Assert.AreEqual(new Vector3(10.5f, 20f), GetRenderers().Single().transform.position);
        }

        // Floor < objects < walls: a wall must cover the edge of a sofa, not the other way.
        [Test]
        public void Prefab_IsOnSortingLayerObject()
        {
            SpriteRenderer prefab = AssetDatabase.LoadAssetAtPath<SpriteRenderer>(PrefabPath);
            Assert.AreEqual("Object", prefab.sortingLayerName);
        }

        [Test]
        public void Show_ObjectWithPicture_ShadowUnderIt_MovedRightAndDown()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Sofa, (1, 2), (2, 2))
                .Build();

            // Act
            _view.Show(level, _catalog, WallThickness);

            // Assert
            SpriteRenderer sofa = GetRenderers().Single();
            SpriteRenderer shadow = GetShadows().Single();
            Assert.AreEqual(sofa.sortingLayerID, shadow.sortingLayerID);
            Assert.Less(shadow.sortingOrder, sofa.sortingOrder, "The shadow must be under the object.");
            Assert.AreEqual(SpriteDrawMode.Sliced, shadow.drawMode);
            Assert.Greater(shadow.transform.localPosition.x, sofa.transform.localPosition.x);
            Assert.Less(shadow.transform.localPosition.y, sofa.transform.localPosition.y);
            Assert.Less(shadow.color.a, 1f, "A shadow is half transparent.");
        }

        [Test]
        public void Show_FlatLook_NoShadow()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Sofa, "sofa_rug", (1, 2), (2, 2))
                .Build();

            // Act
            _view.Show(level, _catalog, WallThickness);

            // Assert
            Assert.AreSame(_rug, GetRenderers().Single().sprite);
            CollectionAssert.IsEmpty(GetShadows());
        }

        [Test]
        public void Show_Placeholder_NoShadow()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithBlockedCell(1, (0, 0))
                .Build();

            // Act
            _view.Show(level, _catalog, WallThickness);

            // Assert
            CollectionAssert.IsEmpty(GetShadows());
        }

        // Floor < shadows < objects: every shadow is under every object.
        [Test]
        public void ShadowPrefab_IsOnSortingLayerObject_UnderObjects()
        {
            SpriteRenderer objectPrefab = AssetDatabase.LoadAssetAtPath<SpriteRenderer>(PrefabPath);

            Assert.AreEqual("Object", _shadowPrefab.sortingLayerName);
            Assert.Less(_shadowPrefab.sortingOrder, objectPrefab.sortingOrder);
            Assert.IsTrue(_shadowPrefab.sprite != null, "The shadow prefab has no picture.");
            Assert.AreNotEqual(Vector4.zero, _shadowPrefab.sprite.border, "The shadow picture has no 9-slice border.");
        }

        [Test]
        public void Show_NoShadowPrefab_ThrowsClearMessage()
        {
            // Arrange
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_shadowPrefab").objectReferenceValue = null;
            serializedView.ApplyModifiedPropertiesWithoutUndo();
            LevelData level = new LevelBuilder(3, 3).WithBackgroundRoom(1).Build();

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(level, _catalog, WallThickness));

            // Assert
            StringAssert.Contains("Shadow Prefab", exception.Message);
        }

        // ---------- Objects against the walls ----------
        // A 3 x 3 map with one room: walls only on the edges of the map.

        [Test]
        public void Show_OneCellObjectInMiddleOfRoom_StaysInCenter()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Sofa, (1, 1))
                .Build();

            // Act
            _view.Show(level, _catalog, WallThickness);

            // Assert
            AssertPosition(new Vector2(1f, 1f), GetRenderers().Single());
        }

        // The middle of the North edge: a wall only in the North.
        [Test]
        public void Show_OneCellObjectAtNorthWall_MovesToWall()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Sofa, (1, 2))
                .Build();

            // Act
            _view.Show(level, _catalog, WallThickness);

            // Assert
            Rect content = GetSmallSofaContent();
            AssertPosition(new Vector2(1f, 2f + WallInnerEdge - content.yMax), GetRenderers().Single());
        }

        // The South-West corner: walls in the South and in the West.
        [Test]
        public void Show_OneCellObjectInCorner_MovesToBothWalls()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .Build();

            // Act
            _view.Show(level, _catalog, WallThickness);

            // Assert
            Rect content = GetSmallSofaContent();
            AssertPosition(new Vector2(-WallInnerEdge - content.xMin, -WallInnerEdge - content.yMin), GetRenderers().Single());
        }

        // The shadow stays at the same place under the object after the move:
        // it is moved from the object exactly as the shadow of an object that is not moved.
        [Test]
        public void Show_OneCellObjectAtWall_ShadowMovesWithIt()
        {
            // Arrange: one object in the middle of the room, one in the corner.
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Sofa, (1, 1))
                .WithObject(2, TestObjectTypes.Sofa, (0, 0))
                .Build();

            // Act
            _view.Show(level, _catalog, WallThickness);

            // Assert: everything of the middle object is to the right of x = 0.5.
            Vector3 middleObject = GetRenderers().Single(item => item.transform.localPosition.x > 0.5f).transform.localPosition;
            Vector3 cornerObject = GetRenderers().Single(item => item.transform.localPosition.x < 0.5f).transform.localPosition;
            Vector3 middleShadow = GetShadows().Single(item => item.transform.localPosition.x > 0.5f).transform.localPosition;
            Vector3 cornerShadow = GetShadows().Single(item => item.transform.localPosition.x < 0.5f).transform.localPosition;

            Assert.AreEqual(middleShadow.x - middleObject.x, cornerShadow.x - cornerObject.x, Tolerance);
            Assert.AreEqual(middleShadow.y - middleObject.y, cornerShadow.y - cornerObject.y, Tolerance);
        }

        // A rug lies on the floor, it does not stand against a wall.
        [Test]
        public void Show_FlatOneCellObjectAtWall_StaysInCenter()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithObject(1, TestObjectTypes.Sofa, "small_rug", (0, 0))
                .Build();

            // Act
            _view.Show(level, _catalog, WallThickness);

            // Assert
            AssertPosition(new Vector2(0f, 0f), GetRenderers().Single());
        }

        [TestCase(0f)]
        [TestCase(1f)]
        public void Show_WrongWallThickness_Throws(float thickness)
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3).WithBackgroundRoom(1).Build();

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => _view.Show(level, _catalog, thickness));
        }

        [Test]
        public void Show_NullArguments_Throw()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3).WithBackgroundRoom(1).Build();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => _view.Show(null, _catalog, WallThickness));
            Assert.Throws<ArgumentNullException>(() => _view.Show(level, null, WallThickness));
        }

        [Test]
        public void Show_NoPrefab_ThrowsClearMessage()
        {
            // Arrange
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_objectPrefab").objectReferenceValue = null;
            serializedView.ApplyModifiedPropertiesWithoutUndo();
            LevelData level = new LevelBuilder(3, 3).WithBackgroundRoom(1).Build();

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => _view.Show(level, _catalog, WallThickness));

            // Assert
            StringAssert.Contains("Object Prefab", exception.Message);
        }

        private static void AssertPosition(Vector2 expected, SpriteRenderer renderer)
        {
            Assert.AreEqual(expected.x, renderer.transform.localPosition.x, Tolerance);
            Assert.AreEqual(expected.y, renderer.transform.localPosition.y, Tolerance);
        }

        // The objects and placeholders, without the shadows.
        private IReadOnlyList<SpriteRenderer> GetRenderers()
        {
            return _view.GetComponentsInChildren<SpriteRenderer>()
                .Where(item => item.sprite != _shadowPrefab.sprite)
                .ToList();
        }

        private IReadOnlyList<SpriteRenderer> GetShadows()
        {
            return _view.GetComponentsInChildren<SpriteRenderer>()
                .Where(item => item.sprite == _shadowPrefab.sprite)
                .ToList();
        }

        private static void FillLook(SerializedProperty look, string id, Sprite sprite, bool flat)
        {
            look.FindPropertyRelative("_id").stringValue = id;
            look.FindPropertyRelative("_objectType").stringValue = TestObjectTypes.Sofa.Id;
            look.FindPropertyRelative("_flat").boolValue = flat;
            SerializedProperty sprites = look.FindPropertyRelative("_sprites");
            sprites.arraySize = 1;
            sprites.GetArrayElementAtIndex(0).objectReferenceValue = sprite;
        }

        // The drawn part of the one-cell sofa. The tests check that it is really smaller
        // than the cell, or "the object moves to the wall" would test nothing.
        private Rect GetSmallSofaContent()
        {
            Rect content = ObjectShadowLayout.GetContentRect(_smallSofa);
            Assert.Less(content.yMax, WallInnerEdge, "The test picture must have an empty margin.");
            Assert.Greater(content.xMin, -WallInnerEdge, "The test picture must have an empty margin.");

            return content;
        }

        // A one-cell picture where only the middle half is drawn, like a real armchair
        // with an empty margin. Tight: Unity makes the mesh around the pixels that are
        // not transparent, the same as for the real pictures, and GetContentRect reads it.
        // 64 px, not less: for a very small picture Unity makes no tight mesh, only a full square.
        private Sprite CreateSmallSprite()
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    bool middle = x >= 16 && x < 48 && y >= 16 && y < 48;
                    pixels[y * size + x] = middle ? Color.white : Color.clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                size,
                0,
                SpriteMeshType.Tight);

            _created.Add(sprite);
            _created.Add(texture);
            return sprite;
        }

        // A picture of width x height cells, 4 pixels per cell.
        private Sprite CreateSprite(int width, int height)
        {
            Texture2D texture = new Texture2D(width * 4, height * 4);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width * 4, height * 4), new Vector2(0.5f, 0.5f), 4f);

            _created.Add(sprite);
            _created.Add(texture);
            return sprite;
        }
    }
}
