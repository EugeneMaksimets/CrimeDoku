using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;
using Crimedoku.Presentation.Characters;
using Crimedoku.Presentation.Testimony;
using Crimedoku.Tests.Domain.TestUtils;
using Crimedoku.Tests.Presentation.TestUtils;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.Testimony
{
    /// <summary>
    /// Tests for TestimonyListView. The list is made in the test like in the scene:
    /// the list object (switched off) with the dimmer and the window, the scroll with
    /// the viewport, and the content with a vertical layout and a size fitter.
    /// Every row is 200 high (a LayoutElement on the row), so the sizes do not depend
    /// on the font: 3 rows make a content of 600.
    /// With a viewport of 300 the list can scroll by 300, and the middle row
    /// (from 200 to 400) stands in the middle of the window at the scroll of 0.5.
    /// The level is 3x3 with two rooms:
    ///     y=2   K K L
    ///     y=1   K K L
    ///     y=0   K K L
    ///          x=0 1 2
    /// Character 1 is the victim Victor (the first row), character 2 is Anna (the middle row),
    /// character 3 is "Person 4" (the last row).
    /// </summary>
    [TestFixture]
    public class TestimonyListViewTests
    {
        private const int VictimId = 1;
        private const int AnnaId = 2;
        private const int PersonId = 3;
        private const int MissingId = 99;
        private const int KitchenId = 1;
        private const int LivingRoomId = 2;

        private const float RowHeight = 200f;
        private const float ShortViewportHeight = 300f;
        private const float TallViewportHeight = 1000f;
        private const float ViewportWidth = 1000f;
        private const float Tolerance = 0.01f;

        private static readonly string[] FieldNames =
        {
            "_itemPrefab", "_content", "_scrollRect", "_closeButton", "_dimmerButton"
        };

        private readonly List<Object> _created = new List<Object>();

        private TestimonyListView _view;
        private RectTransform _content;
        private ScrollRect _scrollRect;
        private Button _closeButton;
        private Button _dimmerButton;
        private LevelData _level;
        private PortraitCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _level = CreateLevel();
            _catalog = TestPortraits.CreateCatalog(_created, _level.Characters.Select(character => character.PortraitId));
            _view = CreateView(ShortViewportHeight);
            _view.Init();
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The children go with the canvas.
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- Show ----------

        [Test]
        public void Show_Level_MakesRowPerCharacterInLevelOrder()
        {
            // Act
            _view.Show(_level, _catalog);

            // Assert
            List<TestimonyListItemView> rows = Rows();
            CollectionAssert.AreEqual(new[] { VictimId, AnnaId, PersonId }, rows.Select(row => row.CharacterId));
            CollectionAssert.AreEqual(
                _level.Characters.Select(character => TestimonyText.ToTemporaryText(_level, character.Id)),
                rows.Select(row => row.BodyText));
        }

        [Test]
        public void Show_Level_GivesEachRowItsPortrait()
        {
            // Act
            _view.Show(_level, _catalog);

            // Assert
            List<TestimonyListItemView> rows = Rows();

            for (int i = 0; i < rows.Count; i++)
                Assert.AreSame(_catalog.GetPortrait(_level.Characters[i]), rows[i].Portrait);
        }

        // The rows are made at the start of the level, but the player opens the list later.
        [Test]
        public void Show_Level_KeepsListClosed()
        {
            // Act
            _view.Show(_level, _catalog);

            // Assert
            Assert.IsFalse(_view.gameObject.activeSelf);
        }

        // The rows of the old level must not stay in the list of the new one.
        [Test]
        public void Show_SecondLevel_KeepsOnlyRowsOfSecondLevel()
        {
            // Arrange
            _view.Show(_level, _catalog);
            LevelData secondLevel = CreateLevelWithoutPerson();

            // Act
            _view.Show(secondLevel, _catalog);

            // Assert
            CollectionAssert.AreEqual(new[] { VictimId, AnnaId }, Rows().Select(row => row.CharacterId));
        }

        // Like the card: a level that cannot be shown must not leave half a list.
        [Test]
        public void Show_BrokenLevel_ThrowsAndKeepsOldRows()
        {
            // Arrange
            _view.Show(_level, _catalog);
            LevelData brokenLevel = CreateLevelWithSuspectWithoutClues();

            // Act + Assert
            Assert.Throws<InvalidOperationException>(() => _view.Show(brokenLevel, _catalog));
            CollectionAssert.AreEqual(new[] { VictimId, AnnaId, PersonId }, Rows().Select(row => row.CharacterId));
            Assert.DoesNotThrow(() => _view.Open(PersonId));
        }

        // ---------- Open ----------

        [Test]
        public void Open_Character_OpensList()
        {
            // Arrange
            _view.Show(_level, _catalog);

            // Act
            _view.Open(AnnaId);

            // Assert
            Assert.IsTrue(_view.gameObject.activeSelf);
        }

        [Test]
        public void Open_Character_HighlightsOnlyItsRow()
        {
            // Arrange
            _view.Show(_level, _catalog);

            // Act
            _view.Open(AnnaId);

            // Assert
            CollectionAssert.AreEqual(new[] { AnnaId }, HighlightedIds());
        }

        // The frame must not stay on the row of the last opening.
        [Test]
        public void Open_OtherCharacterAfterClose_MovesHighlight()
        {
            // Arrange
            _view.Show(_level, _catalog);
            _view.Open(AnnaId);
            _view.Close();

            // Act
            _view.Open(PersonId);

            // Assert
            CollectionAssert.AreEqual(new[] { PersonId }, HighlightedIds());
        }

        // ---------- Scroll ----------

        // The first row cannot stand in the middle: the list stops at the top.
        [Test]
        public void Open_FirstCharacter_ScrollsToTop()
        {
            // Arrange
            _view.Show(_level, _catalog);
            _content.anchoredPosition = new Vector2(0f, ShortViewportHeight);

            // Act
            _view.Open(VictimId);

            // Assert
            Assert.AreEqual(1f, _scrollRect.verticalNormalizedPosition, Tolerance);
        }

        [Test]
        public void Open_MiddleCharacter_PutsRowInMiddle()
        {
            // Arrange
            _view.Show(_level, _catalog);

            // Act
            _view.Open(AnnaId);

            // Assert
            Assert.AreEqual(0.5f, _scrollRect.verticalNormalizedPosition, Tolerance);
        }

        // The last row cannot stand in the middle: the list stops at the bottom.
        [Test]
        public void Open_LastCharacter_ScrollsToBottom()
        {
            // Arrange
            _view.Show(_level, _catalog);

            // Act
            _view.Open(PersonId);

            // Assert
            Assert.AreEqual(0f, _scrollRect.verticalNormalizedPosition, Tolerance);
        }

        // All rows fit in the window, so the list starts from the top, even after an old scroll.
        [Test]
        public void Open_ListFitsWindow_KeepsRowsAtTop()
        {
            // Arrange
            TestimonyListView view = CreateView(TallViewportHeight);
            view.Init();
            view.Show(_level, _catalog);
            _content.anchoredPosition = new Vector2(0f, RowHeight * 0.25f);

            // Act
            view.Open(PersonId);

            // Assert
            Assert.AreEqual(0f, _content.anchoredPosition.y, Tolerance);
        }

        // A flick from the last opening must not move the list away from the row.
        [Test]
        public void Open_ListStillMoving_StopsIt()
        {
            // Arrange
            _view.Show(_level, _catalog);
            _scrollRect.velocity = new Vector2(0f, 500f);

            // Act
            _view.Open(AnnaId);

            // Assert
            Assert.AreEqual(Vector2.zero, _scrollRect.velocity);
        }

        // ---------- Close ----------

        [Test]
        public void CloseButton_Pressed_ClosesList()
        {
            // Arrange
            _view.Show(_level, _catalog);
            _view.Open(AnnaId);

            // Act
            Press(_closeButton);

            // Assert
            Assert.IsFalse(_view.gameObject.activeSelf);
        }

        [Test]
        public void Dimmer_Pressed_ClosesList()
        {
            // Arrange
            _view.Show(_level, _catalog);
            _view.Open(AnnaId);

            // Act
            Press(_dimmerButton);

            // Assert
            Assert.IsFalse(_view.gameObject.activeSelf);
        }

        // ---------- Mistakes ----------

        [Test]
        public void Open_BeforeShow_Throws()
        {
            // Act + Assert
            Assert.Throws<InvalidOperationException>(() => _view.Open(AnnaId));
        }

        // A wrong id is a bug: the list must not open with no row in the frame.
        [Test]
        public void Open_UnknownCharacter_ThrowsAndStaysClosed()
        {
            // Arrange
            _view.Show(_level, _catalog);

            // Act + Assert
            Assert.Throws<InvalidOperationException>(() => _view.Open(MissingId));
            Assert.IsFalse(_view.gameObject.activeSelf);
        }

        [Test]
        public void Show_BeforeInit_Throws()
        {
            // Arrange
            TestimonyListView view = CreateView(ShortViewportHeight);

            // Act + Assert
            Assert.Throws<InvalidOperationException>(() => view.Show(_level, _catalog));
        }

        [Test]
        public void Show_NullLevel_Throws()
        {
            // Act + Assert
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => _view.Show(null, _catalog));
            Assert.AreEqual("level", exception.ParamName);
        }

        [Test]
        public void Show_NullCatalog_Throws()
        {
            // Act + Assert
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => _view.Show(_level, null));
            Assert.AreEqual("catalog", exception.ParamName);
        }

        [TestCaseSource(nameof(FieldNames))]
        public void Init_FieldNotAssigned_Throws(string fieldName)
        {
            // Arrange
            TestimonyListView view = CreateView(ShortViewportHeight);
            SerializedObject serializedView = new SerializedObject(view);
            serializedView.FindProperty(fieldName).objectReferenceValue = null;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            // Act + Assert
            Assert.Throws<InvalidOperationException>(() => view.Init());
        }

        // ---------- Helpers ----------

        // The rows that are in the list now, from the top. A switched off row is not counted:
        // the player does not see it.
        private List<TestimonyListItemView> Rows()
        {
            List<TestimonyListItemView> rows = new List<TestimonyListItemView>();

            foreach (Transform child in _content)
            {
                TestimonyListItemView row = child.GetComponent<TestimonyListItemView>();

                if (row != null && child.gameObject.activeSelf)
                    rows.Add(row);
            }

            return rows;
        }

        private List<int> HighlightedIds()
        {
            return Rows().Where(row => row.IsHighlighted).Select(row => row.CharacterId).ToList();
        }

        // OnPointerClick does nothing for a hidden or switched off button, like a real tap.
        private static void Press(Button button)
        {
            button.OnPointerClick(new PointerEventData(null));
        }

        private static LevelData CreateLevel()
        {
            return CreateLevelBuilder()
                .WithCharacters(
                    TestCharacters.CreateVictim(VictimId, "name.victor"),
                    TestCharacters.Create(AnnaId, "name.anna"),
                    TestCharacters.Create(PersonId, "name.person_4"))
                .WithClue(new InRoomClue(AnnaId, KitchenId))
                .WithClue(new InRoomClue(PersonId, LivingRoomId))
                .Build();
        }

        private static LevelData CreateLevelWithoutPerson()
        {
            return CreateLevelBuilder()
                .WithCharacters(
                    TestCharacters.CreateVictim(VictimId, "name.victor"),
                    TestCharacters.Create(AnnaId, "name.anna"))
                .WithClue(new InRoomClue(AnnaId, KitchenId))
                .Build();
        }

        // TestimonyText throws for a suspect without clues, so the second row cannot be made.
        private static LevelData CreateLevelWithSuspectWithoutClues()
        {
            return CreateLevelBuilder()
                .WithCharacters(
                    TestCharacters.CreateVictim(VictimId, "name.victor"),
                    TestCharacters.Create(AnnaId, "name.anna"))
                .Build();
        }

        private static LevelBuilder CreateLevelBuilder()
        {
            return new LevelBuilder(3, 3)
                .WithRoom(KitchenId, (0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2))
                .WithRoom(LivingRoomId, (2, 0), (2, 1), (2, 2))
                .WithRoomInfos(new RoomInfo(KitchenId, "room.kitchen"), new RoomInfo(LivingRoomId, "room.living_room"))
                .WithoutDefaultClues();
        }

        // The fields are private, so we fill them like the Inspector does.
        // The parts of the new list go to the fields of the test (_content, _scrollRect...).
        private TestimonyListView CreateView(float viewportHeight)
        {
            GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            _created.Add(canvasObject);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            TestimonyListItemView itemPrefab = CreateItemPrefab(canvasObject.transform);

            GameObject list = CreateChild("TestimonyList", canvasObject.transform);
            _dimmerButton = CreateButton("Dimmer", list.transform);

            GameObject window = CreateChild("Window", list.transform);
            _scrollRect = CreateChild("Scroll", window.transform).AddComponent<ScrollRect>();

            RectTransform viewport = (RectTransform)CreateChild("Viewport", _scrollRect.transform).transform;
            viewport.sizeDelta = new Vector2(ViewportWidth, viewportHeight);

            _content = CreateContent(viewport);

            _scrollRect.viewport = viewport;
            _scrollRect.content = _content;
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Clamped;

            _closeButton = CreateButton("CloseButton", window.transform);

            TestimonyListView view = list.AddComponent<TestimonyListView>();

            SerializedObject serializedView = new SerializedObject(view);
            serializedView.FindProperty("_itemPrefab").objectReferenceValue = itemPrefab;
            serializedView.FindProperty("_content").objectReferenceValue = _content;
            serializedView.FindProperty("_scrollRect").objectReferenceValue = _scrollRect;
            serializedView.FindProperty("_closeButton").objectReferenceValue = _closeButton;
            serializedView.FindProperty("_dimmerButton").objectReferenceValue = _dimmerButton;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            // Switched off, like in the scene: only Open shows the list.
            list.SetActive(false);
            return view;
        }

        // Like in the scene: the top of the content stays at the top of the viewport,
        // and the content is as tall as all its rows.
        private static RectTransform CreateContent(Transform viewport)
        {
            RectTransform content = (RectTransform)CreateChild("Content", viewport).transform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;

            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            return content;
        }

        // Stands for the prefab: a row with the same children. It is not under the content,
        // so it is not one of the rows. It stays on: the copies of a switched off row
        // would be switched off too.
        private static TestimonyListItemView CreateItemPrefab(Transform parent)
        {
            GameObject row = CreateChild("TestimonyListItem", parent);

            LayoutElement size = row.AddComponent<LayoutElement>();
            size.minHeight = RowHeight;
            size.preferredHeight = RowHeight;

            Image portrait = CreateChild("Portrait", row.transform).AddComponent<Image>();
            GameObject victimMark = CreateChild("VictimMark", row.transform);
            GameObject highlight = CreateChild("Highlight", row.transform);
            TMP_Text characterName = CreateChild("Name", row.transform).AddComponent<TextMeshProUGUI>();
            TMP_Text testimony = CreateChild("Text", row.transform).AddComponent<TextMeshProUGUI>();

            TestimonyListItemView item = row.AddComponent<TestimonyListItemView>();

            SerializedObject serializedItem = new SerializedObject(item);
            serializedItem.FindProperty("_portrait").objectReferenceValue = portrait;
            serializedItem.FindProperty("_victimMark").objectReferenceValue = victimMark;
            serializedItem.FindProperty("_highlight").objectReferenceValue = highlight;
            serializedItem.FindProperty("_name").objectReferenceValue = characterName;
            serializedItem.FindProperty("_testimony").objectReferenceValue = testimony;
            serializedItem.ApplyModifiedPropertiesWithoutUndo();

            return item;
        }

        private static Button CreateButton(string name, Transform parent)
        {
            GameObject buttonObject = CreateChild(name, parent);
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.AddComponent<Image>();
            return button;
        }

        // Children are destroyed together with the canvas.
        private static GameObject CreateChild(string name, Transform parent)
        {
            GameObject child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child;
        }
    }
}
