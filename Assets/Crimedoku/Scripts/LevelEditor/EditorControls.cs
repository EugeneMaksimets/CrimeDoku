using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Makes the small controls of the panels, so they look and work the same everywhere.
    /// </summary>
    public static class EditorControls
    {
        public static Label CreateHeader(string text)
        {
            Label header = new Label(text);
            header.style.unityFontStyleAndWeight = FontStyle.Bold;
            header.style.marginTop = 8;
            header.style.marginBottom = 2;

            return header;
        }

        public static Label CreateHelp(string text)
        {
            Label help = new Label(text);
            help.style.whiteSpace = WhiteSpace.Normal;
            help.style.opacity = 0.7f;
            help.style.marginBottom = 4;

            return help;
        }

        // isDelayed: the change comes after Enter or when the author leaves the field.
        // So one name is one step for Undo, not one step for every letter.
        public static TextField CreateText(string label, string value, Action<string> onChanged)
        {
            TextField field = new TextField(label) { isDelayed = true };
            field.SetValueWithoutNotify(value);
            field.RegisterValueChangedCallback(change => onChanged(change.newValue));

            return field;
        }

        // The current value is added to the list if it is not there: the level can have a mistake
        // (a clue about a deleted room), and the author must see what is in the level.
        public static PopupField<T> CreatePopup<T>(
            string label,
            IEnumerable<T> choices,
            T value,
            Func<T, string> getText,
            Action<T> onChanged)
        {
            List<T> items = choices.Distinct().ToList();

            if (!items.Contains(value))
                items.Insert(0, value);

            PopupField<T> popup = new PopupField<T>(label, items, value, getText, getText);
            popup.RegisterValueChangedCallback(change => onChanged(change.newValue));

            return popup;
        }
    }
}
