using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crimedoku.Presentation.BottomBar
{
    /// <summary>
    /// The "Accuse" button in the bottom bar. It shows the name of the suspect
    /// or turns grey when there is nobody to accuse, and says that it was pressed.
    /// Who the suspect is and what the press does is decided by others.
    /// The handcuffs are a separate picture, so later they can be animated.
    /// </summary>
    public sealed class AccuseButtonView : MonoBehaviour
    {
        // A format, not "word + name": in other languages the name can stand in another
        // place of the sentence. Later these texts go to the translations.
        private const string AccuseTextFormat = "Accuse {0}";
        private const string NoSuspectText = "Nobody to accuse";

        [SerializeField]
        private Button _button;

        [SerializeField]
        private TMP_Text _label;

        [SerializeField]
        private Image _handcuffs;

        // The colors from the scene. They are taken before the first change,
        // so the grey text and handcuffs can always come back to them.
        private bool _hasNormalColors;
        private Color _labelNormalColor;
        private Color _handcuffsNormalColor;

        public event Action Clicked;

        // For the tests: they check what the player sees.
        public string LabelText => _label.text;
        public bool IsAvailable => _button.interactable;
        public Color LabelColor => _label.color;
        public Color HandcuffsColor => _handcuffs.color;

        // Not Awake: in EditMode tests Unity does not call Awake for a new object.
        public void Init()
        {
            ThrowIfNotAssigned();

            // A second Init must not subscribe twice, or one press would accuse twice.
            _button.onClick.RemoveListener(OnButtonClicked);
            _button.onClick.AddListener(OnButtonClicked);
        }

        public void ShowSuspect(string name)
        {
            ThrowIfNotAssigned();

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Name cannot be empty", nameof(name));

            _button.interactable = true;
            _label.text = string.Format(AccuseTextFormat, name);
            SetDimmed(false);
        }

        // A grey button does not send onClick, so Clicked does not come either.
        // The old name is removed: that character is not the suspect any more.
        public void SetUnavailable()
        {
            ThrowIfNotAssigned();

            _button.interactable = false;
            _label.text = NoSuspectText;
            SetDimmed(true);
        }

        private void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(OnButtonClicked);
        }

        private void OnButtonClicked()
        {
            Clicked?.Invoke();
        }

        // The button greys only its Target Graphic (the plate), not the text and
        // the handcuffs. They take the same Disabled Color, so all is tuned in one place.
        private void SetDimmed(bool isDimmed)
        {
            if (!_hasNormalColors)
            {
                _labelNormalColor = _label.color;
                _handcuffsNormalColor = _handcuffs.color;
                _hasNormalColors = true;
            }

            ColorBlock colors = _button.colors;
            Color tint = isDimmed ? colors.disabledColor * colors.colorMultiplier : Color.white;

            _label.color = _labelNormalColor * tint;
            _handcuffs.color = _handcuffsNormalColor * tint;
        }

        private void ThrowIfNotAssigned()
        {
            if (_button == null)
                throw new InvalidOperationException("Accuse Button is not assigned.");

            if (_label == null)
                throw new InvalidOperationException("Accuse Label is not assigned.");

            if (_handcuffs == null)
                throw new InvalidOperationException("Accuse Handcuffs is not assigned.");
        }
    }
}
