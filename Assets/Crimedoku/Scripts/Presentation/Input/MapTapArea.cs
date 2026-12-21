using System;
using Crimedoku.Domain.Grid;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Crimedoku.Presentation.Input
{
    /// <summary>
    /// Catches taps and drags on the map and says where they are. What a tap means is decided
    /// by PlacementController, who is dragged is decided by DragController.
    /// It is on an invisible Image over the whole screen. The Image must be the first child
    /// of the Canvas: then the hand and the buttons are in front of it and get their own taps.
    /// The EventSystem calls it both for the mouse and for a finger.
    /// </summary>
    public sealed class MapTapArea : MonoBehaviour,
        IPointerClickHandler,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler
    {
        // The camera that shows the map.
        [SerializeField]
        private Camera _camera;

        // The finger that drags now, null when nobody drags. A second finger on the screen
        // must not move or drop the character of the first one.
        private int? _dragPointerId;

        // The cell can be outside the house: the player can tap anywhere on the screen.
        public event Action<GridPosition> CellTapped;

        // The cell where the finger was put down.
        public event Action<GridPosition> DragStarted;

        // The finger is in this point of the screen now.
        public event Action<Vector2> DragMoved;

        // The finger was lifted in this point of the screen. A point and not a cell:
        // the finger can be over the hand, and the hand is not a part of the map.
        public event Action<Vector2> DragEnded;

        // If the object is turned off in the middle of a drag, the end of the drag may never come.
        // Without this the next drag would wait for the old finger forever.
        private void OnDisable()
        {
            _dragPointerId = null;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            CellTapped?.Invoke(ToCell(eventData.position));
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            // Taps and drags come to the same object, so Unity would also send a click
            // after the drag, and the dropped character would be selected.
            eventData.eligibleForClick = false;

            if (_dragPointerId.HasValue)
                return;

            _dragPointerId = eventData.pointerId;

            // Not eventData.position: a drag starts only after the finger has moved a little,
            // and it can already be over the next cell.
            DragStarted?.Invoke(ToCell(eventData.pressPosition));
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_dragPointerId != eventData.pointerId)
                return;

            DragMoved?.Invoke(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_dragPointerId != eventData.pointerId)
                return;

            _dragPointerId = null;
            DragEnded?.Invoke(eventData.position);
        }

        // The cell of the map under a point of the screen.
        public GridPosition ToCell(Vector2 screenPoint)
        {
            if (_camera == null)
                throw new InvalidOperationException("Camera is not assigned.");

            // How far the map (z = 0) is from the camera: ScreenToWorldPoint takes it as z.
            float cameraDistance = -_camera.transform.position.z;

            Vector3 worldPoint = _camera.ScreenToWorldPoint(
                new Vector3(screenPoint.x, screenPoint.y, cameraDistance));

            return GridPointer.ToGridPosition(worldPoint);
        }
    }
}
