using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using UnityEngine;

namespace Crimedoku.Presentation.Characters
{
    /// <summary>
    /// All character portraits of a season: portrait id ("butler") -> picture.
    /// A character in a level file has only the id (CharacterData.PortraitId), the picture
    /// is here, so the rules of the game never depend on pictures.
    /// Every season (era) has its own portraits: a butler of 1910 and of 1970 look different.
    /// The list is filled by hand in the Inspector. Do not rename an id after the release:
    /// the level files use it.
    /// Mistakes in this asset (an empty id, a repeated id, no sprite) are not reported
    /// by the game: PortraitCatalogTests find them in the real asset. That every character
    /// of a level has a portrait of its season is checked in SeasonTests.
    /// </summary>
    [CreateAssetMenu(
        fileName = "PortraitCatalog",
        menuName = "Crimedoku/Portrait Catalog")]
    public sealed class PortraitCatalog : ScriptableObject
    {
        // One line of the list in the Inspector.
        // Private: only the catalog reads the lines, other code asks by id.
        [Serializable]
        private sealed class Entry
        {
            [SerializeField]
            private string _id;

            [SerializeField]
            private Sprite _sprite;

            public string Id => _id;
            public Sprite Sprite => _sprite;
        }

        [SerializeField]
        private List<Entry> _entries = new List<Entry>();

        // Made from _entries on the first call. Not saved by Unity (a Dictionary is not
        // serialized). null = must be made again.
        private Dictionary<string, Sprite> _spritesById;
        private IReadOnlyList<string> _portraitIds;

        /// <summary>Ids of all correct entries, in the order of the Inspector.</summary>
        public IReadOnlyList<string> PortraitIds
        {
            get
            {
                EnsureLookup();
                return _portraitIds;
            }
        }

        // The Inspector changed the list: forget the old lookup, the next call makes a new one.
        private void OnValidate()
        {
            _spritesById = null;
        }

        // false for null and for an id that is not here. Unlike floors there is no default
        // portrait: a stranger's face would make the player think it is another person.
        // The caller decides what to show, and SeasonTests make sure it never happens.
        public bool TryGetSprite(string portraitId, out Sprite sprite)
        {
            EnsureLookup();

            if (portraitId != null && _spritesById.TryGetValue(portraitId, out sprite))
                return true;

            sprite = null;
            return false;
        }

        // The portrait of a character that must be on the screen (a token, a card in the hand).
        // A character without a face would look like a stranger, so it is an error, not a gap.
        // SeasonTests check every level of the game, so this happens only with a broken season.
        public Sprite GetPortrait(CharacterData character)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));

            if (!TryGetSprite(character.PortraitId, out Sprite portrait))
            {
                throw new InvalidOperationException(
                    $"Character {character.Id} has the portrait '{character.PortraitId}', but it is not in {name}.");
            }

            return portrait;
        }

        private void EnsureLookup()
        {
            if (_spritesById != null)
                return;

            Dictionary<string, Sprite> spritesById = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            List<string> portraitIds = new List<string>();

            foreach (Entry entry in _entries)
            {
                // A broken entry is skipped, not thrown: one bad line must not stop
                // the whole game. The tests report it. For a repeated id the first entry wins.
                if (entry == null
                    || string.IsNullOrWhiteSpace(entry.Id)
                    || entry.Sprite == null
                    || spritesById.ContainsKey(entry.Id))
                {
                    continue;
                }

                spritesById.Add(entry.Id, entry.Sprite);
                portraitIds.Add(entry.Id);
            }

            _spritesById = spritesById;
            _portraitIds = portraitIds.AsReadOnly();
        }
    }
}
