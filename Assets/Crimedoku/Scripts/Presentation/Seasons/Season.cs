using Crimedoku.Infrastructure.Levels;
using Crimedoku.Presentation.Floors;
using UnityEngine;

namespace Crimedoku.Presentation.Seasons
{
    /// <summary>
    /// One season of the game: an era with its own look and story (season 1 - the 1850s...).
    /// It keeps the levels of the season and the catalogs of its pictures.
    /// A level does not know its season (there is no season in the level file):
    /// the season knows its levels. So a level of a season is always drawn with the
    /// pictures of this season and can not take a floor of another era.
    /// Now only the floors are here. Objects, portraits and the screen design of the season
    /// will be new fields of this class, so the scene and the editor do not change.
    /// The rules of the objects (ObjectTypeCatalog) are not here: they are the same in every season.
    /// </summary>
    [CreateAssetMenu(fileName = "Season", menuName = "Crimedoku/Season")]
    public sealed class Season : ScriptableObject
    {
        // For now the season uses the one LevelCatalog of the game (Assets/Crimedoku/Levels):
        // the level editor and the tests know only this path. A list of levels for every
        // season comes with the season menu (Stage 10).
        [SerializeField]
        private LevelCatalog _levelCatalog;

        [SerializeField]
        private FloorCatalog _floorCatalog;

        public LevelCatalog LevelCatalog => _levelCatalog;
        public FloorCatalog FloorCatalog => _floorCatalog;
    }
}
