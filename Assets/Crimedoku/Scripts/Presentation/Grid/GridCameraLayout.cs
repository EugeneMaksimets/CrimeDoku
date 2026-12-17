using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Where the camera must be and how much it must see.
    /// The result of GridCameraFitter.
    /// </summary>
    public readonly struct GridCameraLayout
    {
        public Vector2 Center { get; }

        /// <summary>Half of the screen height in units, the same as Camera.orthographicSize.</summary>
        public float OrthographicSize { get; }

        public GridCameraLayout(Vector2 center, float orthographicSize)
        {
            Center = center;
            OrthographicSize = orthographicSize;
        }
    }
}
