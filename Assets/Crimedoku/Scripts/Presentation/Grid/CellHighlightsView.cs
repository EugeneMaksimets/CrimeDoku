using System;
using System.Collections.Generic;
using Crimedoku.Presentation.Characters;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Makes cells of the map glow: one white glow sprite for every cell, colored by its kind.
    /// It does not know why a cell glows: the hint is only the first user,
    /// the cells of a broken clue can use it later too.
    /// The look (sprite, sorting layer Highlight: over the floor, under the tokens) is in the prefab,
    /// here we only set the place and the color.
    /// The glows are made once and then only turned on and off: the hint is pressed often,
    /// and Destroy works only in Play Mode, so this way Show and Hide can be tested in Edit Mode.
    /// </summary>
    public sealed class CellHighlightsView : MonoBehaviour
    {
        [SerializeField]
        private SpriteRenderer _highlightPrefab;

        // Gold: "put the character here".
        [SerializeField]
        private Color _targetColor = new Color(1f, 0.82f, 0.35f, 1f);

        // Red: "it stands here, but this is not its place".
        [SerializeField]
        private Color _wrongColor = new Color(1f, 0.3f, 0.25f, 1f);

        // All glows ever made, the first ones are in use, the rest are turned off.
        private readonly List<SpriteRenderer> _highlights = new List<SpriteRenderer>();

        // The old glows go out: after Show only these cells glow.
        public void Show(IReadOnlyList<CellHighlight> cells)
        {
            if (cells == null)
                throw new ArgumentNullException(nameof(cells));

            if (_highlightPrefab == null)
                throw new InvalidOperationException("Highlight Prefab is not assigned.");

            // All kinds are checked before any change: with an unknown kind
            // the old glows stay as they were, not half of the new ones.
            foreach (CellHighlight cell in cells)
                GetColor(cell.Kind);

            for (int i = 0; i < cells.Count; i++)
            {
                SpriteRenderer highlight = GetOrCreateHighlight(i);

                // The same center as the tokens, so the glow is right under the character.
                highlight.transform.localPosition = CharacterTokenLayout.CalculateCenter(cells[i].Cell);
                highlight.color = GetColor(cells[i].Kind);
                highlight.gameObject.SetActive(true);
            }

            for (int i = cells.Count; i < _highlights.Count; i++)
                _highlights[i].gameObject.SetActive(false);
        }

        public void Hide()
        {
            foreach (SpriteRenderer highlight in _highlights)
                highlight.gameObject.SetActive(false);
        }

        private SpriteRenderer GetOrCreateHighlight(int index)
        {
            if (index < _highlights.Count)
                return _highlights[index];

            SpriteRenderer highlight = Instantiate(_highlightPrefab, transform);
            highlight.name = $"Highlight {index}";
            _highlights.Add(highlight);

            return highlight;
        }

        private Color GetColor(CellHighlightKind kind)
        {
            switch (kind)
            {
                case CellHighlightKind.Target:
                    return _targetColor;

                case CellHighlightKind.Wrong:
                    return _wrongColor;

                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown cell highlight kind.");
            }
        }
    }
}
