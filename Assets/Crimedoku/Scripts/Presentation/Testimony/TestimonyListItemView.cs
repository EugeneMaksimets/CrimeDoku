using System;
using Crimedoku.Domain.Character;
using Crimedoku.Presentation.Hand;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crimedoku.Presentation.Testimony
{
    /// <summary>
    /// One row of the list of testimonies: the portrait, the name and the whole sentence
    /// of one character. The row does not look for the texts itself: TestimonyListView
    /// gives them, so the row and the card take the sentence from the same place.
    /// The height of the row comes from the layout of the prefab: a long sentence makes it taller.
    /// </summary>
    public sealed class TestimonyListItemView : MonoBehaviour
    {
        [SerializeField]
        private Image _portrait;

        // On only for the victim: a splash of blood at the bottom of the ring, as if it fell on the page.
        [SerializeField]
        private GameObject _victimMark;

        // The gold frame under the row of the character the list was opened on.
        [SerializeField]
        private GameObject _highlight;

        [SerializeField]
        private TMP_Text _name;

        // Word wrap and no "..." in the prefab: in the list the sentence is always whole.
        [SerializeField]
        private TMP_Text _testimony;

        // The list finds the row to open on by this id.
        public int CharacterId { get; private set; }

        // What the row shows now, for the tests.
        public string NameText => _name.text;
        public string BodyText => _testimony.text;
        public Sprite Portrait => _portrait.sprite;
        public bool IsVictimShown => _victimMark.activeSelf;
        public bool IsHighlighted => _highlight.activeSelf;

        public void Show(CharacterData character, string testimony, Sprite portrait)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));

            if (testimony == null)
                throw new ArgumentNullException(nameof(testimony));

            if (portrait == null)
                throw new ArgumentNullException(nameof(portrait));

            // A clear message for a broken prefab, not a NullReferenceException in the middle.
            if (_portrait == null)
                throw new InvalidOperationException("Portrait is not assigned.");

            if (_victimMark == null)
                throw new InvalidOperationException("Victim Mark is not assigned.");

            if (_highlight == null)
                throw new InvalidOperationException("Highlight is not assigned.");

            if (_name == null)
                throw new InvalidOperationException("Name is not assigned.");

            if (_testimony == null)
                throw new InvalidOperationException("Testimony is not assigned.");

            // Found before anything is changed: if the name throws, the row keeps the old character whole.
            string characterName = CharacterNames.ToTemporaryText(character.NameKey);

            CharacterId = character.Id;
            _name.text = characterName;
            _testimony.text = testimony;
            _portrait.sprite = portrait;
            _victimMark.SetActive(character.Role == CharacterRole.Victim);

            // A new row starts without the frame: only Open decides which row has it.
            _highlight.SetActive(false);
        }

        public void SetHighlighted(bool isHighlighted)
        {
            _highlight.SetActive(isHighlighted);
        }
    }
}
