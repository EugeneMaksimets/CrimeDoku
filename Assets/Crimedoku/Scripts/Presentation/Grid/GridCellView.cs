using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// One cell of the map on the screen. It only shows what GridView tells it
    /// and knows nothing about the level or the rooms.
    /// </summary>
    public sealed class GridCellView : MonoBehaviour
    {
        // Assigned in the prefab, not found with GetComponent in Awake: Unity does not call Awake
        // on an inactive object. Also, the cell will have more sprites later (highlight, cross),
        // and GetComponent can not tell which one is the floor.
        [SerializeField]
        private SpriteRenderer _floorRenderer;

        // The placeholder sprite is white, so the color of the renderer is the color of the floor.
        public void SetColor(Color color)
        {
            _floorRenderer.color = color;
        }
    }
}
