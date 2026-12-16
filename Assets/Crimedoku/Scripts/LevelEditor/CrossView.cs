using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// A cross over one cell of the map: a character can not stand there.
    /// It is drawn with lines and not written as a letter, so it looks the same with every font.
    /// </summary>
    public sealed class CrossView : VisualElement
    {
        private const float LineWidth = 2f;

        // The space between the cross and the edge of the cell.
        private const float Padding = 8f;

        // Half transparent: the text of the cell must be easy to read.
        private static readonly Color LineColor = new Color(1f, 1f, 1f, 0.35f);

        public CrossView()
        {
            // Over the whole cell.
            style.position = Position.Absolute;
            style.left = 0;
            style.right = 0;
            style.top = 0;
            style.bottom = 0;

            // The mouse must find the cell and not the cross.
            pickingMode = PickingMode.Ignore;

            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect area = contentRect;
            Painter2D painter = context.painter2D;

            painter.strokeColor = LineColor;
            painter.lineWidth = LineWidth;

            painter.BeginPath();
            painter.MoveTo(new Vector2(area.xMin + Padding, area.yMin + Padding));
            painter.LineTo(new Vector2(area.xMax - Padding, area.yMax - Padding));
            painter.MoveTo(new Vector2(area.xMax - Padding, area.yMin + Padding));
            painter.LineTo(new Vector2(area.xMin + Padding, area.yMax - Padding));
            painter.Stroke();
        }
    }
}
