using Crimedoku.Infrastructure.Levels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Draws the map of a level: one colour for each room, and in every cell
    /// the room id and the object type. The North is on top, like in the file.
    /// It only draws. What is in a cell, it asks LevelMap.
    /// It does not follow the level: after a change, make a new view.
    /// </summary>
    public sealed class LevelMapView : VisualElement
    {
        private const float CellSize = 64f;
        private const float CellSpacing = 2f;
        private const int FontSize = 10;

        private static readonly Color EmptyCellColor = new Color(0.25f, 0.25f, 0.25f);

        public LevelMapView(LevelDto level)
        {
            LevelMap map = new LevelMap(level);

            style.flexGrow = 1;

            // A big map does not fit into the window.
            ScrollView scrollView = new ScrollView(ScrollViewMode.VerticalAndHorizontal);
            scrollView.style.flexGrow = 1;
            Add(scrollView);

            if (map.Width == 0 || map.Height == 0)
            {
                scrollView.Add(new Label("The map is empty."));
                return;
            }

            // UI Toolkit puts new rows below the old ones, so we start from the North (the biggest y).
            for (int y = map.Height - 1; y >= 0; y--)
                scrollView.Add(CreateRow(map, y));
        }

        private static VisualElement CreateRow(LevelMap map, int y)
        {
            VisualElement row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;

            for (int x = 0; x < map.Width; x++)
                row.Add(CreateCell(map.GetRoomId(x, y), map.GetObjectTypeId(x, y)));

            return row;
        }

        private static Label CreateCell(int roomId, string objectTypeId)
        {
            bool hasRoom = roomId != LevelMap.NoRoom;
            string text = hasRoom ? roomId.ToString() : string.Empty;

            if (objectTypeId != null)
                text += $"\n{objectTypeId}";

            Label cell = new Label(text);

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
            cell.style.backgroundColor = hasRoom ? GetRoomColor(roomId) : EmptyCellColor;

            return cell;
        }

        // The colour depends only on the id, so a room always has the same one.
        // Steps of the golden ratio never repeat a hue, and rooms with neighbour ids
        // (1 and 2) get very different hues.
        private static Color GetRoomColor(int roomId)
        {
            float hue = Mathf.Repeat(roomId * 0.618034f, 1f);

            // Dark enough for the white text.
            return Color.HSVToRGB(hue, 0.55f, 0.5f);
        }
    }
}
