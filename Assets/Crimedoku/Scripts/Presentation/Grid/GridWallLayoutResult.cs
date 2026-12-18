namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// The result of GridWallLayout: the center and the size of one wall piece, in units.
    /// Width is along the X axis, Height is along the Y axis.
    /// </summary>
    public readonly struct GridWallLayoutResult
    {
        public float CenterX { get; }
        public float CenterY { get; }
        public float Width { get; }
        public float Height { get; }

        public GridWallLayoutResult(
            float centerX,
            float centerY,
            float width,
            float height)
        {
            CenterX = centerX;
            CenterY = centerY;
            Width = width;
            Height = height;
        }
    }
}
