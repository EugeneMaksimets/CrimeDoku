using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Crimedoku.Presentation.Lighting
{
    /// <summary>
    /// Puts one warm lamp (Point Light 2D) in every room of the level.
    /// Where the lamp stands and how big it is comes from RoomLightLayout.
    /// Color, intensity and softness are set in the prefab, so an artist can change
    /// them without code. The light of the whole map is the Global Light 2D of the scene.
    /// </summary>
    public sealed class RoomLightsView : MonoBehaviour
    {
        // A Point Light 2D that lights every sorting layer.
        [SerializeField]
        private Light2D _lightPrefab;

        // The part of the radius with full light. A small part gives a soft light
        // that gets weaker slowly to the walls; 1 would give a hard round spot.
        [SerializeField, Range(0f, 1f)]
        private float _innerRadiusShare = 0.15f;

        // We remember the lamps to remove them when another level is shown.
        private readonly List<Light2D> _lights = new List<Light2D>();

        public void Show(GridData grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            if (_lightPrefab == null)
                throw new InvalidOperationException("Light Prefab is not assigned.");

            Clear();

            foreach (RoomLight room in RoomLightLayout.Calculate(grid))
            {
                Light2D lamp = Instantiate(_lightPrefab, transform);

                // Local position: if we move the view, the lamps move with the map.
                lamp.transform.localPosition = new Vector3(room.Center.x, room.Center.y, 0f);
                lamp.pointLightOuterRadius = room.Radius;
                lamp.pointLightInnerRadius = room.Radius * _innerRadiusShare;

                _lights.Add(lamp);
            }
        }

        private void Clear()
        {
            foreach (Light2D lamp in _lights)
                Destroy(lamp.gameObject);

            _lights.Clear();
        }
    }
}
