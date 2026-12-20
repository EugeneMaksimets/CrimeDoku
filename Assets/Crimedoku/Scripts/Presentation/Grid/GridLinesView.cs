using System;
using System.Collections.Generic;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;
using Crimedoku.Presentation.Floors;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Draws the cell grid over the floor: thin lines between cells and small gold dots
    /// where they cross. Where the lines are is decided by GridLinesLayout,
    /// here we only place and stretch the sprites.
    /// The line of a room depends on the tone of its floor: a light line on a dark floor,
    /// a dark line on a light floor and a gold line on a mixed floor (the checkerboard),
    /// so the cells are seen on every floor.
    /// The look (color, sorting layer) is set in the prefabs, the sizes here.
    /// </summary>
    public sealed class GridLinesView : MonoBehaviour
    {
        // The sprites of all prefabs must be 1 x 1 unit: the scale is the size in units.
        [SerializeField]
        private SpriteRenderer _lightLinePrefab;

        [SerializeField]
        private SpriteRenderer _darkLinePrefab;

        // For a floor with dark and light parts: a gold of middle brightness is seen
        // on the black squares and on the cream ones.
        [SerializeField]
        private SpriteRenderer _goldLinePrefab;

        // One dot for all floors: it has a dark edge and a gold middle, so it is seen on both tones.
        [SerializeField]
        private SpriteRenderer _dotPrefab;

        // In units (1 cell = 1 unit). On a phone one cell is about 130 px,
        // so 0.015 is a line of about 2 px.
        [SerializeField]
        private float _lineWidth = 0.015f;

        // Bigger than the line width: the dot hides the small square where two lines cross
        // and are drawn twice, so that place is not brighter than the lines.
        [SerializeField]
        private float _dotSize = 0.06f;

        // We remember the sprites to remove them when another level is shown.
        private readonly List<SpriteRenderer> _sprites = new List<SpriteRenderer>();

        // The floor catalog is a parameter, like in GridView: it comes from the season of the level.
        public void Show(LevelData level, FloorCatalog floorCatalog)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (floorCatalog == null)
                throw new ArgumentNullException(nameof(floorCatalog));

            CheckInspectorFields();
            Clear();

            foreach (GridLine line in GridLinesLayout.CalculateLines(level.Grid))
            {
                // A line is 1 cell long, so the lines of one row meet end to end without a gap.
                Vector2 size = line.IsHorizontal
                    ? new Vector2(1f, _lineWidth)
                    : new Vector2(_lineWidth, 1f);

                FloorTone tone = floorCatalog.GetTone(GetFloorId(level, line.RoomId));

                Create(GetLinePrefab(tone), line.Center, size);
            }

            foreach (Vector2 dot in GridLinesLayout.CalculateDots(level.Grid))
                Create(_dotPrefab, dot, new Vector2(_dotSize, _dotSize));
        }

        private SpriteRenderer GetLinePrefab(FloorTone tone)
        {
            switch (tone)
            {
                case FloorTone.Dark:
                    return _lightLinePrefab;

                case FloorTone.Light:
                    return _darkLinePrefab;

                case FloorTone.Mixed:
                    return _goldLinePrefab;

                default:
                    throw new ArgumentOutOfRangeException(nameof(tone), $"Unknown floor tone {tone}.");
            }
        }

        // null = "no floor of its own": the catalog gives the tone of the default floor,
        // the same floor that GridView draws in this room.
        private static string GetFloorId(LevelData level, int roomId)
        {
            return level.TryGetRoomInfo(roomId, out RoomInfo roomInfo) ? roomInfo.FloorId : null;
        }

        // Values from the Inspector: a mistake in the scene, not a wrong argument.
        private void CheckInspectorFields()
        {
            if (_lightLinePrefab == null)
                throw new InvalidOperationException("Light Line Prefab is not assigned.");

            if (_darkLinePrefab == null)
                throw new InvalidOperationException("Dark Line Prefab is not assigned.");

            if (_goldLinePrefab == null)
                throw new InvalidOperationException("Gold Line Prefab is not assigned.");

            if (_dotPrefab == null)
                throw new InvalidOperationException("Dot Prefab is not assigned.");

            if (_lineWidth <= 0f)
                throw new InvalidOperationException("Line Width must be greater than zero.");

            if (_dotSize <= 0f)
                throw new InvalidOperationException("Dot Size must be greater than zero.");
        }

        private void Create(SpriteRenderer prefab, Vector2 center, Vector2 size)
        {
            SpriteRenderer sprite = Instantiate(prefab, transform);

            // Local position: if we move the GridLinesView, the whole grid moves with it.
            sprite.transform.localPosition = new Vector3(center.x, center.y, 0f);
            sprite.transform.localScale = new Vector3(size.x, size.y, 1f);

            _sprites.Add(sprite);
        }

        private void Clear()
        {
            foreach (SpriteRenderer sprite in _sprites)
                Destroy(sprite.gameObject);

            _sprites.Clear();
        }
    }
}
