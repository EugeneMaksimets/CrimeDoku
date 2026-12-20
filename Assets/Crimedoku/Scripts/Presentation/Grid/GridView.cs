using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;
using Crimedoku.Presentation.Floors;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Draws the map of a level: makes one GridCellView for each cell of the grid
    /// and gives it the floor picture of its room.
    /// It only reads LevelData and never changes it.
    /// </summary>
    public sealed class GridView : MonoBehaviour
    {
        [SerializeField]
        private GridCellView _cellPrefab;

        // We remember the cells to remove them when another level is shown.
        private readonly List<GridCellView> _cells = new List<GridCellView>();

        // The floor catalog is a parameter, not a field in the Inspector: it comes from the
        // season of the level, and one GridView on the scene will show levels of different seasons.
        public void Show(LevelData level, FloorCatalog floorCatalog)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (floorCatalog == null)
                throw new ArgumentNullException(nameof(floorCatalog));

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
                    cellView.SetFloor(floorCatalog.GetSprite(GetFloorId(level, cell), x, y));

                    _cells.Add(cellView);
                }
            }
        }

        // null = "no floor of its own", and the catalog gives the default floor.
        // A cell without a room, or a room without a RoomInfo, is not in a correct level
        // (LevelValidator does not allow it), but the map is still drawn without holes.
        private static string GetFloorId(LevelData level, GridCell cell)
        {
            if (!cell.HasRoom)
                return null;

            return level.TryGetRoomInfo(cell.RoomId, out RoomInfo roomInfo) ? roomInfo.FloorId : null;
        }

        private void Clear()
        {
            foreach (GridCellView cell in _cells)
                Destroy(cell.gameObject);

            _cells.Clear();
        }
    }
}
