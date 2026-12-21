using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Moves;
using Crimedoku.Presentation.Characters;
using Crimedoku.Presentation.Hand;
using Crimedoku.Presentation.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.Placement
{
    /// <summary>
    /// Tests for PlacementController: what a tap on a cell of the map does.
    /// The hand is real, with the card prefab of the game. There are no tokens here:
    /// the controller only says that the board has changed (BoardChanged),
    /// and who draws the board is not its business.
    /// The level is 3 x 3: characters 1, 2 and 3, a table in (2, 2).
    /// </summary>
    [TestFixture]
    public class PlacementControllerTests
    {
        private const string CardPrefabPath = "Assets/Crimedoku/Prefabs/HandCard.prefab";

        private static readonly GridPosition FreeCell = new GridPosition(0, 1);
        private static readonly GridPosition OtherFreeCell = new GridPosition(1, 0);

        private readonly List<Object> _created = new List<Object>();

        private PlayerMoves _moves;
        private HandView _hand;
        private PlacementController _controller;
        private int _boardChangedCount;

        [SetUp]
        public void SetUp()
        {
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithBlockedCell(1, (2, 2))
                .WithCharacters(
                    new CharacterData(1, "name.lady", "bio", CharacterRole.Victim, "lady"),
                    new CharacterData(2, "name.butler", "bio", CharacterRole.Suspect, "butler"),
                    new CharacterData(3, "name.maid", "bio", CharacterRole.Suspect, "maid"))
                .Build();

            _moves = new PlayerMoves(level);
            _hand = CreateHand();
            _hand.Show(level, _moves.Placement, CreateCatalog("lady", "butler", "maid"));

            _controller = new PlacementController(_moves, _hand);
            _boardChangedCount = 0;
            _controller.BoardChanged += () => _boardChangedCount++;
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode.
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- Somebody is selected ----------

        [Test]
        public void OnCellTapped_SelectedAndFreeCell_PlacesCharacterAndClearsSelection()
        {
            // Arrange
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.IsNull(_hand.SelectedCharacterId);
            Assert.IsTrue(_hand.Cards[1].IsShownOnMap, "The hand was not refreshed.");
            Assert.AreEqual(1, _boardChangedCount);
        }

        // The listener draws the board at once, so the move must be done before the event.
        [Test]
        public void OnCellTapped_SelectedAndFreeCell_EventComesAfterMove()
        {
            // Arrange
            bool isPlacedInEvent = false;
            _controller.BoardChanged += () => isPlacedInEvent = !_moves.Placement.IsInHand(2);
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            Assert.IsTrue(isPlacedInEvent);
        }

        [Test]
        public void OnCellTapped_SelectedStandsOnMap_MovesToNewCell()
        {
            // Arrange
            _moves.Place(2, FreeCell);
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(OtherFreeCell);

            // Assert
            AssertStandsAt(2, OtherFreeCell);
            Assert.IsFalse(_moves.Placement.TryGetCharacterAt(FreeCell, out _), "The old cell is not free.");
            Assert.AreEqual(1, _boardChangedCount);
        }

        [Test]
        public void OnCellTapped_SelectedAndCellOfOther_OtherGoesToHand()
        {
            // Arrange
            _moves.Place(3, FreeCell);
            _hand.Refresh(_moves.Placement);
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.IsTrue(_moves.Placement.IsInHand(3));
            Assert.IsTrue(_hand.Cards[1].IsShownOnMap);
            Assert.IsFalse(_hand.Cards[2].IsShownOnMap);
            Assert.IsNull(_hand.SelectedCharacterId);
            Assert.AreEqual(1, _boardChangedCount);
        }

        [Test]
        public void OnCellTapped_SelectedAndOwnCell_OnlyClearsSelection()
        {
            // Arrange
            _moves.Place(2, FreeCell);
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.IsNull(_hand.SelectedCharacterId);

            // One Undo takes back the first move, so the tap did not add an empty one.
            _moves.Undo();
            Assert.IsTrue(_moves.Placement.IsInHand(2));
        }

        // The player missed: the selection stays, so the next tap can be right.
        [TestCase(2, 2)] // The table.
        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(3, 0)]
        [TestCase(0, 3)]
        public void OnCellTapped_SelectedAndWrongCell_NothingChanges(int x, int y)
        {
            // Arrange
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(new GridPosition(x, y));

            // Assert
            Assert.IsTrue(_moves.Placement.IsInHand(2));
            Assert.AreEqual(2, _hand.SelectedCharacterId);
            Assert.IsFalse(_moves.CanUndo);
            Assert.AreEqual(0, _boardChangedCount);
        }

        // ---------- Nobody is selected ----------

        [Test]
        public void OnCellTapped_NobodySelectedAndCharacterOnCell_SelectsIt()
        {
            // Arrange
            _moves.Place(3, FreeCell);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            Assert.AreEqual(3, _hand.SelectedCharacterId);
            AssertStandsAt(3, FreeCell);
            Assert.AreEqual(0, _boardChangedCount);
        }

        [TestCase(0, 1)]
        [TestCase(2, 2)] // The table.
        [TestCase(-1, 0)]
        public void OnCellTapped_NobodySelectedAndNobodyOnCell_NothingChanges(int x, int y)
        {
            // Act
            _controller.OnCellTapped(new GridPosition(x, y));

            // Assert
            Assert.IsNull(_hand.SelectedCharacterId);
            Assert.AreEqual(0, _moves.Placement.PlacedCount);
            Assert.AreEqual(0, _boardChangedCount);
        }

        // ---------- Several taps ----------

        // The selection is off after a move, so the next tap must not move the same character.
        [Test]
        public void OnCellTapped_SecondTapAfterMove_DoesNotMoveCharacterAgain()
        {
            // Arrange
            _hand.Select(2);
            _controller.OnCellTapped(FreeCell);

            // Act
            _controller.OnCellTapped(OtherFreeCell);

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.AreEqual(1, _boardChangedCount);
        }

        // Without the hand: a tap on the token takes the character, the next tap puts it down.
        [Test]
        public void OnCellTapped_TokenAndThenFreeCell_MovesCharacter()
        {
            // Arrange
            _moves.Place(2, FreeCell);

            // Act
            _controller.OnCellTapped(FreeCell);
            _controller.OnCellTapped(OtherFreeCell);

            // Assert
            AssertStandsAt(2, OtherFreeCell);
            Assert.IsNull(_hand.SelectedCharacterId);
        }

        // ---------- Mistakes ----------

        // An event without listeners is null, so it needs "?.".
        [Test]
        public void OnCellTapped_NobodyListensToEvent_DoesNotThrow()
        {
            // Arrange
            PlacementController controller = new PlacementController(_moves, _hand);
            _hand.Select(2);

            // Act & Assert
            Assert.DoesNotThrow(() => controller.OnCellTapped(FreeCell));
            AssertStandsAt(2, FreeCell);
        }

        [Test]
        public void Constructor_NullMoves_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new PlacementController(null, _hand));
            Assert.AreEqual("playerMoves", exception.ParamName);
        }

        [Test]
        public void Constructor_NullHand_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new PlacementController(_moves, null));
            Assert.AreEqual("handView", exception.ParamName);
        }

        // ---------- Helpers ----------

        private void AssertStandsAt(int characterId, GridPosition expected)
        {
            Assert.IsTrue(_moves.Placement.TryGetPosition(characterId, out GridPosition position), $"Character {characterId} is in the hand.");
            Assert.AreEqual(expected, position);
        }

        // The fields are private, so we fill them like the Inspector does.
        private HandView CreateHand()
        {
            HandCardView cardPrefab = AssetDatabase.LoadAssetAtPath<HandCardView>(CardPrefabPath);
            Assert.IsTrue(cardPrefab != null, $"There is no prefab with a HandCardView at {CardPrefabPath}.");

            GameObject hand = new GameObject("Hand", typeof(RectTransform));
            _created.Add(hand);

            RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(hand.transform, false);

            ScrollRect scrollRect = hand.AddComponent<ScrollRect>();
            scrollRect.content = content;

            HandView view = hand.AddComponent<HandView>();

            SerializedObject serializedView = new SerializedObject(view);
            serializedView.FindProperty("_cardPrefab").objectReferenceValue = cardPrefab;
            serializedView.FindProperty("_content").objectReferenceValue = content;
            serializedView.FindProperty("_scrollRect").objectReferenceValue = scrollRect;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        private PortraitCatalog CreateCatalog(params string[] ids)
        {
            PortraitCatalog catalog = ScriptableObject.CreateInstance<PortraitCatalog>();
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
