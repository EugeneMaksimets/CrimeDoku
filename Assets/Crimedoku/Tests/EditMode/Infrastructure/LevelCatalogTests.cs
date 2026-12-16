using System.Collections.Generic;
using System.Linq;
using Crimedoku.Infrastructure.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.Tests.Infrastructure
{
    /// <summary>
    /// Tests for the real LevelCatalog asset of the game, not for a test copy.
    /// The list is filled by hand in the Inspector, so they look for mistakes of a person:
    /// an empty slot, a level added twice, a new file that is not in the list.
    /// They do not check the levels themselves, only the list.
    /// </summary>
    [TestFixture]
    public class LevelCatalogTests
    {
        private const string LevelsFolder = "Assets/Crimedoku/Levels";
        internal const string CatalogPath = LevelsFolder + "/LevelCatalog.asset";

        private LevelCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            Assert.IsTrue(_catalog != null, $"There is no LevelCatalog at {CatalogPath}.");
        }

        // Without this test an empty catalog would pass all the other tests.
        [Test]
        public void Levels_IsNotEmpty()
        {
            Assert.Greater(_catalog.Levels.Count, 0);
        }

        // An empty slot, or a slot whose file was deleted ("Missing" in the Inspector).
        [Test]
        public void Levels_HaveNoEmptySlots()
        {
            for (int i = 0; i < _catalog.Levels.Count; i++)
            {
                // "!= null", not Assert.IsNotNull: for a deleted file Unity can keep a C# object
                // that is not a real null. Only the Unity operator sees that the file is gone.
                Assert.IsTrue(_catalog.Levels[i] != null, $"Slot {i} of the catalog is empty.");
            }
        }

        // The file name is the id of the level: the progress of the player will be saved by it.
        // This finds a level added twice, and also two files with one name in different folders.
        [Test]
        public void Levels_HaveUniqueNames()
        {
            // Act
            List<string> repeatedNames = _catalog.Levels
                .Where(level => level != null)
                .GroupBy(level => level.name)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(repeatedNames);
        }

        // The easiest mistake: the file is ready, but nobody added it to the catalog.
        // Then the level is not in the game, and there is no error.
        [Test]
        public void Levels_ContainEveryJsonFileOfFolder()
        {
            // Arrange
            List<string> catalogPaths = _catalog.Levels
                .Where(level => level != null)
                .Select(level => AssetDatabase.GetAssetPath(level))
                .ToList();

            // Act
            // FindAssets also looks in the folders inside LevelsFolder.
            List<string> forgottenPaths = AssetDatabase
                .FindAssets($"t:{nameof(TextAsset)}", new[] { LevelsFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".json"))
                .Except(catalogPaths)
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(forgottenPaths);
        }
    }
}
