using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crimedoku.Presentation.Hand
{
    /// <summary>
    /// One card of the hand: the portrait in the oval gold frame and the name on the brass plate.
    /// It only shows what it is told (HandCardLook) and reports a tap; what a tap means
    /// is decided by HandView.
    /// </summary>
    public sealed class HandCardView : MonoBehaviour
    {
        // A tap on the card. Inside a ScrollRect a swipe does not count as a tap:
        // the Button gets no click when the finger moves to scroll the hand.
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

        // The card of a character on the map gets darker, but not transparent: through
        // a transparent frame the player would see the corners of the square portrait.
        // Not black: the player must still see who it is, and can select the card.
        [SerializeField]
        private Color _onMapTint = new Color(0.5f, 0.46f, 0.46f);

        public int CharacterId { get; private set; }

        // What the card shows now, for the tests and for the hand.
        public bool IsShownSelected => _selection.activeSelf;
        public bool IsShownOnMap { get; private set; }
        public bool IsShownVictim => _victimMark.activeSelf;
        public Sprite Portrait => _portrait.sprite;
        public string NameText => _name.text;

        public event Action<HandCardView> Clicked;

        // Called once, right after the card is made. Not in Awake: in Edit Mode (tests)
        // Unity does not call Awake for a new copy of a prefab.
        public void Init(int characterId, Sprite portrait, string displayName)
        {
            CheckFields();

            if (portrait == null)
                throw new ArgumentNullException(nameof(portrait));

            CharacterId = characterId;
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

            IsShownOnMap = look.IsOnMap;
            Color tint = look.IsOnMap ? _onMapTint : Color.white;
            _portrait.color = tint;
            _frame.color = tint;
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
        }
    }
}
