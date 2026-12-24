using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;
using Crimedoku.Presentation.Characters;
using Crimedoku.Presentation.Hand;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.Hand
{
    /// <summary>
    /// Tests for HandView with the real card prefab of the game, so they also find a prefab
    /// that lost a part (the glow, the ribbon, the name). A tap is made with
    /// Button.onClick.Invoke(): it is what the EventSystem does after a real tap.
    /// The portrait catalog is made in the test: the tests must not break when an artist
    /// changes the portraits of a season.
    /// Showing a second level is not tested here: the view removes the old cards
    /// with Destroy, and Unity allows Destroy only in Play Mode.
    /// </summary>
    [TestFixture]
    public class HandViewTests
    {
        private const string PrefabPath = "Assets/Crimedoku/Prefabs/HandCard.prefab";

        // Where the finger is put down, and two ways to go from there.
        private static readonly Vector2 PressPoint = new Vector2(100f, 100f);
        private static readonly Vector2 Up = new Vector2(0f, 40f);
        private static readonly Vector2 Left = new Vector2(-40f, 0f);

        private readonly List<Object> _created = new List<Object>();

        private HandCardView _prefab;
        private HandView _view;
        private PortraitCatalog _catalog;
        private LevelData _level;

        [SetUp]
        public void SetUp()
        {
            _prefab = AssetDatabase.LoadAssetAtPath<HandCardView>(PrefabPath);
            Assert.IsTrue(_prefab != null, $"There is no prefab with a HandCardView at {PrefabPath}.");

            _view = CreateView(_prefab);
            _catalog = CreateCatalog("lady", "butler", "maid");

            // 1 is the victim in (0, 0), 2 is in (1, 2), 3 in (2, 1).
            _level = CreateLevel(("lady", "name.lady", 0, 0), ("butler", "name.person2", 1, 2), ("maid", "name.maid", 2, 1));
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The cards are children, they go too.
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- Show ----------

        [Test]
        public void Show_AnyLevel_CardForEveryCharacterInLevelOrder()
        {
            // Act
            _view.Show(_level, new PlacementState(_level), _catalog);

            // Assert
            Assert.AreEqual(3, _view.Cards.Count);
            Assert.AreEqual(3, _view.transform.Find("Content").childCount);
            Assert.AreEqual(1, _view.Cards[0].CharacterId);
            Assert.AreEqual(2, _view.Cards[1].CharacterId);
            Assert.AreEqual(3, _view.Cards[2].CharacterId);
        }

        // The name helps to find a card in the Hierarchy.
        [Test]
        public void Show_AnyLevel_CardNameHasIdAndPortrait()
        {
            // Act
            _view.Show(_level, new PlacementState(_level), _catalog);

            // Assert
            Assert.AreEqual("Card 2 (butler)", _view.Cards[1].name);
        }

        [Test]
        public void Show_AnyLevel_CardsHavePortraitsAndNames()
        {
            // Act
            _view.Show(_level, new PlacementState(_level), _catalog);

            // Assert
            Assert.AreEqual(GetCatalogSprite("lady"), _view.Cards[0].Portrait);
            Assert.AreEqual(GetCatalogSprite("butler"), _view.Cards[1].Portrait);
            Assert.AreEqual("Lady", _view.Cards[0].NameText);
            Assert.AreEqual("Person 2", _view.Cards[1].NameText);
        }

        [Test]
        public void Show_StartOfLevel_NoCardIsPaleOrSelected()
        {
            // Act
            _view.Show(_level, new PlacementState(_level), _catalog);

            // Assert
            Assert.IsNull(_view.SelectedCharacterId);

            foreach (HandCardView card in _view.Cards)
            {
                Assert.IsFalse(card.IsShownOnMap, card.name);
                Assert.IsFalse(card.IsShownSelected, card.name);
            }
        }

        [Test]
        public void Show_AnyLevel_OnlyVictimHasRibbon()
        {
            // Act
            _view.Show(_level, new PlacementState(_level), _catalog);

            // Assert
            Assert.IsTrue(_view.Cards[0].IsShownVictim);
            Assert.IsFalse(_view.Cards[1].IsShownVictim);
            Assert.IsFalse(_view.Cards[2].IsShownVictim);
        }

        [Test]
        public void Show_AnyLevel_OnlyVictimHasBlood()
        {
            // Act
            _view.Show(_level, new PlacementState(_level), _catalog);

            // Assert
            Assert.IsTrue(_view.Cards[0].IsShownVictimBlood);
            Assert.IsFalse(_view.Cards[1].IsShownVictimBlood);
            Assert.IsFalse(_view.Cards[2].IsShownVictimBlood);
        }

        // The solution puts everybody on the map, so every card is pale, but still there.
        [Test]
        public void Show_Solution_EveryCardIsPale()
        {
            // Act
            _view.Show(_level, _level.Solution, _catalog);

            // Assert
            Assert.AreEqual(3, _view.Cards.Count);

            foreach (HandCardView card in _view.Cards)
                Assert.IsTrue(card.IsShownOnMap, card.name);
        }

        // The frame hides the corners of the square portrait only while it is not transparent,
        // so a pale card is a darker card.
        [Test]
        public void Show_Solution_PaleCardIsDarkerButNotTransparent()
        {
            // Act
            _view.Show(_level, _level.Solution, _catalog);

            // Assert
            HandCardView card = _view.Cards[1];
            Image portrait = card.transform.Find("Portrait").GetComponent<Image>();
            Image frame = card.transform.Find("Frame").GetComponent<Image>();

            Assert.AreEqual(1f, portrait.color.a);
            Assert.AreEqual(1f, frame.color.a);
            Assert.Less(portrait.color.grayscale, 1f);
            Assert.Less(frame.color.grayscale, 1f);
            Assert.IsTrue(card.GetComponent<CanvasGroup>() == null, "A CanvasGroup makes the frame transparent.");
        }

        // The character goes back to the hand: the card must get its colors back.
        [Test]
        public void Refresh_AfterCharacterReturnsToHand_ItsCardIsBrightAgain()
        {
            // Arrange
            PlacementState placement = new PlacementState(_level);
            placement.Place(2, new GridPosition(0, 1));
            _view.Show(_level, placement, _catalog);

            // Act
            placement.ReturnToHand(2);
            _view.Refresh(placement);

            // Assert
            HandCardView card = _view.Cards[1];
            Assert.IsFalse(card.IsShownOnMap);
            Assert.AreEqual(Color.white, card.transform.Find("Portrait").GetComponent<Image>().color);
            Assert.AreEqual(Color.white, card.transform.Find("Frame").GetComponent<Image>().color);
        }

        // ---------- Taps ----------

        [Test]
        public void Tap_Card_SelectsItsCharacter()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            List<int?> events = ListenToSelection();

            // Act
            Tap(_view.Cards[1]);

            // Assert
            Assert.AreEqual(2, _view.SelectedCharacterId);
            Assert.IsFalse(_view.Cards[0].IsShownSelected);
            Assert.IsTrue(_view.Cards[1].IsShownSelected);
            Assert.IsFalse(_view.Cards[2].IsShownSelected);
            CollectionAssert.AreEqual(new int?[] { 2 }, events);
        }

        [Test]
        public void Tap_SelectedCardAgain_TakesSelectionOff()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            Tap(_view.Cards[1]);
            List<int?> events = ListenToSelection();

            // Act
            Tap(_view.Cards[1]);

            // Assert
            Assert.IsNull(_view.SelectedCharacterId);
            Assert.IsFalse(_view.Cards[1].IsShownSelected);
            CollectionAssert.AreEqual(new int?[] { null }, events);
        }

        [Test]
        public void Tap_OtherCard_MovesSelection()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            Tap(_view.Cards[1]);

            // Act
            Tap(_view.Cards[2]);

            // Assert
            Assert.AreEqual(3, _view.SelectedCharacterId);
            Assert.IsFalse(_view.Cards[1].IsShownSelected);
            Assert.IsTrue(_view.Cards[2].IsShownSelected);
        }

        // A character on the map can be selected too: later it is how the player moves it.
        [Test]
        public void Tap_CardOfCharacterOnMap_SelectsIt()
        {
            // Arrange
            _view.Show(_level, _level.Solution, _catalog);

            // Act
            Tap(_view.Cards[0]);

            // Assert
            Assert.AreEqual(1, _view.SelectedCharacterId);
            Assert.IsTrue(_view.Cards[0].IsShownSelected);
            Assert.IsTrue(_view.Cards[0].IsShownOnMap);
        }

        // ---------- Select and Refresh ----------

        [Test]
        public void Select_SameCharacter_NoSecondEvent()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            _view.Select(2);
            List<int?> events = ListenToSelection();

            // Act
            _view.Select(2);

            // Assert
            CollectionAssert.IsEmpty(events);
        }

        [Test]
        public void Select_CharacterNotInHand_Throws()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);

            // Act
            var exception = Assert.Throws<ArgumentException>(() => _view.Select(99));

            // Assert
            StringAssert.Contains("99", exception.Message);
            Assert.IsNull(_view.SelectedCharacterId);
        }

        // After a move only the look changes: the same cards, the selection stays.
        [Test]
        public void Refresh_AfterCharacterIsPlaced_ItsCardIsPaleAndSelectionStays()
        {
            // Arrange
            PlacementState placement = new PlacementState(_level);
            _view.Show(_level, placement, _catalog);
            _view.Select(3);

            // Act
            placement.Place(2, new GridPosition(0, 1));
            _view.Refresh(placement);

            // Assert
            Assert.AreEqual(3, _view.Cards.Count);
            Assert.IsTrue(_view.Cards[1].IsShownOnMap);
            Assert.IsFalse(_view.Cards[0].IsShownOnMap);
            Assert.IsTrue(_view.Cards[2].IsShownSelected);
        }

        [Test]
        public void Refresh_NullPositions_Throws()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => _view.Refresh(null));
            Assert.AreEqual("positions", exception.ParamName);
        }

        // ---------- Drags ----------

        [Test]
        public void Drag_CardUp_SendsCharacterAndPointsOfScreen()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            DragLog log = ListenToDrags();

            // Act
            _view.Cards[1].OnBeginDrag(CreateDrag(Up));
            _view.Cards[1].OnDrag(CreateDrag(new Vector2(5f, 60f)));
            _view.Cards[1].OnEndDrag(CreateDrag(new Vector2(10f, 90f)));

            // Assert
            CollectionAssert.AreEqual(new[] { 2 }, log.Starts);
            CollectionAssert.AreEqual(new[] { PressPoint + new Vector2(5f, 60f) }, log.Moves);
            CollectionAssert.AreEqual(new[] { PressPoint + new Vector2(10f, 90f) }, log.Ends);
        }

        // The card must give the drag to the ScrollRect, or the hand does not scroll any more.
        [Test]
        public void Drag_CardSideways_ScrollsHandAndTakesNobody()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            RectTransform content = MakeLongRow();
            float start = content.anchoredPosition.x;
            DragLog log = ListenToDrags();

            // Act
            _view.Cards[1].OnInitializePotentialDrag(CreateDrag(Vector2.zero));
            _view.Cards[1].OnBeginDrag(CreateDrag(Left));
            _view.Cards[1].OnDrag(CreateDrag(Left * 2f));
            float afterDrag = content.anchoredPosition.x;
            _view.Cards[1].OnEndDrag(CreateDrag(Left * 2f));

            // Assert
            Assert.Less(afterDrag, start, "The row did not follow the finger.");
            CollectionAssert.IsEmpty(log.Starts);
            CollectionAssert.IsEmpty(log.Moves);
            CollectionAssert.IsEmpty(log.Ends);
        }

        [Test]
        public void Drag_CardUp_DoesNotScrollHand()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            RectTransform content = MakeLongRow();
            float start = content.anchoredPosition.x;

            // Act
            _view.Cards[1].OnBeginDrag(CreateDrag(Up));
            _view.Cards[1].OnDrag(CreateDrag(Left * 2f));

            // Assert
            Assert.AreEqual(start, content.anchoredPosition.x, 0.001f);
        }

        // The gesture is chosen once: a scroll that turns up is still a scroll.
        [Test]
        public void Drag_SidewaysAndThenUp_TakesNobody()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            DragLog log = ListenToDrags();

            // Act
            _view.Cards[1].OnBeginDrag(CreateDrag(Left));
            _view.Cards[1].OnDrag(CreateDrag(Up * 3f));
            _view.Cards[1].OnEndDrag(CreateDrag(Up * 3f));

            // Assert
            CollectionAssert.IsEmpty(log.Starts);
            CollectionAssert.IsEmpty(log.Ends);
        }

        // Without this every scroll of the hand would select the card under the finger.
        [Test]
        public void BeginDrag_AnyDirection_TurnsClickOff()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);

            foreach (Vector2 direction in new[] { Up, Left })
            {
                PointerEventData eventData = CreateDrag(direction);
                eventData.eligibleForClick = true;

                // Act
                _view.Cards[1].OnBeginDrag(eventData);
                _view.Cards[1].OnEndDrag(eventData);

                // Assert
                Assert.IsFalse(eventData.eligibleForClick, direction.ToString());
            }
        }

        // Two fingers on two cards: only the first card is taken.
        [Test]
        public void Drag_SecondFingerOnOtherCard_IsIgnored()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            DragLog log = ListenToDrags();
            _view.Cards[1].OnBeginDrag(CreateDrag(Up, 1));

            // Act
            _view.Cards[2].OnBeginDrag(CreateDrag(Up, 2));
            _view.Cards[2].OnDrag(CreateDrag(Up, 2));
            _view.Cards[2].OnEndDrag(CreateDrag(Up, 2));

            // Assert
            CollectionAssert.AreEqual(new[] { 2 }, log.Starts);
            CollectionAssert.IsEmpty(log.Moves);
            CollectionAssert.IsEmpty(log.Ends);
        }

        [Test]
        public void Drag_SecondFingerOnSameCard_IsIgnored()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            DragLog log = ListenToDrags();
            _view.Cards[1].OnBeginDrag(CreateDrag(Up, 1));

            // Act
            _view.Cards[1].OnBeginDrag(CreateDrag(Up, 2));
            _view.Cards[1].OnEndDrag(CreateDrag(Up, 2));

            // Assert
            CollectionAssert.AreEqual(new[] { 2 }, log.Starts);
            CollectionAssert.IsEmpty(log.Ends);
        }

        [Test]
        public void Drag_AfterEndOfOldDrag_OtherCardCanBeTaken()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            DragLog log = ListenToDrags();
            _view.Cards[1].OnBeginDrag(CreateDrag(Up));
            _view.Cards[1].OnEndDrag(CreateDrag(Up));

            // Act
            _view.Cards[2].OnBeginDrag(CreateDrag(Up));

            // Assert
            CollectionAssert.AreEqual(new[] { 2, 3 }, log.Starts);
        }

        // ---------- ContainsScreenPoint ----------

        // The hand is 200 x 100 with the center in (300, 200).
        [TestCase(300f, 200f, true)]
        [TestCase(201f, 151f, true)]
        [TestCase(399f, 249f, true)]
        [TestCase(199f, 200f, false)]
        [TestCase(401f, 200f, false)]
        [TestCase(300f, 149f, false)]
        [TestCase(300f, 251f, false)]
        public void ContainsScreenPoint_AnyPoint_TrueOnlyInsideHand(float x, float y, bool expected)
        {
            // Arrange
            RectTransform hand = (RectTransform)_view.transform;
            hand.sizeDelta = new Vector2(200f, 100f);
            hand.position = new Vector3(300f, 200f, 0f);

            // Act & Assert
            Assert.AreEqual(expected, _view.ContainsScreenPoint(new Vector2(x, y)));
        }

        // ---------- Mistakes ----------

        [Test]
        public void Show_PortraitNotInCatalog_ThrowsWithCharacterAndPortrait()
        {
            // Arrange
            LevelData level = CreateLevel(("lady", "name.lady", 0, 0), ("cook", "name.cook", 1, 2), ("maid", "name.maid", 2, 1));

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => _view.Show(level, level.Solution, _catalog));

            // Assert
            StringAssert.Contains("Character 2", exception.Message);
            StringAssert.Contains("'cook'", exception.Message);
        }

        [Test]
        public void Show_NoPrefab_ThrowsWithClearMessage()
        {
            // Arrange
            HandView view = CreateView(null);

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => view.Show(_level, _level.Solution, _catalog));

            // Assert
            Assert.AreEqual("Card Prefab is not assigned.", exception.Message);
        }

        // A card prefab with empty fields: a clear message, not a NullReferenceException.
        [Test]
        public void Show_PrefabWithEmptyFields_ThrowsWithFieldName()
        {
            // Arrange
            HandCardView brokenPrefab = new GameObject("Broken card", typeof(RectTransform)).AddComponent<HandCardView>();
            _created.Add(brokenPrefab.gameObject);
            HandView view = CreateView(brokenPrefab);

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => view.Show(_level, _level.Solution, _catalog));

            // Assert
            StringAssert.Contains("Button is not assigned.", exception.Message);
        }

        [Test]
        public void ShowLook_LookOfOtherCharacter_Throws()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);

            // Act
            var exception = Assert.Throws<ArgumentException>(
                () => _view.Cards[0].ShowLook(new HandCardLook(2, false, false, false)));

            // Assert
            Assert.AreEqual("look", exception.ParamName);
        }

        [Test]
        public void Show_NullLevel_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => _view.Show(null, _level.Solution, _catalog));
            Assert.AreEqual("level", exception.ParamName);
        }

        [Test]
        public void Show_NullPositions_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => _view.Show(_level, null, _catalog));
            Assert.AreEqual("positions", exception.ParamName);
        }

        [Test]
        public void Show_NullCatalog_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => _view.Show(_level, _level.Solution, null));
            Assert.AreEqual("catalog", exception.ParamName);
        }

        // ---------- ScrollToCard ----------
        // Outside Play Mode the row jumps at once: the animation itself is seen only in the game.

        [Test]
        public void ScrollToCard_HiddenCard_CardComesToMiddleOfHand()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            MakeLongRow();
            RectTransform card = PutCardInRow(2, 1500f);
            GetScrollRect().horizontalNormalizedPosition = 0f;

            // Act
            _view.ScrollToCard(3);

            // Assert
            (float handLeft, float handRight) = GetWorldEdges((RectTransform)_view.transform);
            (float cardLeft, float cardRight) = GetWorldEdges(card);

            Assert.AreEqual((handLeft + handRight) / 2f, (cardLeft + cardRight) / 2f, 0.01f);
        }

        // A card that is seen whole: the row must not jump without a reason.
        [Test]
        public void ScrollToCard_CardSeenWhole_RowStays()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);
            MakeLongRow();
            PutCardInRow(0, 50f);
            GetScrollRect().horizontalNormalizedPosition = 0f;

            // Act
            _view.ScrollToCard(1);

            // Assert
            Assert.AreEqual(0f, GetScrollRect().horizontalNormalizedPosition, 0.0001f);
        }

        [Test]
        public void ScrollToCard_CharacterNotInHand_Throws()
        {
            // Arrange
            _view.Show(_level, new PlacementState(_level), _catalog);

            // Act
            var exception = Assert.Throws<ArgumentException>(() => _view.ScrollToCard(99));

            // Assert
            StringAssert.Contains("99", exception.Message);
        }

        // ---------- Helpers ----------

        private static void Tap(HandCardView card)
        {
            card.GetComponent<Button>().onClick.Invoke();
        }

        // The data that the EventSystem sends when the finger is "delta" away from the press.
        private static PointerEventData CreateDrag(Vector2 delta, int pointerId = 1)
        {
            return new PointerEventData(null)
            {
                pointerId = pointerId,
                pressPosition = PressPoint,
                position = PressPoint + delta
            };
        }

        // A row that is longer than the hand, so there is something to scroll.
        private RectTransform MakeLongRow()
        {
            RectTransform content = (RectTransform)_view.transform.Find("Content");
            ((RectTransform)_view.transform).sizeDelta = new Vector2(200f, 100f);
            content.sizeDelta = new Vector2(2000f, 100f);
            content.anchoredPosition = Vector2.zero;
            return content;
        }

        private ScrollRect GetScrollRect()
        {
            return _view.GetComponent<ScrollRect>();
        }

        // There is no layout group in the test, so the card is put by hand:
        // "left" units from the left edge of the row, 100 wide.
        private RectTransform PutCardInRow(int index, float left)
        {
            RectTransform card = (RectTransform)_view.Cards[index].transform;
            card.anchorMin = new Vector2(0f, 0.5f);
            card.anchorMax = new Vector2(0f, 0.5f);
            card.pivot = new Vector2(0f, 0.5f);
            card.sizeDelta = new Vector2(100f, 100f);
            card.anchoredPosition = new Vector2(left, 0f);
            return card;
        }

        private static (float left, float right) GetWorldEdges(RectTransform rectTransform)
        {
            Vector3[] corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);

            // 0 bottom left, 2 top right.
            return (corners[0].x, corners[2].x);
        }

        private sealed class DragLog
        {
            public readonly List<int> Starts = new List<int>();
            public readonly List<Vector2> Moves = new List<Vector2>();
            public readonly List<Vector2> Ends = new List<Vector2>();
        }

        private DragLog ListenToDrags()
        {
            DragLog log = new DragLog();
            _view.CardDragStarted += log.Starts.Add;
            _view.CardDragMoved += log.Moves.Add;
            _view.CardDragEnded += log.Ends.Add;
            return log;
        }

        private List<int?> ListenToSelection()
        {
            List<int?> events = new List<int?>();
            _view.SelectionChanged += id => events.Add(id);
            return events;
        }

        private Sprite GetCatalogSprite(string portraitId)
        {
            Assert.IsTrue(_catalog.TryGetSprite(portraitId, out Sprite sprite));
            return sprite;
        }

        // A 3 x 3 level of one room; character 1 is the victim.
        private static LevelData CreateLevel(params (string portraitId, string nameKey, int x, int y)[] characters)
        {
            CharacterData[] cast = new CharacterData[characters.Length];
            (int, int, int)[] solution = new (int, int, int)[characters.Length];

            for (int i = 0; i < characters.Length; i++)
            {
                int id = i + 1;
                CharacterRole role = id == 1 ? CharacterRole.Victim : CharacterRole.Suspect;
                cast[i] = new CharacterData(id, characters[i].nameKey, "bio", role, characters[i].portraitId);
                solution[i] = (id, characters[i].x, characters[i].y);
            }

            return new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithCharacters(cast)
                .WithSolution(solution)
                .Build();
        }

        // Like the hand in the scene: a ScrollRect with a Content row inside.
        // The fields are private, so we fill them like the Inspector does.
        private HandView CreateView(HandCardView prefab)
        {
            GameObject hand = new GameObject("Hand", typeof(RectTransform));
            _created.Add(hand);

            RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(hand.transform, false);

            ScrollRect scrollRect = hand.AddComponent<ScrollRect>();
            scrollRect.content = content;
            scrollRect.horizontal = true;
            scrollRect.vertical = false;

            HandView view = hand.AddComponent<HandView>();

            SerializedObject serializedView = new SerializedObject(view);
            serializedView.FindProperty("_cardPrefab").objectReferenceValue = prefab;
            serializedView.FindProperty("_content").objectReferenceValue = content;
            serializedView.FindProperty("_scrollRect").objectReferenceValue = scrollRect;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        private PortraitCatalog CreateCatalog(params string[] ids)
        {
            PortraitCatalog catalog = ScriptableObject.CreateInstance<PortraitCatalog>();
            catalog.name = "TestPortraits";
            _created.Add(catalog);

            SerializedObject serializedCatalog = new SerializedObject(catalog);
            SerializedProperty list = serializedCatalog.FindProperty("_entries");
            list.arraySize = ids.Length;

            for (int i = 0; i < ids.Length; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_id").stringValue = ids[i];
                entry.FindPropertyRelative("_sprite").objectReferenceValue = CreateSprite();
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        private Sprite CreateSprite()
        {
            Texture2D texture = new Texture2D(4, 4);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);

            _created.Add(sprite);
            _created.Add(texture);
            return sprite;
        }
    }
}
