using System;
using UnityEngine;
using UnityEngine.UI;

namespace Crimedoku.Presentation.BottomBar
{
    /// <summary>
    /// The "Hint" button in the bottom bar. It only says that it was pressed.
    /// What the hint is and how it is shown is decided by the one who listens to Clicked.
    /// It never turns grey, even when everybody stands right: a grey button would tell
    /// the player that the solution is correct without "Accuse" and without losing a magnifier.
    /// </summary>
    public sealed class HintButtonView : MonoBehaviour
    {
        [SerializeField]
        private Button _button;

        public event Action Clicked;

        // Not Awake: in EditMode tests Unity does not call Awake for a new object.
        public void Init()
        {
            if (_button == null)
                throw new InvalidOperationException("Hint Button is not assigned.");

            // A second Init must not subscribe twice, or one press would give two hints.
            _button.onClick.RemoveListener(OnButtonClicked);
            _button.onClick.AddListener(OnButtonClicked);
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
