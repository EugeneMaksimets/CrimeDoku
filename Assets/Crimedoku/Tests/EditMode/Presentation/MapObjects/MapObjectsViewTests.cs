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

        private readonly List<Object> _created = new List<Object>();

        private MapObjectsView _view;
        private Sprite _placeholder;
        private Sprite _sofa;
        private ObjectSpriteCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            SpriteRenderer prefab = AssetDatabase.LoadAssetAtPath<SpriteRenderer>(PrefabPath);
            Assert.IsTrue(prefab != null, $"There is no SpriteRenderer at {PrefabPath}.");

            _view = new GameObject("MapObjectsView").AddComponent<MapObjectsView>();
            _placeholder = CreateSprite(1, 1);
            _sofa = CreateSprite(2, 1);

            // The fields are private, so we fill them like the Inspector does.
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_objectPrefab").objectReferenceValue = prefab;
            serializedView.FindProperty("_placeholderSprite").objectReferenceValue = _placeholder;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            _catalog = ScriptableObject.CreateInstance<ObjectSpriteCatalog>();
            _created.Add(_catalog);

            SerializedObject serializedCatalog = new SerializedObject(_catalog);
            SerializedProperty looks = serializedCatalog.FindProperty("_looks");
            looks.arraySize = 1;
            SerializedProperty look = looks.GetArrayElementAtIndex(0);
            look.FindPropertyRelative("_id").stringValue = "green_sofa";
            look.FindPropertyRelative("_objectType").stringValue = TestObjectTypes.Sofa.Id;
            SerializedProperty sprites = look.FindPropertyRelative("_sprites");
            sprites.arraySize = 1;
            sprites.GetArrayElementAtIndex(0).objectReferenceValue = _sofa;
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

        private IReadOnlyList<SpriteRenderer> GetRenderers()
        {
            return _view.GetComponentsInChildren<SpriteRenderer>();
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
