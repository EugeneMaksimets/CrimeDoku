using System;
using System.Collections.Generic;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Presentation.Seasons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for LevelSeasons: which season the editor takes for a level file.
    /// Seasons and catalogs are made in memory, not the real assets of the game.
    /// </summary>
    [TestFixture]
    public class LevelSeasonsTests
    {
        private readonly List<Object> _created = new List<Object>();

        private TextAsset _level;
        private LevelCatalog _firstCatalog;
        private LevelCatalog _secondCatalog;
        private Season _first;
        private Season _second;

        [SetUp]
        public void SetUp()
        {
            _level = Create(new TextAsset("level"));
            _firstCatalog = Create(ScriptableObject.CreateInstance<LevelCatalog>());
            _secondCatalog = Create(ScriptableObject.CreateInstance<LevelCatalog>());
            _first = CreateSeason(_firstCatalog);
            _second = CreateSeason(_secondCatalog);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // The second season, not the first: so the test does not pass by chance.
        [Test]
        public void Find_LevelInCatalog_ReturnsItsSeason()
        {
            // Arrange
            LevelCatalogList.Add(_secondCatalog, _level);

            // Act & Assert
            Assert.AreSame(_second, LevelSeasons.Find(new[] { _first, _second }, _level, _firstCatalog));
        }

        // A new level is not in the game yet: "Add to the game" will put it into newLevelsCatalog.
        [Test]
        public void Find_NewLevel_ReturnsSeasonOfNewLevelsCatalog()
        {
            Assert.AreSame(_second, LevelSeasons.Find(new[] { _first, _second }, _level, _secondCatalog));
        }

        // The catalog of the file is more important than the catalog for new levels.
        [Test]
        public void Find_LevelInCatalog_IgnoresNewLevelsCatalog()
        {
            // Arrange
            LevelCatalogList.Add(_firstCatalog, _level);

            // Act & Assert
            Assert.AreSame(_first, LevelSeasons.Find(new[] { _first, _second }, _level, _secondCatalog));
        }

        [Test]
        public void Find_NoSeasonFits_ReturnsNull()
        {
            // Arrange
            LevelCatalog otherCatalog = Create(ScriptableObject.CreateInstance<LevelCatalog>());

            // Act & Assert
            Assert.IsNull(LevelSeasons.Find(new[] { _first, _second }, _level, otherCatalog));
        }

        // No file chosen, no catalog, a season without a catalog, a deleted season: no exception.
        [Test]
        public void Find_MissingThings_DoNotThrow()
        {
            // Arrange
            Season withoutCatalog = CreateSeason(null);

            // Act & Assert
            Assert.AreSame(_first, LevelSeasons.Find(new[] { null, withoutCatalog, _first }, null, _firstCatalog));
            Assert.IsNull(LevelSeasons.Find(new[] { withoutCatalog }, _level, null));
        }

        [Test]
        public void Find_NullSeasons_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => LevelSeasons.Find(null, _level, _firstCatalog));
        }

        // The fields are private, so we fill them like the Inspector does.
        private Season CreateSeason(LevelCatalog levelCatalog)
        {
            Season season = Create(ScriptableObject.CreateInstance<Season>());

            SerializedObject serializedSeason = new SerializedObject(season);
            serializedSeason.FindProperty("_levelCatalog").objectReferenceValue = levelCatalog;
            serializedSeason.ApplyModifiedPropertiesWithoutUndo();

            return season;
        }

        private T Create<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
