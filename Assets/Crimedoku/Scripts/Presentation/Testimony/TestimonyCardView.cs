using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Level;
using Crimedoku.Presentation.Characters;
using Crimedoku.Presentation.Hand;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crimedoku.Presentation.Testimony
{
    /// <summary>
    /// The testimony card under the map: the portrait, the name and the sentence
    /// of one character (TestimonyText). If the sentence is too long for the card,
    /// it ends with "..." and the "more" button appears.
    /// It does not decide whom to show: the one who calls ShowCharacter does.
    /// It does not open the list itself: it only says which button was pressed (ListRequested).
    /// </summary>
    public sealed class TestimonyCardView : MonoBehaviour
    {
        [SerializeField]
        private Image _portrait;

        // On only for the victim, like on the hand card: the black ribbon in the top-right
        // corner of the card and the drops of blood on the left. One object for all of them:
        // they are switched on and off together. Not on the round portrait: a corner ribbon
        // looks crooked on a circle.
        [SerializeField]
        private GameObject _victimMark;

        [SerializeField]
        private TMP_Text _name;

        // The scene sets how the sentence is cut: word wrap, "..." at the end and
        // the height of 3 lines. The script only reads if the sentence was cut.
        [SerializeField]
        private TMP_Text _testimony;

        // Seen only when the sentence does not fit: it opens the list on this character.
        [SerializeField]
        private Button _moreButton;

        // The scroll button, always seen: it opens the list of all testimonies.
        [SerializeField]
        private Button _listButton;

        private LevelData _level;
        private PortraitCatalog _catalog;

        // null until Show: the card shows nobody yet.
        public int? CharacterId { get; private set; }

        // What the card shows now, for the tests.
        public string NameText => _name.text;
        public string BodyText => _testimony.text;
        public Sprite Portrait => _portrait.sprite;
        public bool IsVictimShown => _victimMark.activeSelf;
        public bool IsMoreShown => _moreButton.gameObject.activeSelf;

        // The id of the character to open the list on ("more"),
        // or null to open the list from the top (the scroll button).
        public event Action<int?> ListRequested;

        // Not Awake: in EditMode tests Unity does not call Awake for a new object.
        public void Init()
        {
            if (_portrait == null)
                throw new InvalidOperationException("Portrait is not assigned.");

            if (_victimMark == null)
                throw new InvalidOperationException("Victim Mark is not assigned.");

            if (_name == null)
                throw new InvalidOperationException("Name is not assigned.");

            if (_testimony == null)
                throw new InvalidOperationException("Testimony is not assigned.");

            if (_moreButton == null)
                throw new InvalidOperationException("More Button is not assigned.");

            if (_listButton == null)
                throw new InvalidOperationException("List Button is not assigned.");

            // A second Init must not subscribe twice, or one press would open the list twice.
            _listButton.onClick.RemoveListener(OnListButtonClicked);
            _moreButton.onClick.RemoveListener(OnMoreButtonClicked);

            _listButton.onClick.AddListener(OnListButtonClicked);
            _moreButton.onClick.AddListener(OnMoreButtonClicked);
        }

        // Starts with the first character of the level: the hand has the same order,
        // so the card and the first card of the hand agree.
        public void Show(LevelData level, PortraitCatalog catalog)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));

            // Checked before the level is kept, so a broken level does not replace a good one.
            if (level.Characters.Count == 0)
                throw new ArgumentException("Level has no characters.", nameof(level));

            _level = level;
            _catalog = catalog;

            ShowCharacter(level.Characters[0].Id);
        }

        public void ShowCharacter(int characterId)
        {
            if (_level == null)
                throw new InvalidOperationException("Call Show before ShowCharacter.");

            if (!_level.TryGetCharacter(characterId, out CharacterData character))
                throw new InvalidOperationException($"Character {characterId} is not in the level.");

            // Everything is found first and only then shown: if something throws,
            // the card still shows the old character whole, not half of the old one.
            Sprite portrait = _catalog.GetPortrait(character);
            string characterName = CharacterNames.ToTemporaryText(character.NameKey);
            string testimony = TestimonyText.ToTemporaryText(_level, characterId);

            _portrait.sprite = portrait;
            _name.text = characterName;
            _testimony.text = testimony;
            _victimMark.SetActive(character.Role == CharacterRole.Victim);
            CharacterId = characterId;

            // TMP counts the lines only before it draws the next frame. Without ForceMeshUpdate
            // isTextOverflowing would be about the old sentence. SetActive with the answer
            // both shows and hides the button, so it never stays from a long sentence.
            _testimony.ForceMeshUpdate();
            _moreButton.gameObject.SetActive(_testimony.isTextOverflowing);
        }

        private void OnDestroy()
        {
            if (_listButton != null)
                _listButton.onClick.RemoveListener(OnListButtonClicked);

            if (_moreButton != null)
                _moreButton.onClick.RemoveListener(OnMoreButtonClicked);
        }

        private void OnListButtonClicked()
        {
            ListRequested?.Invoke(null);
        }

        // Without a character "more" would open the list from the top, like the scroll button,
        // and nobody would see the mistake.
        private void OnMoreButtonClicked()
        {
            if (CharacterId == null)
                return;

            ListRequested?.Invoke(CharacterId);
        }
    }
}
