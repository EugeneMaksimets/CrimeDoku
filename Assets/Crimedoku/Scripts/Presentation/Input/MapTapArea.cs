using System;
using Crimedoku.Domain.Grid;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Crimedoku.Presentation.Input
{
    /// <summary>
    /// Catches taps on the map and says which cell was tapped. What a tap means
    /// is decided by PlacementController.
    /// It is on an invisible Image over the whole screen. The Image must be the first child
    /// of the Canvas: then the hand and the buttons are in front of it and get their own taps.
    /// The EventSystem calls it both for the mouse and for a finger.
    /// </summary>
    public sealed class MapTapArea : MonoBehaviour, IPointerClickHandler
    {
        // The camera that shows the map.
        [SerializeField]
        private Camera _camera;

        // The cell can be outside the house: the player can tap anywhere on the screen.
        public event Action<GridPosition> CellTapped;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_camera == null)
                throw new ArgumentNullException(nameof(_camera));

            Vector2 screenPosition = eventData.position;

            // How far the map (z = 0) is from the camera: ScreenToWorldPoint takes it as z.
            float cameraDistance = -_camera.transform.position.z;

            Vector3 screenPoint = new Vector3(
                screenPosition.x,
                screenPosition.y,
                cameraDistance);

            Vector3 worldPosition = _camera.ScreenToWorldPoint(screenPoint);

            GridPosition position = GridPointer.ToGridPosition(new Vector2(worldPosition.x, worldPosition.y));

            CellTapped?.Invoke(position);
        }
    }
}
