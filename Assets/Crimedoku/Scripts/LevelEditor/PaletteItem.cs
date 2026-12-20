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

        // The colour of the text: white for most buttons. A different colour shows a state,
        // for example a character that already has a cell in the solution.
        public Color TextColor { get; }

        public PaletteItem(TKey key, string text, Color color)
            : this(key, text, color, Color.white)
        {
        }

        public PaletteItem(TKey key, string text, Color color, Color textColor)
        {
            Key = key;
            Text = text;
            Color = color;
            TextColor = textColor;
        }
    }
}
