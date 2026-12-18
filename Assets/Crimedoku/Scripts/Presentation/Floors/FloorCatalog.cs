using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crimedoku.Presentation.Floors
{
    /// <summary>
    /// All floor pictures of the game: floor id ("dark_brown_oak") -> sprite.
    /// A room in a level file has only the id (RoomInfo.FloorId), the picture is here,
    /// so the rules of the game never depend on pictures.
    /// Every season (era) has its own floor catalog, because every era has its own look
    /// A picture file that fits several eras is stored once,
    /// in Sprites/Floors, and the catalogs of these seasons both point to it.
    /// The list is filled by hand in the Inspector. Do not rename an id after the release:
    /// the level files use it.
    /// A room without a floor, or with an id that is not here, gets the default floor.
    /// Mistakes in this asset (an empty id, a repeated id, no sprite) are not reported
    /// by the game: FloorCatalogTests find them in the real asset.
    /// </summary>
    [CreateAssetMenu(
        fileName = "FloorCatalog",
        menuName = "Crimedoku/Floor Catalog")]
    public sealed class FloorCatalog : ScriptableObject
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

        // The id of one of the entries, not a sprite: so every picture is in one place.
        [SerializeField]
        private string _defaultFloorId = "dark_brown_oak";

        [SerializeField]
        private List<Entry> _entries = new List<Entry>();

        // Made from _entries on the first call, because GetSprite is called for every cell.
        // Not saved by Unity (a Dictionary is not serialized). null = must be made again.
        private Dictionary<string, Sprite> _spritesById;
        private IReadOnlyList<string> _floorIds;

        /// <summary>The floor of a room that has no floor of its own.</summary>
        public string DefaultFloorId => _defaultFloorId;

        /// <summary>Ids of all correct entries, in the order of the Inspector.</summary>
        public IReadOnlyList<string> FloorIds
        {
            get
            {
                EnsureLookup();
                return _floorIds;
            }
        }

        // The Inspector changed the list: forget the old lookup, the next call makes a new one.
        private void OnValidate()
        {
            _spritesById = null;
        }

        // null or an unknown id -> the default floor. The game must not break because of
        // a floor picture; the tests check that every floor of the levels is in the catalog.
        // No default floor is a broken catalog, so it is an exception, not an empty cell.
        public Sprite GetSprite(string floorId)
        {
            EnsureLookup();

            if (floorId != null && _spritesById.TryGetValue(floorId, out Sprite sprite))
                return sprite;

            if (_defaultFloorId != null && _spritesById.TryGetValue(_defaultFloorId, out Sprite defaultSprite))
                return defaultSprite;

            throw new InvalidOperationException(
                $"The default floor '{_defaultFloorId}' is not in the floor catalog '{name}'.");
        }

        private void EnsureLookup()
        {
            if (_spritesById != null)
                return;

            Dictionary<string, Sprite> spritesById = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            List<string> floorIds = new List<string>();

            foreach (Entry entry in _entries)
            {
                // A broken entry is skipped, not thrown: Unity loads this asset when the game
                // starts, and one bad line must not stop the whole game. The tests report it.
                // For a repeated id the first entry wins.
                if (entry == null
                    || string.IsNullOrWhiteSpace(entry.Id)
                    || entry.Sprite == null
                    || spritesById.ContainsKey(entry.Id))
                {
                    continue;
                }

                spritesById.Add(entry.Id, entry.Sprite);
                floorIds.Add(entry.Id);
            }

            _spritesById = spritesById;
            _floorIds = floorIds.AsReadOnly();
        }
    }
}
