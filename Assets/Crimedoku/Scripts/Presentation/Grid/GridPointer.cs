using Crimedoku.Domain.Grid;
using UnityEngine;

namespace Crimedoku.Presentation
{
    public static class GridPointer
    {
        private const float HalfCell = 0.5f;
        public static GridPosition ToGridPosition(Vector2 worldPosittion)
        {
            int x = Mathf.FloorToInt(worldPosittion.x + HalfCell);
            int y = Mathf.FloorToInt(worldPosittion.y + HalfCell);

            return new GridPosition(x, y);
        }
    }
}
