using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Presentation.MapObjects;
using Crimedoku.Presentation.Seasons;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Seasons
{
    /// <summary>
    /// Tests for every Season asset of the game. A season is filled by hand in the Inspector,
    /// and the game does not report many of its mistakes: a floor that is not in the season
    /// is drawn as the default floor without any error. So these tests are the only place
    /// where such a mistake is found.
    /// A new season is checked at once: the tests find all Season assets themselves.
    /// </summary>
    [TestFixture]
    public class SeasonTests
    {
        // Without this test an empty project would pass all the other tests of the seasons.
        [Test]
        public void Project_HasSeason()
        {
            CollectionAssert.IsNotEmpty(GetSeasonPaths());
        }

        // The level editor saves new levels into this catalog. If no season uses it,
        // the new levels are never shown in the game.
        [Test]
        public void Project_LevelCatalogOfEditorIsInSeason()
        {
            // Arrange
            LevelCatalog editorCatalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(LevelCatalogTests.CatalogPath);
            Assert.IsTrue(editorCatalog != null, $"There is no LevelCatalog at {LevelCatalogTests.CatalogPath}.");

            // Act
            bool isUsed = GetSeasonPaths().Any(path => LoadSeason(path).LevelCatalog == editorCatalog);

            // Assert
            Assert.IsTrue(isUsed, $"No season uses {LevelCatalogTests.CatalogPath}.");
        }

        // A level of two seasons would have two different sets of floors,
        // and the level editor (LevelSeasons) would take only the first season.
        [Test]
        public void Project_EveryLevelIsInOneSeason()
        {
            // Arrange
            // Two seasons with one LevelCatalog are found too: all its levels are in both.
            // Distinct: a level added twice to one catalog is another mistake (LevelCatalogTests).
            List<Season> seasons = GetSeasonPaths().Select(LoadSeason).ToList();

            // Act
            List<string> levelsInManySeasons = seasons
                .Where(season => season.LevelCatalog != null)
                .SelectMany(season => season.LevelCatalog.Levels
                    .Where(level => level != null)
                    .Distinct()
                    .Select(level => (level, season)))
                .GroupBy(pair => pair.level)
                .Where(group => group.Count() > 1)
                .Select(group => $"{group.Key.name}: {string.Join(", ", group.Select(pair => pair.season.name))}")
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(levelsInManySeasons);
        }

        // LevelSceneBootstrapper checks this too, but only in Play Mode
        // and only for the season on the scene.
        [TestCaseSource(nameof(GetSeasonPaths))]
        public void Season_HasAllCatalogs(string path)
        {
            // Arrange
            Season season = LoadSeason(path);

            // Assert
            // "!= null", not Assert.IsNotNull: for a deleted asset Unity keeps
            // a C# object that is not a real null.
            Assert.IsTrue(season.LevelCatalog != null, "LevelCatalog is not assigned.");
            Assert.IsTrue(season.FloorCatalog != null, "FloorCatalog is not assigned.");
            Assert.IsTrue(season.ObjectSpriteCatalog != null, "ObjectSpriteCatalog is not assigned.");
            Assert.IsTrue(season.PortraitCatalog != null, "PortraitCatalog is not assigned.");
        }

        // The main rule of the seasons: a level uses only the floors of its own season.
        // A floor of another era (or a typo in the id) is found here.
        [TestCaseSource(nameof(GetSeasonPaths))]
        public void Season_EveryFloorOfItsLevelsIsInItsCatalog(string path)
        {
            // Arrange
            Season season = LoadSeason(path);
            Assume.That(season.LevelCatalog != null && season.FloorCatalog != null,
                "The season has no catalogs: Season_HasAllCatalogs reports it.");

            HashSet<string> seasonFloors = new HashSet<string>(season.FloorCatalog.FloorIds);

            // Act
            // Only the file is read, not the whole level: the floors are in the rooms of the file.
            // Empty slots are checked in LevelCatalogTests.
            List<string> wrongFloors = season.LevelCatalog.Levels
                .Where(level => level != null)
                .SelectMany(level => LevelJson.Read(level.text).Rooms
                    .Where(room => room.Floor != null && !seasonFloors.Contains(room.Floor))
                    .Select(room => $"{level.name}, room {room.Id}: '{room.Floor}'"))
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(wrongFloors, $"Floors that are not in {season.FloorCatalog.name}.");
        }

        // Without a picture of its size an object is drawn as a gray placeholder,
        // without any error in the game. So this is the only place where it is found.
        // A look that does not fit (another season, another type, or the object was made
        // longer after the look was chosen) is reported too: the game would quietly take
        // another look, and the author would not see the chosen one.
        [TestCaseSource(nameof(GetSeasonPaths))]
        public void Season_EveryObjectOfItsLevelsHasPictureOfItsSize(string path)
        {
            // Arrange
            Season season = LoadSeason(path);
            Assume.That(season.LevelCatalog != null && season.ObjectSpriteCatalog != null,
                "The season has no catalogs: Season_HasAllCatalogs reports it.");

            ObjectSpriteCatalog catalog = season.ObjectSpriteCatalog;
            List<string> problems = new List<string>();

            // Act
            foreach (TextAsset level in season.LevelCatalog.Levels.Where(item => item != null))
            {
                foreach (ObjectDto mapObject in LevelJson.Read(level.text).Objects)
                {
                    MapObjectArea area = MapObjectArea.Of(mapObject.Cells
                        .Select(cell => new GridPosition(cell[0], cell[1]))
                        .ToList());

                    string place = $"{level.name}, object {mapObject.Id} {mapObject.Type} {area.Width}x{area.Height}";
                    IReadOnlyList<string> fittingLooks = catalog.GetLookIds(mapObject.Type, area.Width, area.Height);

                    if (fittingLooks.Count == 0)
                        problems.Add($"{place}: no picture of this size");
                    else if (mapObject.Look != null && !fittingLooks.Contains(mapObject.Look))
                        problems.Add($"{place}: look '{mapObject.Look}' does not fit");
                }
            }

            // Assert
            CollectionAssert.IsEmpty(problems, $"Objects without a picture in {catalog.name}.");
        }

        // A portrait is required (CharacterData), but Domain does not know the catalog:
        // a portrait of another season or a typo would show a character without a face.
        [TestCaseSource(nameof(GetSeasonPaths))]
        public void Season_EveryCharacterOfItsLevelsHasPortraitInItsCatalog(string path)
        {
            // Arrange
            Season season = LoadSeason(path);
            Assume.That(season.LevelCatalog != null && season.PortraitCatalog != null,
                "The season has no catalogs: Season_HasAllCatalogs reports it.");

            HashSet<string> seasonPortraits = new HashSet<string>(season.PortraitCatalog.PortraitIds);

            // Act
            List<string> wrongPortraits = season.LevelCatalog.Levels
                .Where(level => level != null)
                .SelectMany(level => LevelJson.Read(level.text).Characters
                    .Where(character => !seasonPortraits.Contains(character.Portrait))
                    .Select(character => $"{level.name}, character {character.Id}: '{character.Portrait}'"))
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(wrongPortraits, $"Portraits that are not in {season.PortraitCatalog.name}.");
        }

        // ---------- Helpers ----------

        private static IEnumerable<string> GetSeasonPaths()
        {
            return AssetDatabase.FindAssets($"t:{nameof(Season)}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path);
        }

        private static Season LoadSeason(string path)
        {
            Season season = AssetDatabase.LoadAssetAtPath<Season>(path);
            Assert.IsTrue(season != null, $"There is no Season at {path}.");
            return season;
        }
    }
}
