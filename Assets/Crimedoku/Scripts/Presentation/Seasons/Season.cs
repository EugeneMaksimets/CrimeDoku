using Crimedoku.Infrastructure.Levels;
using Crimedoku.Presentation.Characters;
using Crimedoku.Presentation.Floors;
using Crimedoku.Presentation.MapObjects;
using UnityEngine;

namespace Crimedoku.Presentation.Seasons
{
    /// <summary>
    /// One season of the game: an era with its own look and story (season 1 - the 1850s...).
    /// It keeps the levels of the season and the catalogs of its pictures.
    /// A level does not know its season (there is no season in the level file):
    /// the season knows its levels. So a level of a season is always drawn with the
    /// pictures of this season and can not take a floor of another era.
    /// Now the floors, the objects and the portraits of the characters are here. The screen
    /// design of the season will be a new field of this class, so the scene and the editor
    /// do not change.
    /// The rules of the objects (ObjectTypeCatalog) are not here: they are the same in every season.
    /// </summary>
    [CreateAssetMenu(fileName = "Season", menuName = "Crimedoku/Season")]
    public sealed class Season : ScriptableObject
    {
        // A level must be in the LevelCatalog of only one season (SeasonTests check it).
        // New levels of the level editor go to the catalog in Assets/Crimedoku/Levels.
        [SerializeField]
        private LevelCatalog _levelCatalog;

        [SerializeField]
        private FloorCatalog _floorCatalog;

        // Only the pictures: "can a character stand on it" is in ObjectTypeCatalog,
        // the same for every season.
        [SerializeField]
        private ObjectSpriteCatalog _objectSpriteCatalog;

        [SerializeField]
        private PortraitCatalog _portraitCatalog;

        public LevelCatalog LevelCatalog => _levelCatalog;
        public FloorCatalog FloorCatalog => _floorCatalog;
        public ObjectSpriteCatalog ObjectSpriteCatalog => _objectSpriteCatalog;
        public PortraitCatalog PortraitCatalog => _portraitCatalog;
    }
}
