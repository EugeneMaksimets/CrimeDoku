using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crimedoku.Presentation.Floors
{
    /// <summary>
    /// All floor pictures of the game: floor id ("dark_brown_oak") -> sprite and tone (dark or light).
    /// A room in a level file has only the id (RoomInfo.FloorId), the picture is here,
    /// so the rules of the game never depend on pictures.
    /// Every season (era) has its own floor catalog, because every era has its own look
    /// A picture file that fits several eras is stored once,
    /// in Sprites/Floors, and the catalogs of these seasons both point to it.
    /// The list is filled by hand in the Inspector. Do not rename an id after the release:
    /// the level files use it.
    /// A floor can have a second picture: then the cells take the two pictures in turn,
    /// like the black and white squares of a chessboard (GetSprite with a position).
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

            // Optional. For a chessboard: the picture of every second cell.
            [SerializeField]
            private Sprite _secondSprite;

            [SerializeField]
            private FloorTone _tone;

            public string Id => _id;
            public Sprite Sprite => _sprite;
            public Sprite SecondSprite => _secondSprite;
            public FloorTone Tone => _tone;
        }

        // The id of one of the entries, not a sprite: so every picture is in one place.
        [SerializeField]
        private string _defaultFloorId = "dark_brown_oak";

        [SerializeField]
        private List<Entry> _entries = new List<Entry>();

        // Made from _entries on the first call, because GetSprite is called for every cell.
        // Not saved by Unity (a Dictionary is not serialized). null = must be made again.
        private Dictionary<string, Entry> _entriesById;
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
            _entriesById = null;
        }

        // null or an unknown id -> the default floor. The game must not break because of
        // a floor picture; the tests check that every floor of the levels is in the catalog.
        // No default floor is a broken catalog, so it is an exception, not an empty cell.
        // The first picture of the floor: for a preview, like in the level editor.
        public Sprite GetSprite(string floorId)
        {
            return GetEntry(floorId).Sprite;
        }

        // The picture of the cell (x, y). A floor with a second picture gives it to the cells
        // where x + y is odd, so the two pictures make a chessboard: every neighbour of a cell
        // has the other picture, and the border of every cell is seen at once.
        // The position is on the whole map, not in the room, so two rooms with this floor
        // next to each other continue the same board.
        public Sprite GetSprite(string floorId, int x, int y)
        {
            Entry entry = GetEntry(floorId);
            bool secondCell = (x + y) % 2 != 0;

            return secondCell && entry.SecondSprite != null ? entry.SecondSprite : entry.Sprite;
        }

        // The same rules as GetSprite, so the tone always belongs to the picture on the screen.
        public FloorTone GetTone(string floorId)
        {
            return GetEntry(floorId).Tone;
        }

        private Entry GetEntry(string floorId)
        {
            EnsureLookup();

            if (floorId != null && _entriesById.TryGetValue(floorId, out Entry entry))
                return entry;

            if (_defaultFloorId != null && _entriesById.TryGetValue(_defaultFloorId, out Entry defaultEntry))
                return defaultEntry;

            throw new InvalidOperationException(
                $"The default floor '{_defaultFloorId}' is not in the floor catalog '{name}'.");
        }

        private void EnsureLookup()
        {
            if (_entriesById != null)
                return;

            Dictionary<string, Entry> entriesById = new Dictionary<string, Entry>(StringComparer.Ordinal);
            List<string> floorIds = new List<string>();

            foreach (Entry entry in _entries)
            {
                // A broken entry is skipped, not thrown: Unity loads this asset when the game
                // starts, and one bad line must not stop the whole game. The tests report it.
                // For a repeated id the first entry wins.
                if (entry == null
                    || string.IsNullOrWhiteSpace(entry.Id)
                    || entry.Sprite == null
                    || entriesById.ContainsKey(entry.Id))
                {
                    continue;
                }

                entriesById.Add(entry.Id, entry);
                floorIds.Add(entry.Id);
            }

            _entriesById = entriesById;
            _floorIds = floorIds.AsReadOnly();
        }
    }
}
