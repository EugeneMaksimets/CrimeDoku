using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Level;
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
    /// Showing a second level is not tested here: GridView removes the old cells with Destroy,
    /// and Unity allows Destroy only in Play Mode.
    /// </summary>
    [TestFixture]
    public class GridViewTests
    {
        private const string PrefabPath = "Assets/Crimedoku/Prefabs/GridCell.prefab";

        private GridView _view;

        [SetUp]
        public void SetUp()
        {
            GridCellView prefab = AssetDatabase.LoadAssetAtPath<GridCellView>(PrefabPath);
            Assert.IsTrue(prefab != null, $"There is no GridCellView at {PrefabPath}.");

            _view = new GameObject("GridView").AddComponent<GridView>();

            // The fields are private, so we fill them like the Inspector does.
            // Two colors that are easy to tell apart: the tests do not depend on the colors of the game.
            SerializedObject serializedView = new SerializedObject(_view);
            serializedView.FindProperty("_cellPrefab").objectReferenceValue = prefab;

            SerializedProperty colors = serializedView.FindProperty("_roomColors");
            colors.arraySize = 2;
            colors.GetArrayElementAtIndex(0).colorValue = Color.red;
            colors.GetArrayElementAtIndex(1).colorValue = Color.blue;

            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The cells are children, they go too.
            UnityEngine.Object.DestroyImmediate(_view.gameObject);
        }

        [Test]
        public void Show_Level_MakesOneCellForEachPosition()
        {
            // Arrange
            // Not a square: finds width and height mixed up.
            LevelData level = new LevelBuilder(3, 2).WithBackgroundRoom(1).Build();

            // Act
            _view.Show(level);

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
            _view.Show(new LevelBuilder(1, 1).WithBackgroundRoom(1).Build());

            // Assert
            Assert.AreEqual(new Vector3(10, 20), GetCells().Single().transform.position);
        }

        // Room 3 has no color of its own, so the colors start from the beginning.
        [Test]
        public void Show_Level_EachRoomHasItsColor()
        {
            // Arrange
            LevelData level = new LevelBuilder(2, 2)
                .WithRoom(1, (0, 0))
                .WithRoom(2, (1, 0), (1, 1))
                .WithRoom(3, (0, 1))
                .Build();

            // Act
            _view.Show(level);

            // Assert
            Assert.AreEqual(Color.red, GetColor(0, 0));
            Assert.AreEqual(Color.blue, GetColor(1, 0));
            Assert.AreEqual(Color.blue, GetColor(1, 1));
            Assert.AreEqual(Color.red, GetColor(0, 1));
        }

        [Test]
        public void Show_CellWithoutRoom_IsGray()
        {
            // Act
            _view.Show(new LevelBuilder(1, 1).Build());

            // Assert
            Assert.AreEqual(Color.gray, GetColor(0, 0));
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
            serializedView.FindProperty("_cellPrefab").objectReferenceValue = null;
            serializedView.ApplyModifiedPropertiesWithoutUndo();
            LevelData level = new LevelBuilder(1, 1).WithBackgroundRoom(1).Build();

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => _view.Show(level));

            // Assert
            StringAssert.Contains("Cell Prefab", exception.Message);
        }

        private IReadOnlyList<GridCellView> GetCells()
        {
            return _view.GetComponentsInChildren<GridCellView>();
        }

        private Color GetColor(int x, int y)
        {
            GridCellView cell = GetCells().Single(item => item.transform.localPosition == new Vector3(x, y));
            return cell.GetComponent<SpriteRenderer>().color;
        }
    }
}
