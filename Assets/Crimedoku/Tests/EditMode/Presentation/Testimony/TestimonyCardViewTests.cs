using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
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
    /// Tests for TestimonyCardView. The card is made in the test like in the scene:
    /// a canvas (TMP draws a text only under a canvas), the sentence 600 x 120
    /// with word wrap and "...", so 3 lines of size 32 fit in it.
    /// A press is made with OnPointerClick, like a real tap: a hidden button gets no press.
    /// The level is 3x3 with two rooms (where the characters stand does not matter here):
    ///     y=2   K K L
    ///     y=1   K K L
    ///     y=0   K K L
    ///          x=0 1 2
    /// Character 1 is the victim Victor (the first in the level), character 2 is Anna
    /// with one short clue, character 3 is "Person 4" with many clues: a long sentence.
    /// </summary>
    [TestFixture]
    public class TestimonyCardViewTests
    {
        private const int VictimId = 1;
        private const int AnnaId = 2;
        private const int PersonId = 3;
        private const int MissingId = 99;
        private const int KitchenId = 1;
        private const int LivingRoomId = 2;

        private const float TextWidth = 600f;
        private const float TextHeight = 120f;
        private const float FontSize = 32f;

        private static readonly string[] FieldNames =
        {
            "_portrait", "_victimMark", "_name", "_testimony", "_moreButton", "_listButton"
        };

        private readonly List<Object> _created = new List<Object>();

        private TestimonyCardView _view;
        private Button _moreButton;
        private Button _listButton;
        private LevelData _level;
        private PortraitCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _level = CreateLevel();
            _catalog = TestPortraits.CreateCatalog(_created, _level.Characters.Select(character => character.PortraitId));
            _view = CreateView(out _moreButton, out _listButton);
            _view.Init();
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The children go with the card.
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- Show ----------

        [Test]
        public void Show_NewLevel_ShowsTheFirstCharacter()
        {
            // Act
            _view.Show(_level, _catalog);

            // Assert
            Assert.AreEqual(VictimId, _view.CharacterId);
            Assert.AreEqual("Victor", _view.NameText);
        }

        [Test]
        public void CharacterId_BeforeShow_IsNull()
        {
            // Assert
            Assert.IsNull(_view.CharacterId);
        }

        // ---------- What the card shows ----------

        [Test]
        public void ShowCharacter_Suspect_ShowsNameAndSentence()
        {
            // Arrange
            _view.Show(_level, _catalog);

            // Act
            _view.ShowCharacter(AnnaId);

            // Assert
            Assert.AreEqual(AnnaId, _view.CharacterId);
            Assert.AreEqual("Anna", _view.NameText);
            Assert.AreEqual(TestimonyText.ToTemporaryText(_level, AnnaId), _view.BodyText);
            Assert.IsFalse(_view.IsVictimShown, "Only the victim has the ribbon.");
        }

        [Test]
        public void ShowCharacter_Victim_ShowsFixedSentenceAndRibbon()
        {
            // Arrange
            _view.Show(_level, _catalog);
            _view.ShowCharacter(AnnaId);

            // Act
            _view.ShowCharacter(VictimId);

            // Assert
            Assert.AreEqual("Was alone with the killer.", _view.BodyText);
            Assert.IsTrue(_view.IsVictimShown);
        }

        // The ribbon must not stay from the victim on the next character.
        [Test]
        public void ShowCharacter_SuspectAfterVictim_HidesRibbon()
        {
            // Arrange
            _view.Show(_level, _catalog);
            Assert.IsTrue(_view.IsVictimShown, "The test needs the victim first.");

            // Act
            _view.ShowCharacter(AnnaId);

            // Assert
            Assert.IsFalse(_view.IsVictimShown);
        }

        [Test]
        public void ShowCharacter_AnyCharacter_ShowsPortraitFromCatalog()
        {
            // Arrange
            _view.Show(_level, _catalog);
            _level.TryGetCharacter(PersonId, out CharacterData person);

            // Act
            _view.ShowCharacter(PersonId);

            // Assert
            Assert.AreSame(_catalog.GetPortrait(person), _view.Portrait);
        }

        // ---------- The "more" button ----------

        [Test]
        public void ShowCharacter_ShortSentence_HidesMore()
        {
            // Arrange
            _view.Show(_level, _catalog);

            // Act
            _view.ShowCharacter(AnnaId);

            // Assert
            Assert.IsFalse(_view.IsMoreShown);
        }

        [Test]
        public void ShowCharacter_LongSentence_ShowsMore()
        {
            // Arrange
            _view.Show(_level, _catalog);

            // Act
            _view.ShowCharacter(PersonId);

            // Assert
            Assert.IsTrue(_view.IsMoreShown, $"The sentence must not fit: \"{_view.BodyText}\".");
        }

        // The button must not stay from the long sentence of the last character.
        [Test]
        public void ShowCharacter_ShortAfterLong_HidesMore()
        {
            // Arrange
            _view.Show(_level, _catalog);
            _view.ShowCharacter(PersonId);
            Assert.IsTrue(_view.IsMoreShown, "The test needs a long sentence first.");

            // Act
            _view.ShowCharacter(AnnaId);

            // Assert
            Assert.IsFalse(_view.IsMoreShown);
        }

        // ---------- The buttons ----------

        [Test]
        public void MoreButton_Pressed_AsksListAtCharacter()
        {
            // Arrange
            _view.Show(_level, _catalog);
            _view.ShowCharacter(PersonId);
            List<int?> requests = ListenToRequests();

            // Act
            Press(_moreButton);

            // Assert
            CollectionAssert.AreEqual(new int?[] { PersonId }, requests);
        }

        [Test]
        public void ListButton_Pressed_AsksListFromTop()
        {
            // Arrange
            _view.Show(_level, _catalog);
            _view.ShowCharacter(PersonId);
            List<int?> requests = ListenToRequests();

            // Act
            Press(_listButton);

            // Assert
            CollectionAssert.AreEqual(new int?[] { null }, requests);
        }

        // Before Show the card has no character, so "more" has nobody to open the list on.
        [Test]
        public void MoreButton_PressedBeforeShow_AsksNothing()
        {
            // Arrange
            _moreButton.gameObject.SetActive(true);
            List<int?> requests = ListenToRequests();

            // Act
            Press(_moreButton);

            // Assert
            CollectionAssert.IsEmpty(requests);
        }

        [Test]
        public void Init_CalledTwice_SendsOneRequestPerPress()
        {
            // Arrange
            _view.Init();
            _view.Show(_level, _catalog);
            List<int?> requests = ListenToRequests();

            // Act
            Press(_listButton);

            // Assert
            Assert.AreEqual(1, requests.Count);
        }

        // ---------- Mistakes ----------

        [Test]
        public void ShowCharacter_BeforeShow_Throws()
        {
            // Act + Assert
            Assert.Throws<InvalidOperationException>(() => _view.ShowCharacter(AnnaId));
        }

        // The card must not show half of a character it does not know.
        [Test]
        public void ShowCharacter_UnknownCharacter_ThrowsAndKeepsOldCharacter()
        {
            // Arrange
            _view.Show(_level, _catalog);
            _view.ShowCharacter(AnnaId);

            // Act + Assert
            Assert.Throws<InvalidOperationException>(() => _view.ShowCharacter(MissingId));
            Assert.AreEqual(AnnaId, _view.CharacterId);
            Assert.AreEqual("Anna", _view.NameText);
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

        // A level without characters must not replace the level that the card shows.
        [Test]
        public void Show_LevelWithoutCharacters_ThrowsAndKeepsOldLevel()
        {
            // Arrange
            _view.Show(_level, _catalog);
            LevelData emptyLevel = new LevelBuilder(3, 3).WithCharacters().Build();

            // Act + Assert
            ArgumentException exception = Assert.Throws<ArgumentException>(() => _view.Show(emptyLevel, _catalog));
            Assert.AreEqual("level", exception.ParamName);
            Assert.DoesNotThrow(() => _view.ShowCharacter(AnnaId));
        }

        [TestCaseSource(nameof(FieldNames))]
        public void Init_FieldNotAssigned_Throws(string fieldName)
        {
            // Arrange
            TestimonyCardView view = CreateView(out _, out _);
            SerializedObject serializedView = new SerializedObject(view);
            serializedView.FindProperty(fieldName).objectReferenceValue = null;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            // Act + Assert
            Assert.Throws<InvalidOperationException>(() => view.Init());
        }

        // ---------- Helpers ----------

        private List<int?> ListenToRequests()
        {
            List<int?> requests = new List<int?>();
            _view.ListRequested += characterId => requests.Add(characterId);
            return requests;
        }

        // OnPointerClick does nothing for a hidden or switched off button, like a real tap.
        private static void Press(Button button)
        {
            button.OnPointerClick(new PointerEventData(null));
        }

        private static LevelData CreateLevel()
        {
            return new LevelBuilder(3, 3)
                .WithRoom(KitchenId, (0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2))
                .WithRoom(LivingRoomId, (2, 0), (2, 1), (2, 2))
                .WithRoomInfos(new RoomInfo(KitchenId, "room.kitchen"), new RoomInfo(LivingRoomId, "room.living_room"))
                .WithCharacters(
                    TestCharacters.CreateVictim(VictimId, "name.victor"),
                    TestCharacters.Create(AnnaId, "name.anna"),
                    TestCharacters.Create(PersonId, "name.person_4"))
                .WithoutDefaultClues()
                .WithClue(new InRoomClue(AnnaId, KitchenId))
                .WithClue(new InRoomClue(PersonId, LivingRoomId))
                .WithClue(new NotSameRoomAsClue(PersonId, AnnaId))
                .WithClue(new DirectionFromCharacterClue(PersonId, AnnaId, Direction.North))
                .WithClue(new NotNextToObjectClue(PersonId, "stove"))
                .WithClue(new NotOnObjectClue(PersonId, "sofa"))
                .WithClue(new MapSideClue(PersonId, Direction.East))
                .WithClue(new NotRoomCornerClue(PersonId, LivingRoomId))
                .WithClue(new MapEdgeClue(PersonId))
                .Build();
        }

        // The fields are private, so we fill them like the Inspector does.
        private TestimonyCardView CreateView(out Button moreButton, out Button listButton)
        {
            GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            _created.Add(canvasObject);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            GameObject card = CreateChild("TestimonyCard", canvasObject.transform);

            Image portrait = CreateChild("Portrait", card.transform).AddComponent<Image>();
            GameObject victimMark = CreateChild("VictimMark", card.transform);

            TMP_Text characterName = CreateChild("Name", card.transform).AddComponent<TextMeshProUGUI>();

            TMP_Text testimony = CreateChild("Text", card.transform).AddComponent<TextMeshProUGUI>();
            testimony.rectTransform.sizeDelta = new Vector2(TextWidth, TextHeight);
            testimony.fontSize = FontSize;
            testimony.textWrappingMode = TextWrappingModes.Normal;
            testimony.overflowMode = TextOverflowModes.Ellipsis;

            moreButton = CreateButton("MoreButton", card.transform);
            listButton = CreateButton("ListButton", card.transform);

            TestimonyCardView view = card.AddComponent<TestimonyCardView>();

            SerializedObject serializedView = new SerializedObject(view);
            serializedView.FindProperty("_portrait").objectReferenceValue = portrait;
            serializedView.FindProperty("_victimMark").objectReferenceValue = victimMark;
            serializedView.FindProperty("_name").objectReferenceValue = characterName;
            serializedView.FindProperty("_testimony").objectReferenceValue = testimony;
            serializedView.FindProperty("_moreButton").objectReferenceValue = moreButton;
            serializedView.FindProperty("_listButton").objectReferenceValue = listButton;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            return view;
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
