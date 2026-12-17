using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Draws the map of a level: makes one GridCellView for each cell of the grid.
    /// It only reads LevelData and never changes it.
    /// </summary>
    public sealed class GridView : MonoBehaviour
    {
        [SerializeField]
        private GridCellView _cellPrefab;

        // Temporary colors to see the rooms. Later each room will have its own floor sprite.
        [SerializeField]
        private Color[] _roomColors =
        {
            new Color(0.78f, 0.68f, 0.55f),
            new Color(0.55f, 0.68f, 0.76f),
            new Color(0.68f, 0.75f, 0.58f),
            new Color(0.76f, 0.60f, 0.65f),
            new Color(0.68f, 0.62f, 0.78f)
        };

        // We remember the cells to remove them when another level is shown.
        private readonly List<GridCellView> _cells = new List<GridCellView>();

        public void Show(LevelData level)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (_cellPrefab == null)
                throw new InvalidOperationException("Cell Prefab is not assigned.");

            Clear();

            GridData grid = level.Grid;

            for (int x = 0; x < grid.Width; x++)
            {
                for (int y = 0; y < grid.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);
                    GridCell cell = grid.GetCell(position);

                    GridCellView cellView = Instantiate(_cellPrefab, transform);

                    // Local position: if we move the GridView, the whole map moves with it.
                    cellView.transform.localPosition = new Vector3(x, y, 0f);
                    cellView.SetColor(GetRoomColor(cell.RoomId));

                    _cells.Add(cellView);
                }
            }
        }

        private Color GetRoomColor(int roomId)
        {
            // Gray is for a cell without a room and for an empty list of colors.
            if (roomId <= 0 || _roomColors == null || _roomColors.Length == 0)
                return Color.gray;

            // Room ids start from 1, but array indexes start from 0.
            // If there are more rooms than colors, % starts the colors from the beginning.
            int colorIndex = (roomId - 1) % _roomColors.Length;
            return _roomColors[colorIndex];
        }

        private void Clear()
        {
            foreach (GridCellView cell in _cells)
                Destroy(cell.gameObject);

            _cells.Clear();
        }
    }
}
