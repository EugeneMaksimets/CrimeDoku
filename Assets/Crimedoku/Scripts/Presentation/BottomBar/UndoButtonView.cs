using System;
using UnityEngine;
using UnityEngine.UI;

namespace Crimedoku.Presentation.BottomBar
{
    /// <summary>
    /// The "Undo" button in the bottom bar. It only says that it was pressed
    /// and turns grey when there is nothing to undo.
    /// What the press does is decided by the one who listens to Clicked.
    /// </summary>
    public sealed class UndoButtonView : MonoBehaviour
    {
        [SerializeField]
        private Button _button;

        public event Action Clicked;

        // Not Awake: in EditMode tests Unity does not call Awake for a new object.
        public void Init()
        {
            if (_button == null)
                throw new InvalidOperationException("Undo Button is not assigned.");

            // A second Init must not subscribe twice, or one press would undo two moves.
            _button.onClick.RemoveListener(OnButtonClicked);
            _button.onClick.AddListener(OnButtonClicked);
        }

        // A grey button does not send onClick, so Clicked does not come either.
        public void SetAvailable(bool isAvailable)
        {
            if (_button == null)
                throw new InvalidOperationException("Undo Button is not assigned.");

            _button.interactable = isAvailable;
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
    }
}
