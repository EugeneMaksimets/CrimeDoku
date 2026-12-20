using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crimedoku.Presentation.MapObjects
{
    /// <summary>
    /// The pictures of the objects of one season.
    /// A look is one object drawn in one style, maybe in several sizes:
    /// look "garden_bench" of type "bench" = a 2x1 picture + a 1x2 picture.
    /// One type can have several looks ("bench", "garden_bench", "marble_bench").
    /// A level object has a type, a size and maybe a look (MapObject.LookId);
    /// this catalog turns them into a picture.
    /// The size of a picture is not typed in: it is read from the picture itself
    /// (pixels / Pixels Per Unit), so it can never disagree with the picture.
    /// The list is filled by hand in the Inspector. Mistakes (an empty id, an unknown type,
    /// a picture that is not a whole number of cells) are not reported by the game:
    /// ObjectSpriteCatalogTests find them in the real assets.
    /// </summary>
    [CreateAssetMenu(fileName = "ObjectSpriteCatalog", menuName = "Crimedoku/Object Sprite Catalog")]
    public sealed class ObjectSpriteCatalog : ScriptableObject
    {
        // A picture of 1024 x 512 px with 512 Pixels Per Unit gives 2.0 x 1.0.
        // The tolerance only hides the float rounding, not a wrong picture.
        private const float SizeTolerance = 0.001f;

        // One line of the list in the Inspector.
        // Private: only the catalog reads the lines, other code asks by type, look and size.
        [Serializable]
        private sealed class Look
        {
            [SerializeField]
            private string _id;

            // The id of the type in ObjectTypeCatalog, for example "bench".
            [SerializeField]
            private string _objectType;

            // Pictures of different sizes. The size is taken from each picture.
            [SerializeField]
            private List<Sprite> _sprites = new List<Sprite>();

            // A flat thing on the floor (a rug, a pool): it has no height, so it casts no shadow.
            [SerializeField]
            private bool _flat;

            public string Id => _id;
            public string ObjectType => _objectType;
            public IReadOnlyList<Sprite> Sprites => _sprites;
            public bool Flat => _flat;
        }

        // A correct look after EnsureLookup: the broken pictures are already skipped.
        private sealed class LookData
        {
            public string Id { get; }
            public string ObjectType { get; }
            public Dictionary<Vector2Int, Sprite> SpritesBySize { get; } = new Dictionary<Vector2Int, Sprite>();

            public LookData(string id, string objectType)
            {
                Id = id;
                ObjectType = objectType;
            }
        }

        // The order matters: the first look of a type that has the size is the default one.
        [SerializeField]
        private List<Look> _looks = new List<Look>();

        // Made from _looks on the first call, like in FloorCatalog. null = must be made again.
        private Dictionary<string, LookData> _looksById;
        private Dictionary<string, List<LookData>> _looksByType;
        private HashSet<Sprite> _flatSprites;

        // The Inspector changed the list: forget the old lookup, the next call makes a new one.
        private void OnValidate()
        {
            _looksById = null;
            _looksByType = null;
            _flatSprites = null;
        }

        /// <summary>
        /// The size of a picture in cells (1 cell = 1 unit), for example 2 x 1.
        /// false for a picture that is not a whole number of cells:
        /// a wrong Pixels Per Unit or a wrong size of the file.
        /// </summary>
        public static bool TryGetCellSize(Sprite sprite, out Vector2Int size)
        {
            size = Vector2Int.zero;

            if (sprite == null)
                return false;

            float width = sprite.rect.width / sprite.pixelsPerUnit;
            float height = sprite.rect.height / sprite.pixelsPerUnit;
            int cellsWide = Mathf.RoundToInt(width);
            int cellsHigh = Mathf.RoundToInt(height);

            if (cellsWide < 1 || cellsHigh < 1
                || Mathf.Abs(width - cellsWide) > SizeTolerance
                || Mathf.Abs(height - cellsHigh) > SizeTolerance)
            {
                return false;
            }

            size = new Vector2Int(cellsWide, cellsHigh);
            return true;
        }

        /// <summary>
        /// Ids of the looks of a type that have a picture of this size, in the order
        /// of the Inspector. The first one is the default look. The level editor shows this list.
        /// </summary>
        public IReadOnlyList<string> GetLookIds(string objectTypeId, int width, int height)
        {
            EnsureLookup();

            List<string> result = new List<string>();

            if (objectTypeId == null || !_looksByType.TryGetValue(objectTypeId, out List<LookData> looks))
                return result;

            Vector2Int size = new Vector2Int(width, height);

            foreach (LookData look in looks)
            {
                if (look.SpritesBySize.ContainsKey(size))
                    result.Add(look.Id);
            }

            return result;
        }

        /// <summary>
        /// The picture for an object of this type and size.
        /// 1. The look lookId, if it is a look of this type and has this size.
        /// 2. Otherwise the first look of the type that has this size: an object without
        ///    a look, or with a look of another season, is still drawn with a real picture.
        /// false = the season has no picture of this size for the type at all;
        /// the caller draws a placeholder.
        /// </summary>
        public bool TryGetSprite(string objectTypeId, string lookId, int width, int height, out Sprite sprite)
        {
            EnsureLookup();

            Vector2Int size = new Vector2Int(width, height);

            if (lookId != null
                && _looksById.TryGetValue(lookId, out LookData chosen)
                && chosen.ObjectType == objectTypeId
                && chosen.SpritesBySize.TryGetValue(size, out sprite))
            {
                return true;
            }

            if (objectTypeId != null && _looksByType.TryGetValue(objectTypeId, out List<LookData> looks))
            {
                foreach (LookData look in looks)
                {
                    if (look.SpritesBySize.TryGetValue(size, out sprite))
                        return true;
                }
            }

            sprite = null;
            return false;
        }

        /// <summary>
        /// true for a picture of a flat look (a rug, a pool): MapObjectsView draws no shadow under it.
        /// By the picture, not by the type: one type can have a flat look and a high one.
        /// </summary>
        public bool IsFlat(Sprite sprite)
        {
            EnsureLookup();

            return sprite != null && _flatSprites.Contains(sprite);
        }

        private void EnsureLookup()
        {
            if (_looksById != null)
                return;

            Dictionary<string, LookData> looksById = new Dictionary<string, LookData>(StringComparer.Ordinal);
            Dictionary<string, List<LookData>> looksByType = new Dictionary<string, List<LookData>>(StringComparer.Ordinal);
            HashSet<Sprite> flatSprites = new HashSet<Sprite>();

            foreach (Look look in _looks)
            {
                // A broken look is skipped, not thrown: Unity loads this asset when the game
                // starts, and one bad line must not stop the whole game. The tests report it.
                // For a repeated id the first look wins.
                if (look == null
                    || string.IsNullOrWhiteSpace(look.Id)
                    || string.IsNullOrWhiteSpace(look.ObjectType)
                    || looksById.ContainsKey(look.Id))
                {
                    continue;
                }

                LookData data = new LookData(look.Id, look.ObjectType);

                foreach (Sprite sprite in look.Sprites)
                {
                    // An empty slot, a picture that is not whole cells, or a second picture
                    // of the same size: skipped, the first picture of a size wins.
                    if (TryGetCellSize(sprite, out Vector2Int size) && !data.SpritesBySize.ContainsKey(size))
                    {
                        data.SpritesBySize.Add(size, sprite);

                        if (look.Flat)
                            flatSprites.Add(sprite);
                    }
                }

                looksById.Add(data.Id, data);

                if (!looksByType.TryGetValue(data.ObjectType, out List<LookData> looksOfType))
                {
                    looksOfType = new List<LookData>();
                    looksByType.Add(data.ObjectType, looksOfType);
                }

                looksOfType.Add(data);
            }

            _looksById = looksById;
            _looksByType = looksByType;
            _flatSprites = flatSprites;
        }
    }
}
