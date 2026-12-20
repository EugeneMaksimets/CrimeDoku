using UnityEngine;

namespace Crimedoku.Presentation.Background
{
    /// <summary>
    /// The result of BackgroundLayout: the center of the background in world units
    /// and its size (a whole, even number of tiles on each axis).
    /// </summary>
    public readonly struct BackgroundLayoutResult
    {
        public Vector2 Center { get; }
        public Vector2 Size { get; }

        public BackgroundLayoutResult(Vector2 center, Vector2 size)
        {
            Center = center;
            Size = size;
        }
    }
}
