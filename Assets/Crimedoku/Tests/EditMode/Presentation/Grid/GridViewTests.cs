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

namespace Crimedoku.Tests.Presentation.Grid
{
    /// <summary>
    /// Tests for GridView with the real prefab of the game, so they also find
    /// a prefab that lost its SpriteRenderer.
    /// The floor catalog is made in the test, not the real one: the tests must not
    /// break when an artist changes the pictures of a season.
    /// Showing a second level is not tested here: GridView removes the old cells with Destroy,
    /// and Unity allows Destroy only in Play Mode.
    /// </summary>
    [TestFixture]
    public class GridViewTests
    {
        private const string PrefabPath = "Assets/Crimedoku/Prefabs/GridCell.prefab";

        private const string DefaultFloorId = "oak";

        private GridView _view;
        private FloorCatalog _floorCatalog;

        // Things made by a test that are not children of the view.
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        // Sprites of the test catalog, to compare with the sprites of the cells.
        private Sprite _oak;
        private Sprite _grass;
        private Sprite _marble;

        [SetUp]
        public void SetUp()
        {
            GridCellView prefab = AssetDatabase.LoadAssetAtPath<GridCellView>(PrefabPath);
            Assert.IsTrue(prefab != null, $"There is no GridCellView at {PrefabPath}.");

            _view = new GameObject("GridView").AddComponent<GridView>();

            // The fields are private, so we fill them like the Inspector does.
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_cellPrefab").objectReferenceValue = prefab;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            _oak = CreateSprite("oak");
            _grass = CreateSprite("grass");
            _marble = CreateSprite("marble");
            _floorCatalog = CreateCatalog(("oak", _oak), ("grass", _grass), ("marble", _marble));
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The cells are children, they go too.
            UnityEngine.Object.DestroyImmediate(_view.gameObject);

            foreach (UnityEngine.Object created in _created)
                UnityEngine.Object.DestroyImmediate(created);

            _created.Clear();
        }

        [Test]
        public void Show_Level_MakesOneCellForEachPosition()
        {
            // Arrange
            // Not a square: finds width and height mixed up.
            LevelData level = new LevelBuilder(3, 2).WithBackgroundRoom(1).Build();

            // Act
            _view.Show(level, _floorCatalog);

            // Assert
            CollectionAssert.AreEquivalent(
                new[]
                {
                    new Vector3(0, 0), new Vector3(1, 0), new Vector3(2, 0),
                    new Vector3(0, 1), new Vector3(1, 1), new Vector3(2, 1)
                },
                GetCells().Select(cell => cell.transform.localPosition));
        }

        [Test]
        public void Show_MovedView_CellsMoveWithIt()
        {
            // Arrange
            _view.transform.position = new Vector3(10, 20);

            // Act
            _view.Show(new LevelBuilder(1, 1).WithBackgroundRoom(1).Build(), _floorCatalog);

            // Assert
            Assert.AreEqual(new Vector3(10, 20), GetCells().Single().transform.position);
        }

        // Room 3 has the same floor as room 1: two rooms can share one picture.
        [Test]
        public void Show_Level_EachRoomHasItsFloor()
        {
            // Arrange
            LevelData level = new LevelBuilder(2, 2)
                .WithRoom(1, (0, 0))
                .WithRoom(2, (1, 0), (1, 1))
                .WithRoom(3, (0, 1))
                .WithRoomInfos(
                    new RoomInfo(1, "room.1", "grass"),
                    new RoomInfo(2, "room.2", "marble"),
                    new RoomInfo(3, "room.3", "grass"))
                .Build();

            // Act
            _view.Show(level, _floorCatalog);

            // Assert
            Assert.AreSame(_grass, GetFloor(0, 0));
            Assert.AreSame(_marble, GetFloor(1, 0));
            Assert.AreSame(_marble, GetFloor(1, 1));
            Assert.AreSame(_grass, GetFloor(0, 1));
        }

        // A chessboard floor: the cells take its two pictures in turn, on the whole map,
        // so the border of every cell is seen.
        [Test]
        public void Show_FloorWithSecondPicture_CellsMakeChessboard()
        {
            // Arrange
            Sprite dark = CreateSprite("dark");
            SerializedObject serializedCatalog = new SerializedObject(_floorCatalog);
            SerializedProperty marble = serializedCatalog.FindProperty("_entries").GetArrayElementAtIndex(2);
            marble.FindPropertyRelative("_secondSprite").objectReferenceValue = dark;
            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();

            LevelData level = new LevelBuilder(2, 2)
                .WithBackgroundRoom(1)
                .WithRoomInfos(new RoomInfo(1, "room.1", "marble"))
                .Build();

            // Act
            _view.Show(level, _floorCatalog);

            // Assert
            Assert.AreSame(_marble, GetFloor(0, 0));
            Assert.AreSame(dark, GetFloor(1, 0));
            Assert.AreSame(dark, GetFloor(0, 1));
            Assert.AreSame(_marble, GetFloor(1, 1));
        }

        // A level file without "floor" in a room: the room gets the default floor of the season.
        [Test]
        public void Show_RoomWithoutFloor_HasDefaultFloor()
        {
            // Act
            // LevelBuilder gives every room a name without a floor.
            _view.Show(new LevelBuilder(1, 1).WithBackgroundRoom(1).Build(), _floorCatalog);

            // Assert
            Assert.AreSame(_oak, GetFloor(0, 0));
        }

        // A floor that this season does not have (maybe it is from another era).
        [Test]
        public void Show_FloorNotInCatalog_HasDefaultFloor()
        {
            // Arrange
            LevelData level = new LevelBuilder(1, 1)
                .WithBackgroundRoom(1)
                .WithRoomInfos(new RoomInfo(1, "room.1", "concrete"))
                .Build();

            // Act
            _view.Show(level, _floorCatalog);

            // Assert
            Assert.AreSame(_oak, GetFloor(0, 0));
        }

        // Not a correct level, but the map must still have no holes.
        [Test]
        public void Show_CellWithoutRoom_HasDefaultFloor()
        {
            // Act
            _view.Show(new LevelBuilder(1, 1).Build(), _floorCatalog);

            // Assert
            Assert.AreSame(_oak, GetFloor(0, 0));
        }

        // The prefab color must stay white, or every floor picture is tinted.
        [Test]
        public void Show_Level_FloorIsNotTinted()
        {
            // Act
            _view.Show(new LevelBuilder(1, 1).WithBackgroundRoom(1).Build(), _floorCatalog);

            // Assert
            Assert.AreEqual(Color.white, GetCells().Single().GetComponent<SpriteRenderer>().color);
        }

        [Test]
        public void Show_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _view.Show(null, _floorCatalog));
        }

        [Test]
        public void Show_NoFloorCatalog_Throws()
        {
            // Arrange
            LevelData level = new LevelBuilder(1, 1).WithBackgroundRoom(1).Build();

            // Act
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => _view.Show(level, null));

            // Assert
            Assert.AreEqual("floorCatalog", exception.ParamName);
        }

        [Test]
        public void Show_NoPrefab_ThrowsClearMessage()
        {
            // Arrange
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_cellPrefab").objectReferenceValue = null;
            serializedView.ApplyModifiedPropertiesWithoutUndo();
            LevelData level = new LevelBuilder(1, 1).WithBackgroundRoom(1).Build();

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => _view.Show(level, _floorCatalog));

            // Assert
            StringAssert.Contains("Cell Prefab", exception.Message);
        }

        private IReadOnlyList<GridCellView> GetCells()
        {
            return _view.GetComponentsInChildren<GridCellView>();
        }

        private Sprite GetFloor(int x, int y)
        {
            GridCellView cell = GetCells().Single(item => item.transform.localPosition == new Vector3(x, y));
            return cell.GetComponent<SpriteRenderer>().sprite;
        }

        // A small catalog with "oak" as the default floor.
        // The fields are private, so we fill them like the Inspector does.
        private FloorCatalog CreateCatalog(params (string id, Sprite sprite)[] entries)
        {
            FloorCatalog catalog = ScriptableObject.CreateInstance<FloorCatalog>();
            _created.Add(catalog);

            SerializedObject serializedCatalog = new SerializedObject(catalog);
            serializedCatalog.FindProperty("_defaultFloorId").stringValue = DefaultFloorId;

            SerializedProperty list = serializedCatalog.FindProperty("_entries");
            list.arraySize = entries.Length;

            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_id").stringValue = entries[i].id;
                entry.FindPropertyRelative("_sprite").objectReferenceValue = entries[i].sprite;
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        private Sprite CreateSprite(string spriteName)
        {
            Texture2D texture = new Texture2D(1, 1);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            sprite.name = spriteName;

            _created.Add(sprite);
            _created.Add(texture);
            return sprite;
        }
    }
}
