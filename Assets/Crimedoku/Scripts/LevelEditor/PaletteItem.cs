using UnityEngine;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// One button of a Palette.
    /// </summary>
    public readonly struct PaletteItem<TKey>
    {
        // What the button chooses: a room id, an object type, a character id...
        public TKey Key { get; }
        public string Text { get; }
        public Color Color { get; }

        public PaletteItem(TKey key, string text, Color color)
        {
            Key = key;
            Text = text;
            Color = color;
        }
    }
}
