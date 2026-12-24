using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Presentation.Grid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.Grid
{
    /// <summary>
    /// Tests for CellMarksView with the real cross prefab of the game, so they also
    /// find a prefab that lost its sprite or its sorting layer.
    /// The view only turns the crosses on and off, it never destroys them,
    /// so here a second Show can be tested too (Destroy works only in Play Mode).
    /// </summary>
    [TestFixture]
    public class CellMarksViewTests
    {
        private const string PrefabPath = "Assets/Crimedoku/Prefabs/CellMark.prefab";
        private const string CrossLayer = "Cross";
        private const float Tolerance = 0.0001f;

        private readonly List<Object> _created = new List<Object>();

        private SpriteRenderer _prefab;
        private CellMarksView _view;

        [SetUp]
        public void SetUp()
        {
            _prefab = AssetDatabase.LoadAssetAtPath<SpriteRenderer>(PrefabPath);
            Assert.IsTrue(_prefab != null, $"There is no prefab with a SpriteRenderer at {PrefabPath}.");

            _view = CreateView(_prefab);
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The crosses are children, they go too.
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- The prefab ----------

        // Over the objects and the walls, so a cross on a carpet or a chair is seen.
        [Test]
        public void Prefab_IsOnCrossLayerWithSprite()
        {
            Assert.AreEqual(CrossLayer, _prefab.sortingLayerName);
            Assert.IsTrue(_prefab.sprite != null, "The prefab has no sprite.");
        }

        // The cross is under the token: a mark under a character is hidden by it.
        [Test]
        public void Prefab_CrossLayerIsUnderCharacterLayer()
        {
            int crossLayer = SortingLayer.GetLayerValueFromName(CrossLayer);
            int characterLayer = SortingLayer.GetLayerValueFromName("Character");
            int objectLayer = SortingLayer.GetLayerValueFromName("Object");

            Assert.Less(crossLayer, characterLayer, "The cross is drawn over the tokens.");
            Assert.Greater(crossLayer, objectLayer, "The cross is drawn under the objects.");
        }

        // The view does not scale the cross, so the sprite itself must be one cell (1 unit).
        [Test]
        public void Prefab_CrossIsOneCellBig()
        {
            Vector3 size = _prefab.sprite.bounds.size;

            Assert.AreEqual(1f, size.x, Tolerance);
            Assert.AreEqual(1f, size.y, Tolerance);
            Assert.AreEqual(Vector3.one, _prefab.transform.localScale);
        }

        // ---------- Show ----------

        [Test]
        public void Show_TwoCells_TwoCrossesInCentersOfCells()
        {
            // Act
            _view.Show(new[] { Cell(1, 2), Cell(0, 1) });

            // Assert
            List<SpriteRenderer> crosses = GetActiveCrosses();

            Assert.AreEqual(2, crosses.Count);
            AssertPosition(1, 2, crosses[0]);
            AssertPosition(0, 1, crosses[1]);
        }

        // The color is in the prefab, the view does not change it.
        [Test]
        public void Show_OneCell_CrossHasColorOfPrefab()
        {
            // Act
            _view.Show(new[] { Cell(1, 2) });

            // Assert
            Assert.AreEqual(_prefab.color, GetActiveCrosses().Single().color);
        }

        [Test]
        public void Show_EmptyList_NoCrosses()
        {
            // Act
            _view.Show(Array.Empty<GridPosition>());

            // Assert
            CollectionAssert.IsEmpty(GetActiveCrosses());
        }

        // A mark was taken away: only the other cross stays.
        [Test]
        public void Show_TwoCellsThenOne_OnlyNewCellHasCross()
        {
            // Arrange
            _view.Show(new[] { Cell(1, 2), Cell(0, 1) });

            // Act
            _view.Show(new[] { Cell(2, 0) });

            // Assert
            AssertPosition(2, 0, GetActiveCrosses().Single());
        }

        // The last mark was taken away (or undone): no crosses, and no Hide is needed.
        [Test]
        public void Show_CellsThenEmptyList_NoCrosses()
        {
            // Arrange
            _view.Show(new[] { Cell(1, 2), Cell(0, 1) });

            // Act
            _view.Show(Array.Empty<GridPosition>());

            // Assert
            CollectionAssert.IsEmpty(GetActiveCrosses());
        }

        // The old crosses are used again, so many marks do not make new objects.
        [Test]
        public void Show_SecondTime_NoNewCrossesAreMade()
        {
            // Arrange
            _view.Show(new[] { Cell(1, 2), Cell(0, 1) });

            // Act
            _view.Show(new[] { Cell(2, 2), Cell(0, 0) });

            // Assert
            Assert.AreEqual(2, GetAllCrosses().Count);

            List<SpriteRenderer> crosses = GetActiveCrosses();
            AssertPosition(2, 2, crosses[0]);
            AssertPosition(0, 0, crosses[1]);
        }

        // A cross that was turned off must come back on when it is used again.
        [Test]
        public void Show_OneThenTwoCells_TurnedOffCrossComesBack()
        {
            // Arrange
            _view.Show(new[] { Cell(1, 2), Cell(0, 1) });
            _view.Show(new[] { Cell(1, 2) });

            // Act
            _view.Show(new[] { Cell(1, 2), Cell(2, 0) });

            // Assert
            List<SpriteRenderer> crosses = GetActiveCrosses();

            Assert.AreEqual(2, crosses.Count);
            AssertPosition(2, 0, crosses[1]);
        }

        // ---------- Mistakes ----------

        [Test]
        public void Show_NullCells_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => _view.Show(null));
            Assert.AreEqual("cells", exception.ParamName);
        }

        [Test]
        public void Show_NoPrefab_ThrowsWithClearMessage()
        {
            // Arrange
            CellMarksView view = CreateView(null);

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => view.Show(new[] { Cell(0, 0) }));

            // Assert
            Assert.AreEqual("Mark Prefab is not assigned.", exception.Message);
        }

        // ---------- Helpers ----------

        private static GridPosition Cell(int x, int y)
        {
            return new GridPosition(x, y);
        }

        // In the order of the children: the same order as the cells given to Show.
        private List<SpriteRenderer> GetAllCrosses()
        {
            return _view.transform
                .Cast<Transform>()
                .Select(child => child.GetComponent<SpriteRenderer>())
                .ToList();
        }

        private List<SpriteRenderer> GetActiveCrosses()
        {
            return GetAllCrosses().Where(cross => cross.gameObject.activeSelf).ToList();
        }

        private static void AssertPosition(int x, int y, SpriteRenderer cross)
        {
            Assert.AreEqual(x, cross.transform.localPosition.x, Tolerance, cross.name);
            Assert.AreEqual(y, cross.transform.localPosition.y, Tolerance, cross.name);
        }

        // The field is private, so we fill it like the Inspector does.
        private CellMarksView CreateView(SpriteRenderer prefab)
        {
            CellMarksView view = new GameObject("CellMarksView").AddComponent<CellMarksView>();
            _created.Add(view.gameObject);

            SerializedObject serializedView = new SerializedObject(view);
            serializedView.FindProperty("_markPrefab").objectReferenceValue = prefab;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }
    }
}
