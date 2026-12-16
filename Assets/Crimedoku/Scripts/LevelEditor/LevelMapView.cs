using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Draws the map of a level: one colour for each room, and in every cell
    /// the room id and the object type. The North is on top, like in the file.
    /// It also tells what the mouse does on the map, but it never changes the level:
    /// the window decides what a stroke means (now a room, later an object).
    /// It does not follow the level: after a change, call UpdateCell or Show.
    /// </summary>
    public sealed class LevelMapView : VisualElement
    {
        private const float CellSize = 64f;
        private const float CellSpacing = 2f;
        private const int FontSize = 10;

        private static readonly Color EmptyCellColor = new Color(0.25f, 0.25f, 0.25f);

        private readonly ScrollView _scrollView;

        // null = no level is open.
        private LevelMap _map;

        // The same coordinates as in LevelMap: [x, y], y = 0 is the South.
        private Label[,] _cells;

        // A stroke is everything from pressing the left mouse button on the map to releasing it.
        // For every StrokeStarted there is one StrokeEnded.
        public event Action StrokeStarted;
        public event Action StrokeEnded;

        // The mouse is on the cell (x, y) during a stroke. It comes many times for the same cell.
        public event Action<int, int> CellTouched;

        public LevelMapView()
        {
            style.flexGrow = 1;

            // A big map does not fit into the window.
            _scrollView = new ScrollView(ScrollViewMode.VerticalAndHorizontal);
            _scrollView.style.flexGrow = 1;
            Add(_scrollView);

            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<PointerCaptureOutEvent>(_ => StrokeEnded?.Invoke());
        }

        // Draws the whole map again. The ScrollView stays the same,
        // so a big map does not jump to the corner after Undo.
        // null = no level is open.
        public void Show(LevelMap map)
        {
            _map = map;
            _cells = null;
            _scrollView.Clear();

            if (map == null)
                return;

            if (map.Width == 0 || map.Height == 0)
            {
                _scrollView.Add(new Label("The map is empty."));
                return;
            }

            _cells = new Label[map.Width, map.Height];

            // UI Toolkit puts new rows below the old ones, so we start from the North (the biggest y).
            for (int y = map.Height - 1; y >= 0; y--)
                _scrollView.Add(CreateRow(y));
        }

        // Draws one cell again. During a stroke it is better than Show:
        // Show would remove the cell that is under the mouse.
        public void UpdateCell(int x, int y)
        {
            Label cell = _cells[x, y];
            int roomId = _map.GetRoomId(x, y);
            string objectTypeId = _map.GetObjectTypeId(x, y);
            bool hasRoom = roomId != LevelMap.NoRoom;

            string text = hasRoom ? roomId.ToString() : string.Empty;

            if (objectTypeId != null)
                text += $"\n{objectTypeId}";

            cell.text = text;
            cell.style.backgroundColor = hasRoom ? RoomColors.Get(roomId) : EmptyCellColor;
        }

        private VisualElement CreateRow(int y)
        {
            VisualElement row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;

            for (int x = 0; x < _map.Width; x++)
            {
                _cells[x, y] = CreateCell(x, y);
                row.Add(_cells[x, y]);
                UpdateCell(x, y);
            }

            return row;
        }

        private static Label CreateCell(int x, int y)
        {
            // userData: TryFindCell finds the label under the mouse and reads its place here.
            Label cell = new Label { userData = new Vector2Int(x, y) };

            cell.style.width = CellSize;
            cell.style.height = CellSize;

            // Without it the cells become narrow when the window is small,
            // and the map never scrolls.
            cell.style.flexShrink = 0;

            cell.style.marginRight = CellSpacing;
            cell.style.marginBottom = CellSpacing;

            cell.style.fontSize = FontSize;
            cell.style.unityTextAlign = TextAnchor.MiddleCenter;
            cell.style.whiteSpace = WhiteSpace.Normal;
            cell.style.color = Color.white;

            return cell;
        }

        // ---------- Mouse ----------

        private void OnPointerDown(PointerDownEvent pointerEvent)
        {
            bool isLeftButton = pointerEvent.button == (int)MouseButton.LeftMouse;

            // Not on a cell: for example, on the scroll bar.
            if (!isLeftButton || !TryFindCell(pointerEvent.position, out Vector2Int cell))
                return;

            // Now all events of the mouse come to this view, also when the mouse is outside
            // the window. So we never miss the end of the stroke.
            this.CapturePointer(pointerEvent.pointerId);

            StrokeStarted?.Invoke();
            CellTouched?.Invoke(cell.x, cell.y);
        }

        private void OnPointerMove(PointerMoveEvent pointerEvent)
        {
            // The mouse only moves over the map, nothing is pressed.
            if (!this.HasPointerCapture(pointerEvent.pointerId))
                return;

            if (TryFindCell(pointerEvent.position, out Vector2Int cell))
                CellTouched?.Invoke(cell.x, cell.y);
        }

        // It only lets the mouse go. Unity then sends PointerCaptureOutEvent, and the stroke
        // ends there. Unity sends the same event when it takes the mouse away itself
        // (the view is removed, a dialog opens), so the end is always in one place.
        private void OnPointerUp(PointerUpEvent pointerEvent)
        {
            if (this.HasPointerCapture(pointerEvent.pointerId))
                this.ReleasePointer(pointerEvent.pointerId);
        }

        // Pick returns what the author really sees at this point. So cells that are scrolled
        // out of the view are not found, even if the mouse is over the buttons below the map.
        private bool TryFindCell(Vector2 position, out Vector2Int cell)
        {
            if (panel?.Pick(position)?.userData is Vector2Int found)
            {
                cell = found;
                return true;
            }

            cell = default;
            return false;
        }
    }
}
