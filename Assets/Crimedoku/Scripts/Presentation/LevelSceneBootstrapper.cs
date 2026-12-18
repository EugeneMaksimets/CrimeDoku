using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Infrastructure.MapObjects;
using Crimedoku.Presentation.Grid;
using Crimedoku.Presentation.Seasons;
using UnityEngine;

namespace Crimedoku.Presentation
{
    /// <summary>
    /// The start point of the level scene: loads the first level of the season and shows it.
    /// The season gives both the level and its pictures, so the level is always drawn
    /// in the style of its own era.
    /// It only connects the parts: LevelLoader makes a LevelData, GridView draws the floor,
    /// GridWallsView draws the walls, GridCameraFitter calculates the camera. There must be no game rules here.
    /// </summary>
    public sealed class LevelSceneBootstrapper : MonoBehaviour
    {
        [Header("Game data")]
        [SerializeField]
        private Season _season;

        // Not in the Season: the rules of the objects are the same in every season.
        [SerializeField]
        private ObjectTypeCatalog _objectTypeCatalog;

        [Header("Presentation")]
        [SerializeField]
        private GridWallsView _gridWallsView;

        [SerializeField]
        private GridView _gridView;

        [SerializeField]
        private Camera _gameCamera;

        // Free space on the left and on the right of the map, in cells (1 cell = 1 unit).
        // The outer walls will be drawn on the edge of the map, so they need this space.
        [SerializeField]
        private float _horizontalMargin = 0.25f;

        private void Start()
        {
            CheckInspectorFields();

            LevelData level = LoadFirstLevel();

            _gridView.Show(level, _season.FloorCatalog);
            _gridWallsView.Show(level.Grid);
            FitCamera(level.Grid);
        }

        // A clear message at the start is better than a NullReferenceException
        // somewhere in the middle of loading.
        private void CheckInspectorFields()
        {
            if (_season == null)
                throw new InvalidOperationException("Season is not assigned.");

            if (_season.LevelCatalog == null)
                throw new InvalidOperationException($"LevelCatalog is not assigned in the season '{_season.name}'.");

            if (_season.FloorCatalog == null)
                throw new InvalidOperationException($"FloorCatalog is not assigned in the season '{_season.name}'.");

            if (_objectTypeCatalog == null)
                throw new InvalidOperationException("ObjectTypeCatalog is not assigned.");

            if (_gridView == null)
                throw new InvalidOperationException("GridView is not assigned.");

            if (_gameCamera == null)
                throw new InvalidOperationException("Game Camera is not assigned.");

            if (_gridWallsView == null)
                throw new InvalidOperationException("GridWallsView is not assigned.");
        }

        private LevelData LoadFirstLevel()
        {
            if (_season.LevelCatalog.Levels.Count == 0)
                throw new InvalidOperationException("LevelCatalog contains no levels.");

            TextAsset levelAsset = _season.LevelCatalog.Levels[0];

            if (levelAsset == null)
                throw new InvalidOperationException("The first level in LevelCatalog is empty.");

            LevelLoader loader = new LevelLoader(_objectTypeCatalog.CreateTypes());

            return loader.Load(levelAsset.text);
        }

        private void FitCamera(GridData grid)
        {
            GridCameraLayout layout = GridCameraFitter.Calculate(
                grid.Width,
                grid.Height,
                _gameCamera.aspect,
                _horizontalMargin);

            // Keep the old z: the camera must stay in front of the map (z = -10),
            // at z = 0 it does not see the sprites.
            Vector3 cameraPosition = _gameCamera.transform.position;

            _gameCamera.transform.position = new Vector3(
                layout.Center.x,
                layout.Center.y,
                cameraPosition.z);

            _gameCamera.orthographic = true;
            _gameCamera.orthographicSize = layout.OrthographicSize;
        }
    }
}
