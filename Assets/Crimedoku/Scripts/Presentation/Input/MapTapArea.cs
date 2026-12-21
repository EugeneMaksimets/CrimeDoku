using System;
using Crimedoku.Domain.Grid;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Crimedoku.Presentation.Input
{
    public sealed class MapTapArea : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField]
        private Camera _camera;
        public event Action<GridPosition> CellTapped;
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_camera == null)
                throw new ArgumentNullException(nameof(_camera));

            Vector2 screenPosition = eventData.position;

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
