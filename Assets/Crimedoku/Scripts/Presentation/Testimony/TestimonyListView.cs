using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Level;
using Crimedoku.Presentation.Characters;
using UnityEngine;
using UnityEngine.UI;

namespace Crimedoku.Presentation.Testimony
{
    /// <summary>
    /// The list of testimonies of all characters of the level, over the whole screen.
    /// The card under the map shows only one sentence and cuts a long one with "...":
    /// here every sentence is whole, one row for each character.
    /// The rows are made once for a level (Show), and Open only shows the list
    /// on the character of the card: its row gets the gold frame and is scrolled to the middle.
    /// It does not decide when to open: the one who listens to the card button calls Open.
    /// </summary>
    public sealed class TestimonyListView : MonoBehaviour
    {
        // One row of the list. Every character gets its own copy.
        [SerializeField]
        private TestimonyListItemView _itemPrefab;

        // The rows go here. Its layout puts them one under the other,
        // and its height grows with them, so the scroll knows how far it can go.
        [SerializeField]
        private RectTransform _content;

        [SerializeField]
        private ScrollRect _scrollRect;

        [SerializeField]
        private Button _closeButton;

        // The dark screen around the window. A tap next to the window closes the list too,
        // and the dimmer catches that tap, so the map under the list gets nothing.
        [SerializeField]
        private Button _dimmerButton;

        // In the order of the level: the same order as in the hand.
        private readonly List<TestimonyListItemView> _items = new List<TestimonyListItemView>();
        private bool _isInitialized;
        private bool _hasLevel;

        // Not Awake: in EditMode tests Unity does not call Awake for a new object.
        // And the list is switched off in the scene, so Awake would come only at the first Open.
        public void Init()
        {
            if (_itemPrefab == null)
                throw new InvalidOperationException($"{nameof(_itemPrefab)} is not assigned.");

            if (_content == null)
                throw new InvalidOperationException($"{nameof(_content)} is not assigned.");

            if (_scrollRect == null)
                throw new InvalidOperationException($"{nameof(_scrollRect)} is not assigned.");

            if (_closeButton == null)
                throw new InvalidOperationException($"{nameof(_closeButton)} is not assigned.");

            if (_dimmerButton == null)
                throw new InvalidOperationException($"{nameof(_dimmerButton)} is not assigned.");

            // A second Init must not subscribe twice.
            _closeButton.onClick.RemoveListener(Close);
            _closeButton.onClick.AddListener(Close);

            _dimmerButton.onClick.RemoveListener(Close);
            _dimmerButton.onClick.AddListener(Close);

            _isInitialized = true;
        }

        // Makes the rows of a new level. The list stays closed: it is opened by Open.
        public void Show(LevelData level, PortraitCatalog catalog)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));

            if (!_isInitialized)
                throw new InvalidOperationException($"{nameof(Init)} must be called before {nameof(Show)}.");

            // Everything is found first and only then the rows are changed: if a text
            // or a portrait throws, the list still shows the old level whole, not half of the new one.
            List<(CharacterData Character, string Testimony, Sprite Portrait)> rows =
                new List<(CharacterData Character, string Testimony, Sprite Portrait)>();

            foreach (CharacterData character in level.Characters)
                rows.Add((character, TestimonyText.ToTemporaryText(level, character.Id), catalog.GetPortrait(character)));

            ClearItems();

            foreach ((CharacterData character, string testimony, Sprite portrait) in rows)
            {
                TestimonyListItemView item = Instantiate(_itemPrefab, _content);
                item.Show(character, testimony, portrait);

                _items.Add(item);
            }

            _hasLevel = true;
        }

        // Opens the list on one character: the player sees its row first.
        public void Open(int characterId)
        {
            if (!_hasLevel)
                throw new InvalidOperationException("Testimony list has not been initialized with a level.");

            TestimonyListItemView selectedItem = null;

            foreach (TestimonyListItemView item in _items)
            {
                if (item.CharacterId == characterId)
                {
                    selectedItem = item;
                    break;
                }
            }

            // Checked before the list is switched on: a wrong id must not open an empty list.
            if (selectedItem == null)
                throw new InvalidOperationException($"Character with id {characterId} was not found in testimony list.");

            // First on, then scroll: a switched off layout does not count the sizes of the rows.
            gameObject.SetActive(true);

            foreach (TestimonyListItemView item in _items)
                item.SetHighlighted(item == selectedItem);

            ScrollTo(selectedItem);
        }

        // Switches off the dimmer and the window together: both are children of this object.
        public void Close()
        {
            gameObject.SetActive(false);
        }

        // Puts the middle of the row in the middle of the window, as close as the list can go:
        // the first rows stay at the top and the last ones at the bottom.
        private void ScrollTo(TestimonyListItemView item)
        {
            // A flick from the last opening can still move the list: it would take the list
            // away from the row right after we put it there.
            _scrollRect.StopMovement();

            // The rows were just switched on, so their heights are not counted yet.
            // Without this the scroll would use the old sizes of the content.
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);

            float viewportHeight = _scrollRect.viewport.rect.height;
            float contentHeight = _content.rect.height;

            // Everything fits in the window: there is nothing to scroll, the list starts from the top.
            if (contentHeight <= viewportHeight)
            {
                _scrollRect.verticalNormalizedPosition = 1f;
                return;
            }

            // The bounds are counted in the space of the content, so both numbers are from the same top.
            Bounds itemBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_content, item.transform);
            float itemCenterFromTop = _content.rect.yMax - itemBounds.center.y;

            float maxScroll = contentHeight - viewportHeight;

            // 1 is the top of the list and 0 is the bottom. Clamp: a row near an end
            // cannot stand in the middle, so the list stops at that end.
            _scrollRect.verticalNormalizedPosition = Mathf.Clamp01(1f - (itemCenterFromTop - viewportHeight * 0.5f) / maxScroll);
        }

        private void ClearItems()
        {
            foreach (TestimonyListItemView item in _items)
            {
                // A row can be destroyed already, for example together with the scene.
                if (item == null)
                    continue;

                // Off at once: Destroy waits for the end of the frame, and until then
                // the layout would still count the old row.
                item.gameObject.SetActive(false);

                // Destroy works only in Play Mode, the EditMode tests need DestroyImmediate.
                if (Application.isPlaying)
                    Destroy(item.gameObject);
                else
                    DestroyImmediate(item.gameObject);
            }

            _items.Clear();
            _hasLevel = false;
        }

        private void OnDestroy()
        {
            if (!_isInitialized)
                return;

            _closeButton.onClick.RemoveListener(Close);
            _dimmerButton.onClick.RemoveListener(Close);
        }
    }
}
