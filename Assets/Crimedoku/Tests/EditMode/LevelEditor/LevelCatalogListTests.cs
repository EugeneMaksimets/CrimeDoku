using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using NUnit.Framework;
using UnityEngine;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for LevelCatalogList. They use a catalog in memory, not the real asset of the game.
    /// LevelCatalogList knows the name of a private field, so a renamed field is found here.
    /// </summary>
    [TestFixture]
    public class LevelCatalogListTests
    {
        private LevelCatalog _catalog;
        private TextAsset _first;
        private TextAsset _second;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            _first = new TextAsset("first");
            _second = new TextAsset("second");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_first);
            Object.DestroyImmediate(_second);
        }

        [Test]
        public void Add_TwoLevels_AreInCatalogInThisOrder()
        {
            // Act
            LevelCatalogList.Add(_catalog, _first);
            LevelCatalogList.Add(_catalog, _second);

            // Assert
            CollectionAssert.AreEqual(new[] { _first, _second }, _catalog.Levels);
            Assert.AreEqual(2, LevelCatalogList.FindNumber(_catalog, _second));
        }

        [Test]
        public void Add_SameLevelTwice_IsThereOnce()
        {
            // Act
            LevelCatalogList.Add(_catalog, _first);
            LevelCatalogList.Add(_catalog, _first);

            // Assert
            Assert.AreEqual(1, _catalog.Levels.Count);
        }

        [Test]
        public void FindNumber_LevelIsNotInCatalog_ReturnsZero()
        {
            Assert.AreEqual(0, LevelCatalogList.FindNumber(_catalog, _first));
        }
    }
}
