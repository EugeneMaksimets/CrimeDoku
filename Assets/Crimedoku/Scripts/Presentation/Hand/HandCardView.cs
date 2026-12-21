using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crimedoku.Presentation.Hand
{
    /// <summary>
    /// One card of the hand: the portrait in the oval gold frame and the name on the brass plate.
    /// It only shows what it is told (HandCardLook) and reports a tap and a drag; what they mean
    /// is decided by HandView.
    /// A drag up takes the card. A drag to the side must scroll the hand, but Unity gives a drag
    /// only to one object, and the card is closer to the finger than the ScrollRect.
    /// So the card gives such a drag to the ScrollRect itself.
    /// </summary>
    public sealed class HandCardView : MonoBehaviour,
        IInitializePotentialDragHandler,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler
    {
        // A tap on the card. After a drag the Button gets no click: see OnBeginDrag.
        [SerializeField]
        private Button _button;

        // The wood, the oval and the brass plate. It covers the corners of the square portrait.
        [SerializeField]
        private Image _frame;

        // Behind the frame: the portrait shows through the empty oval of the frame.
        [SerializeField]
        private Image _portrait;

        [SerializeField]
        private TMP_Text _name;

        // A gold glow around the card, on only when the card is selected.
        [SerializeField]
        private GameObject _selection;

        // A black ribbon in the corner, on only for the victim.
        [SerializeField]
        private GameObject _victimMark;

        // Drops of blood on the frame, on only for the victim. Two pictures (drips from the top,
        // a splatter on the left end of the name plate), so each can be moved in the prefab without new art.
        // On the left: the ribbon takes the top-right corner.
        [SerializeField]
        private GameObject _victimBlood;

        // The card of a character on the map gets darker, but not transparent: through
        // a transparent frame the player would see the corners of the square portrait.
        // Not black: the player must still see who it is, and can select the card.
        [SerializeField]
        private Color _onMapTint = new Color(0.5f, 0.46f, 0.46f);

        // Scrolls the hand. It is outside of the prefab, so HandView gives it in Init.
        private ScrollRect _scrollRect;

        // The finger that drags now, null when nobody drags. A second finger is ignored.
        private int? _dragPointerId;

        // true: this drag takes the card, false: it scrolls the hand. Decided once, at the start
        // of the drag: the finger can turn later, and the card must not jump back into the row.
        private bool _isTaken;

        public int CharacterId { get; private set; }

        // What the card shows now, for the tests and for the hand.
        public bool IsShownSelected => _selection.activeSelf;
        public bool IsShownOnMap { get; private set; }
        public bool IsShownVictim => _victimMark.activeSelf;
        public bool IsShownVictimBlood => _victimBlood.activeSelf;
        public Sprite Portrait => _portrait.sprite;
        public string NameText => _name.text;

        public event Action<HandCardView> Clicked;

        // Only when the card is taken. A scroll of the hand does not send these events.
        public event Action<HandCardView> DragStarted;

        // The point of the screen where the finger is now.
        public event Action<HandCardView, Vector2> DragMoved;

        // The point of the screen where the finger was lifted.
        public event Action<HandCardView, Vector2> DragEnded;

        // If the card is turned off in the middle of a drag, the end of the drag may never come.
        private void OnDisable()
        {
            _dragPointerId = null;
        }

        // Called once, right after the card is made. Not in Awake: in Edit Mode (tests)
        // Unity does not call Awake for a new copy of a prefab.
        public void Init(int characterId, Sprite portrait, string displayName, ScrollRect scrollRect)
        {
            CheckFields();

            if (portrait == null)
                throw new ArgumentNullException(nameof(portrait));

            if (scrollRect == null)
                throw new ArgumentNullException(nameof(scrollRect));

            CharacterId = characterId;
            _scrollRect = scrollRect;
            _portrait.sprite = portrait;
            _name.text = displayName;

            _button.onClick.RemoveListener(OnButtonClicked);
            _button.onClick.AddListener(OnButtonClicked);
        }

        public void ShowLook(HandCardLook look)
        {
            if (look.CharacterId != CharacterId)
                throw new ArgumentException($"The look is for character {look.CharacterId}, but the card is for {CharacterId}.", nameof(look));

            _selection.SetActive(look.IsSelected);
            _victimMark.SetActive(look.IsVictim);
            _victimBlood.SetActive(look.IsVictim);

            IsShownOnMap = look.IsOnMap;
            Color tint = look.IsOnMap ? _onMapTint : Color.white;
            _portrait.color = tint;
            _frame.color = tint;
        }

        // The finger is down, but there is no drag yet. The ScrollRect stops the row here
        // if it still rolls after the last swipe.
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            _scrollRect.OnInitializePotentialDrag(eventData);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            // The Button is on the same object, so Unity would also send a click after the drag,
            // and every scroll of the hand would select a card.
            eventData.eligibleForClick = false;

            if (_dragPointerId.HasValue)
                return;

            _dragPointerId = eventData.pointerId;
            _isTaken = HandDragDirection.IsTakingCard(eventData.position - eventData.pressPosition);

            if (_isTaken)
                DragStarted?.Invoke(this);
            else
                _scrollRect.OnBeginDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_dragPointerId != eventData.pointerId)
                return;

            if (_isTaken)
                DragMoved?.Invoke(this, eventData.position);
            else
                _scrollRect.OnDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_dragPointerId != eventData.pointerId)
                return;

            _dragPointerId = null;

            if (_isTaken)
                DragEnded?.Invoke(this, eventData.position);
            else
                _scrollRect.OnEndDrag(eventData);
        }

        private void OnButtonClicked()
        {
            Clicked?.Invoke(this);
        }

        // The fields come from the prefab, so an empty one is a mistake in the prefab.
        private void CheckFields()
        {
            if (_button == null)
                throw new InvalidOperationException($"{name}: Button is not assigned.");

            if (_frame == null)
                throw new InvalidOperationException($"{name}: Frame is not assigned.");

            if (_portrait == null)
                throw new InvalidOperationException($"{name}: Portrait is not assigned.");

            if (_name == null)
                throw new InvalidOperationException($"{name}: Name is not assigned.");

            if (_selection == null)
                throw new InvalidOperationException($"{name}: Selection is not assigned.");

            if (_victimMark == null)
                throw new InvalidOperationException($"{name}: Victim Mark is not assigned.");

            if (_victimBlood == null)
                throw new InvalidOperationException($"{name}: Victim Blood is not assigned.");
        }
    }
}
