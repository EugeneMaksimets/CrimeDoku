using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Solving;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Infrastructure.MapObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.Tests.Infrastructure
{
    /// <summary>
    /// Checks every level of the game: all files from the real LevelCatalog, read with the real
    /// ObjectTypeCatalog. A new level is checked as soon as it is added to the catalog,
    /// no new code is needed.
    /// The game itself does not check that the solution is unique (it can be slow on a phone),
    /// so this test is the place where such a mistake must be found.
    /// </summary>
    [TestFixture]
    public class AllLevelsTests
    {
        // A normal level needs a few milliseconds. With weak clues on a big grid the solver
        // can work for minutes: then the level needs better clues, not more time.
        private static readonly TimeSpan SolverTimeLimit = TimeSpan.FromSeconds(30);

        // One test for each level, so the Test Runner shows which level is broken.
        // LevelLoader also runs LevelValidator: a level that breaks the rules throws here,
        // and the message has all the errors.
        [TestCaseSource(nameof(GetLevelNames))]
        public void Level_IsValidAndHasOnlyOneSolution(string levelName)
        {
            // Arrange
            LevelData level = LoadLevel(levelName);

            // Act
            UniquenessResult result = SolveWithTimeLimit(level);

            // Assert
            // Both solutions are in the message: the author sees how they differ
            // and which clue to add.
            Assert.IsTrue(
                result.IsUnique,
                $"Expected one solution, found {result.Solutions.Count} (the solver stops at 2):\n"
                + string.Join("\n", result.Solutions.Select(Describe)));

            Assert.AreEqual(Describe(level.Solution), Describe(result.Solutions[0]));
        }

        // ---------- Helpers ----------

        // Names, not TextAssets: NUnit calls this before the tests start, and the name
        // is what we see in the Test Runner.
        // Empty slots and repeated names are checked in LevelCatalogTests.
        private static IEnumerable<string> GetLevelNames()
        {
            return LoadAsset<LevelCatalog>(LevelCatalogTests.CatalogPath).Levels
                .Where(file => file != null)
                .Select(file => file.name)
                .ToList();
        }

        private static LevelData LoadLevel(string levelName)
        {
            TextAsset file = LoadAsset<LevelCatalog>(LevelCatalogTests.CatalogPath).Levels
                .First(level => level != null && level.name == levelName);

            ObjectTypeCatalog objectTypes = LoadAsset<ObjectTypeCatalog>(ObjectTypeCatalogTests.CatalogPath);

            return new LevelLoader(objectTypes.CreateTypes()).Load(file.text);
        }

        private static T LoadAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsTrue(asset != null, $"There is no {typeof(T).Name} at {path}.");
            return asset;
        }

        // The solver works in another thread, and the test waits for it only for a limited time.
        // It is safe: the solver does not use Unity, and nobody changes the level.
        // After a fail the token stops the solver, so it does not work in the background.
        private static UniquenessResult SolveWithTimeLimit(LevelData level)
        {
            CancellationTokenSource stop = new CancellationTokenSource();
            Task<UniquenessResult> solving = Task.Run(() => UniquenessSolver.Solve(level, stop.Token));

            if (!solving.Wait(SolverTimeLimit))
            {
                stop.Cancel();
                Assert.Fail($"The solver did not finish in {SolverTimeLimit.TotalSeconds} seconds. Add stronger clues.");
            }

            return solving.Result;
        }

        // "1 (1, 0), 2 (0, 1)": the cell of every character, sorted by id.
        // So equal solutions always give equal texts, and a person can read the difference.
        private static string Describe(Solution solution)
        {
            return string.Join(", ", solution.CharacterIds.Select(id =>
            {
                solution.TryGetPosition(id, out GridPosition position);
                return $"{id} ({position.X}, {position.Y})";
            }));
        }
    }
}
