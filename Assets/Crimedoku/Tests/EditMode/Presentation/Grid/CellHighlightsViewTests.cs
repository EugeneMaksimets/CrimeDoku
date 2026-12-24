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
    /// Tests for CellHighlightsView with the real glow prefab of the game, so they also
    /// find a prefab that lost its sprite or its sorting layer.
    /// The view only turns the glows on and off, it never destroys them,
    /// so here a second Show and Hide can be tested too (Destroy works only in Play Mode).
    /// The colors in the tests are not the colors of the game: so we see that the view
    /// takes them from its fields.
    /// </summary>
    [TestFixture]
    public class CellHighlightsViewTests
    {
        private const string PrefabPath = "Assets/Crimedoku/Prefabs/CellHighlight.prefab";
        private const string HighlightLayer = "Highlight";
        private const float Tolerance = 0.0001f;

        private static readonly Color TargetColor = Color.blue;
        private static readonly Color WrongColor = Color.green;

        private readonly List<Object> _created = new List<Object>();

        private SpriteRenderer _prefab;
        private CellHighlightsView _view;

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
            // Not Destroy: it does not work outside of Play Mode. The glows are children, they go too.
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- The prefab ----------

        // Over the floor and the grid lines, under the objects and the tokens.
        [Test]
        public void Prefab_IsOnHighlightLayerWithSprite()
        {
            Assert.AreEqual(HighlightLayer, _prefab.sortingLayerName);
            Assert.IsTrue(_prefab.sprite != null, "The prefab has no sprite.");
        }

        // The view does not scale the glow, so the sprite itself must be one cell (1 unit).
        [Test]
        public void Prefab_GlowIsOneCellBig()
        {
            Vector3 size = _prefab.sprite.bounds.size;

            Assert.AreEqual(1f, size.x, Tolerance);
            Assert.AreEqual(1f, size.y, Tolerance);
            Assert.AreEqual(Vector3.one, _prefab.transform.localScale);
        }

        // ---------- Show ----------

        [Test]
        public void Show_TwoCells_TwoGlowsInCentersOfCells()
        {
            // Act
            _view.Show(new[] { Target(1, 2), Wrong(0, 1) });

            // Assert
            List<SpriteRenderer> glows = GetActiveGlows();

            Assert.AreEqual(2, glows.Count);
            AssertPosition(1, 2, glows[0]);
            AssertPosition(0, 1, glows[1]);
        }

        [Test]
        public void Show_TwoKinds_ColorOfEveryKind()
        {
            // Act
            _view.Show(new[] { Target(1, 2), Wrong(0, 1) });

            // Assert
            List<SpriteRenderer> glows = GetActiveGlows();

            Assert.AreEqual(TargetColor, glows[0].color);
            Assert.AreEqual(WrongColor, glows[1].color);
        }

        [Test]
        public void Show_EmptyList_NothingGlows()
        {
            // Act
            _view.Show(Array.Empty<CellHighlight>());

            // Assert
            CollectionAssert.IsEmpty(GetActiveGlows());
        }

        // The hint is pressed again after a move: only the new cell glows.
        [Test]
        public void Show_TwoCellsThenOne_OnlyNewCellGlows()
        {
            // Arrange
            _view.Show(new[] { Target(1, 2), Wrong(0, 1) });

            // Act
            _view.Show(new[] { Target(2, 0) });

            // Assert
            SpriteRenderer glow = GetActiveGlows().Single();

            AssertPosition(2, 0, glow);
            Assert.AreEqual(TargetColor, glow.color);
        }

        // The old glows are used again, so many presses do not make new objects.
        [Test]
        public void Show_SecondTime_NoNewGlowsAreMade()
        {
            // Arrange
            _view.Show(new[] { Target(1, 2), Wrong(0, 1) });

            // Act
            _view.Show(new[] { Wrong(2, 2), Target(0, 0) });

            // Assert
            Assert.AreEqual(2, GetAllGlows().Count);

            List<SpriteRenderer> glows = GetActiveGlows();
            AssertPosition(2, 2, glows[0]);
            Assert.AreEqual(WrongColor, glows[0].color);
            AssertPosition(0, 0, glows[1]);
            Assert.AreEqual(TargetColor, glows[1].color);
        }

        // After Hide a glow that was used again must come back on.
        [Test]
        public void Show_AfterHide_GlowsAgain()
        {
            // Arrange
            _view.Show(new[] { Target(1, 2) });
            _view.Hide();

            // Act
            _view.Show(new[] { Target(0, 1) });

            // Assert
            AssertPosition(0, 1, GetActiveGlows().Single());
        }

        // ---------- Hide ----------

        [Test]
        public void Hide_AfterShow_NothingGlows()
        {
            // Arrange
            _view.Show(new[] { Target(1, 2), Wrong(0, 1) });

            // Act
            _view.Hide();

            // Assert
            CollectionAssert.IsEmpty(GetActiveGlows());
        }

        // BoardChanged can come before the first hint.
        [Test]
        public void Hide_BeforeShow_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => _view.Hide());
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
            CellHighlightsView view = CreateView(null);

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => view.Show(new[] { Target(0, 0) }));

            // Assert
            Assert.AreEqual("Highlight Prefab is not assigned.", exception.Message);
        }

        // The kinds are checked before any change, so the old glow stays as it was.
        [Test]
        public void Show_UnknownKind_ThrowsAndOldGlowsStay()
        {
            // Arrange
            _view.Show(new[] { Target(1, 2) });
            CellHighlight unknown = new CellHighlight(new GridPosition(0, 0), (CellHighlightKind)99);

            // Act
            Assert.Throws<ArgumentOutOfRangeException>(() => _view.Show(new[] { Wrong(0, 1), unknown }));

            // Assert
            SpriteRenderer glow = GetActiveGlows().Single();

            AssertPosition(1, 2, glow);
            Assert.AreEqual(TargetColor, glow.color);
        }

        // ---------- Helpers ----------

        private static CellHighlight Target(int x, int y)
        {
            return new CellHighlight(new GridPosition(x, y), CellHighlightKind.Target);
        }

        private static CellHighlight Wrong(int x, int y)
        {
            return new CellHighlight(new GridPosition(x, y), CellHighlightKind.Wrong);
        }

        // In the order of the children: the same order as the cells given to Show.
        private List<SpriteRenderer> GetAllGlows()
        {
            return _view.transform
                .Cast<Transform>()
                .Select(child => child.GetComponent<SpriteRenderer>())
                .ToList();
        }

        private List<SpriteRenderer> GetActiveGlows()
        {
            return GetAllGlows().Where(glow => glow.gameObject.activeSelf).ToList();
        }

        private static void AssertPosition(int x, int y, SpriteRenderer glow)
        {
            Assert.AreEqual(x, glow.transform.localPosition.x, Tolerance, glow.name);
            Assert.AreEqual(y, glow.transform.localPosition.y, Tolerance, glow.name);
        }

        // The fields are private, so we fill them like the Inspector does.
        private CellHighlightsView CreateView(SpriteRenderer prefab)
        {
            CellHighlightsView view = new GameObject("CellHighlightsView").AddComponent<CellHighlightsView>();
            _created.Add(view.gameObject);

            SerializedObject serializedView = new SerializedObject(view);
            serializedView.FindProperty("_highlightPrefab").objectReferenceValue = prefab;
            serializedView.FindProperty("_targetColor").colorValue = TargetColor;
            serializedView.FindProperty("_wrongColor").colorValue = WrongColor;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }
    }
}
