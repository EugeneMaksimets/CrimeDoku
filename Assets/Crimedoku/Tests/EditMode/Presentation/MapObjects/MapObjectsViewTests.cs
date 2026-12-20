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

        private readonly List<Object> _created = new List<Object>();

        private MapObjectsView _view;
        private Sprite _placeholder;
        private Sprite _sofa;
        private Sprite _rug;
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
            looks.arraySize = 2;
            FillLook(looks.GetArrayElementAtIndex(0), "green_sofa", _sofa, false);

            // A flat look of the same type and size: a test chooses it with the look id.
            FillLook(looks.GetArrayElementAtIndex(1), "sofa_rug", _rug, true);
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
            _view.Show(level, _catalog);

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
            _view.Show(level, _catalog);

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
            _view.Show(level, _catalog);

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
            _view.Show(level, _catalog);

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
            _view.Show(level, _catalog);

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
            _view.Show(level, _catalog);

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
                () => _view.Show(level, _catalog));

            // Assert
            StringAssert.Contains("Shadow Prefab", exception.Message);
        }

        [Test]
        public void Show_NullArguments_Throw()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3).WithBackgroundRoom(1).Build();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => _view.Show(null, _catalog));
            Assert.Throws<ArgumentNullException>(() => _view.Show(level, null));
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
                () => _view.Show(level, _catalog));

            // Assert
            StringAssert.Contains("Object Prefab", exception.Message);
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
