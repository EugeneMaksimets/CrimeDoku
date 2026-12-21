using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Level;
using Crimedoku.Presentation.Characters;
using UnityEngine;
using UnityEngine.UI;

namespace Crimedoku.Presentation.Hand
{
    /// <summary>
    /// The hand under the map: one row of character cards that the player scrolls with a swipe
    /// (ScrollRect), with a scrollbar under it to show that the row moves. Under the hand,
    /// at the very bottom of the screen, is the bar of buttons (Undo, Restart, Accuse, Hint):
    /// the thumb reaches the buttons more often than the hand.
    /// It keeps which character is selected: a tap on a card selects it, a second tap
    /// on the same card takes the selection off. How every card looks is decided
    /// in HandCards, here we only make the cards and pass the taps and drags.
    /// </summary>
    public sealed class HandView : MonoBehaviour
    {
        [SerializeField]
        private HandCardView _cardPrefab;

        // The row inside the ScrollRect: the cards are made here, a HorizontalLayoutGroup
        // puts them one after another, a ContentSizeFitter makes the row as long as the cards.
        [SerializeField]
        private RectTransform _content;

        // To start every level at the first card.
        [SerializeField]
        private ScrollRect _scrollRect;

        private readonly List<HandCardView> _cards = new List<HandCardView>();

        private IReadOnlyList<CharacterData> _characters = Array.Empty<CharacterData>();
        private ICharacterPositions _positions;

        // The card in the finger, null when no card is taken. With two fingers the player could
        // take two cards, but there is only one place for a dragged character.
        private HandCardView _draggedCard;

        public int? SelectedCharacterId { get; private set; }

        // The cards in the order of the hand, for the tests.
        public IReadOnlyList<HandCardView> Cards => _cards;

        // A new selected character, or null when nobody is selected.
        public event Action<int?> SelectionChanged;

        // The player has pulled the card of this character up from the hand.
        public event Action<int> CardDragStarted;

        // The points of the screen, like in MapTapArea.
        public event Action<Vector2> CardDragMoved;
        public event Action<Vector2> CardDragEnded;

        public void Show(LevelData level, ICharacterPositions positions, PortraitCatalog catalog)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (positions == null)
                throw new ArgumentNullException(nameof(positions));

            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));

            CheckFields();
            Clear();

            _characters = level.Characters;
            _positions = positions;
            SelectedCharacterId = null;

            foreach (CharacterData character in level.Characters)
            {
                HandCardView card = Instantiate(_cardPrefab, _content);
                card.name = $"Card {character.Id} ({character.PortraitId})";
                card.Init(character.Id, catalog.GetPortrait(character), CharacterNames.ToTemporaryText(character.NameKey), _scrollRect);
                card.Clicked += OnCardClicked;
                card.DragStarted += OnCardDragStarted;
                card.DragMoved += OnCardDragMoved;
                card.DragEnded += OnCardDragEnded;
                _cards.Add(card);
            }

            ShowLooks();
            _scrollRect.horizontalNormalizedPosition = 0f;
        }

        // After a move: who is on the map has changed, the cards are the same.
        public void Refresh(ICharacterPositions positions)
        {
            _positions = positions ?? throw new ArgumentNullException(nameof(positions));
            ShowLooks();
        }

        // Also for the map later: a tap on a token selects its character in the hand.
        public void Select(int? characterId)
        {
            if (characterId.HasValue && !HasCharacter(characterId.Value))
                throw new ArgumentException($"There is no character {characterId.Value} in the hand.", nameof(characterId));

            if (SelectedCharacterId == characterId)
                return;

            SelectedCharacterId = characterId;
            ShowLooks();
            SelectionChanged?.Invoke(characterId);
        }

        // The top edge of the hand in screen pixels from the bottom of the screen.
        // The camera keeps the map above it, so the hand and the buttons under it are both free. Works for a Screen Space - Overlay canvas,
        // where the world corners of a UI element are its screen points.
        public float GetTopOnScreen()
        {
            Canvas.ForceUpdateCanvases();

            Vector3[] corners = new Vector3[4];
            ((RectTransform)transform).GetWorldCorners(corners);

            // 0 bottom left, 1 top left, 2 top right, 3 bottom right.
            return corners[1].y;
        }

        // To know that the player has dropped a character on the hand.
        // The camera is null, because a Screen Space - Overlay canvas has no camera.
        public bool ContainsScreenPoint(Vector2 screenPoint)
        {
            return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screenPoint, null);
        }

        private void OnCardClicked(HandCardView card)
        {
            Select(SelectedCharacterId == card.CharacterId ? (int?)null : card.CharacterId);
        }

        private void OnCardDragStarted(HandCardView card)
        {
            if (_draggedCard != null)
                return;

            _draggedCard = card;
            CardDragStarted?.Invoke(card.CharacterId);
        }

        private void OnCardDragMoved(HandCardView card, Vector2 screenPoint)
        {
            if (card == _draggedCard)
                CardDragMoved?.Invoke(screenPoint);
        }

        private void OnCardDragEnded(HandCardView card, Vector2 screenPoint)
        {
            if (card != _draggedCard)
                return;

            _draggedCard = null;
            CardDragEnded?.Invoke(screenPoint);
        }

        private void ShowLooks()
        {
            if (_positions == null)
                return;

            IReadOnlyList<HandCardLook> looks = HandCards.Calculate(_characters, _positions, SelectedCharacterId);

            for (int i = 0; i < _cards.Count; i++)
                _cards[i].ShowLook(looks[i]);
        }

        private bool HasCharacter(int characterId)
        {
            foreach (CharacterData character in _characters)
            {
                if (character.Id == characterId)
                    return true;
            }

            return false;
        }

        private void CheckFields()
        {
            if (_cardPrefab == null)
                throw new InvalidOperationException("Card Prefab is not assigned.");

            if (_content == null)
                throw new InvalidOperationException("Content is not assigned.");

            if (_scrollRect == null)
                throw new InvalidOperationException("Scroll Rect is not assigned.");
        }

        private void Clear()
        {
            foreach (HandCardView card in _cards)
            {
                card.Clicked -= OnCardClicked;
                card.DragStarted -= OnCardDragStarted;
                card.DragMoved -= OnCardDragMoved;
                card.DragEnded -= OnCardDragEnded;
                Destroy(card.gameObject);
            }

            _cards.Clear();
            _draggedCard = null;
        }
    }
}
