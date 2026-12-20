using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// A row of coloured buttons, and one of them is chosen: it has a white frame.
    /// The level editor uses it for the tools, rooms, object types and characters.
    /// </summary>
    public sealed class Palette<TKey> : VisualElement
    {
        private const float FrameWidth = 2f;

        private readonly Dictionary<TKey, Button> _buttons = new Dictionary<TKey, Button>();

        // The keys in the order of the buttons. A Dictionary does not promise any order.
        private List<TKey> _keys = new List<TKey>();

        // false = the list is empty, so nothing can be chosen.
        public bool HasSelection { get; private set; }

        // Look at HasSelection first.
        public TKey SelectedKey { get; private set; }

        // Only when the author clicks a button, not when the code calls Show or Select.
        public event Action Clicked;

        public Palette()
        {
            style.flexDirection = FlexDirection.Row;

            // Many buttons do not fit in one line.
            style.flexWrap = Wrap.Wrap;

            // The map below can shrink, the buttons can not.
            style.flexShrink = 0;
        }

        // The chosen item stays chosen if the new list has it too: after Undo the author
        // continues with the same room. If not, the first item is chosen.
        public void Show(IEnumerable<PaletteItem<TKey>> items)
        {
            // A broken level can have the same id twice. One button is enough.
            List<PaletteItem<TKey>> uniqueItems = items.GroupBy(item => item.Key).Select(group => group.First()).ToList();
            List<TKey> keys = uniqueItems.Select(item => item.Key).ToList();

            // If the keys are the same, the buttons stay, and only the texts change.
            // It is important when the author writes a name and then clicks a button here:
            // the name is applied first, and a new button would not get this click.
            if (!keys.SequenceEqual(_keys))
                CreateButtons(keys);

            foreach (PaletteItem<TKey> item in uniqueItems)
            {
                _buttons[item.Key].text = item.Text;
                _buttons[item.Key].style.backgroundColor = item.Color;
                _buttons[item.Key].style.color = item.TextColor;
            }

            if (_keys.Count == 0)
                HasSelection = false;
            else if (!HasSelection || !_buttons.ContainsKey(SelectedKey))
                Select(_keys[0]);
            else
                Select(SelectedKey);
        }

        public void Select(TKey key)
        {
            if (!_buttons.ContainsKey(key))
                throw new ArgumentException($"The palette has no item '{key}'.", nameof(key));

            SelectedKey = key;
            HasSelection = true;

            foreach (KeyValuePair<TKey, Button> pair in _buttons)
                SetFrame(pair.Value, pair.Value == _buttons[key] ? Color.white : Color.clear);
        }

        private void CreateButtons(List<TKey> keys)
        {
            Clear();
            _buttons.Clear();
            _keys = keys;

            foreach (TKey key in keys)
            {
                Button button = new Button(() =>
                {
                    Select(key);
                    Clicked?.Invoke();
                });

                // Every button has a frame, but only the chosen one is visible.
                // If we added it only there, the buttons would move on every click.
                button.style.borderTopWidth = FrameWidth;
                button.style.borderBottomWidth = FrameWidth;
                button.style.borderLeftWidth = FrameWidth;
                button.style.borderRightWidth = FrameWidth;

                _buttons.Add(key, button);
                Add(button);
            }
        }

        private static void SetFrame(Button button, Color color)
        {
            button.style.borderTopColor = color;
            button.style.borderBottomColor = color;
            button.style.borderLeftColor = color;
            button.style.borderRightColor = color;
        }
    }
}
