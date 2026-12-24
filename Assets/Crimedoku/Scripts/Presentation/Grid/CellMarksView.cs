using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Presentation.Characters;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Draws the player's marks (crosses) on the map: one cross sprite for every cell it gets.
    /// It does not decide which marks are seen: a mark under a character is hidden,
    /// and VisibleMarks finds that out, so this view only puts crosses where it is told.
    /// The look (sprite, color, sorting layer Cross: over the objects and the walls,
    /// under the tokens) is in the prefab, here we only set the place.
    /// The crosses are made once and then only turned on and off: the player marks often,
    /// and Destroy works only in Play Mode, so this way Show can be tested in Edit Mode.
    /// </summary>
    public sealed class CellMarksView : MonoBehaviour
    {
        [SerializeField]
        private SpriteRenderer _markPrefab;

        // All crosses ever made, the first ones are in use, the rest are turned off.
        private readonly List<SpriteRenderer> _marks = new List<SpriteRenderer>();

        // The old crosses go away: after Show only these cells have a cross.
        // An empty list takes all crosses away, so there is no Hide.
        public void Show(IReadOnlyList<GridPosition> cells)
        {
            if (cells == null)
                throw new ArgumentNullException(nameof(cells));

            if (_markPrefab == null)
                throw new InvalidOperationException("Mark Prefab is not assigned.");

            for (int i = 0; i < cells.Count; i++)
            {
                SpriteRenderer mark = GetOrCreateMark(i);

                // The same center as the tokens and the glows of a hint.
                mark.transform.localPosition = CharacterTokenLayout.CalculateCenter(cells[i]);
                mark.gameObject.SetActive(true);
            }

            for (int i = cells.Count; i < _marks.Count; i++)
                _marks[i].gameObject.SetActive(false);
        }

        private SpriteRenderer GetOrCreateMark(int index)
        {
            if (index < _marks.Count)
                return _marks[index];

            SpriteRenderer mark = Instantiate(_markPrefab, transform);
            mark.name = $"Mark {index}";
            _marks.Add(mark);

            return mark;
        }
    }
}
