using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// A straight wall from one post to the next one (see GridWallRunsLayout).
    /// Start and End are corners of cells: Start is the West or the South end.
    /// </summary>
    public readonly struct GridWallRun
    {
        public Vector2 Start { get; }
        public Vector2 End { get; }

        public GridWallRun(Vector2 start, Vector2 end)
        {
            Start = start;
            End = end;
        }

        public Vector2 Center => (Start + End) * 0.5f;

        public float Length => Vector2.Distance(Start, End);

        // A run goes either along the X axis or along the Y axis.
        public bool IsVertical => Mathf.Approximately(Start.x, End.x);
    }
}
