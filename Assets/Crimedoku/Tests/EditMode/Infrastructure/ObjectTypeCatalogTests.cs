using System;
using System.Collections.Generic;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Infrastructure.MapObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.Tests.Infrastructure
{
    /// <summary>
    /// Tests for ObjectTypeCatalog. The first part checks the code with small catalogs
    /// made in the test. The second part checks the real asset of the game:
    /// it is filled by hand in the Inspector, so a person can make a mistake there.
    /// </summary>
    [TestFixture]
    public class ObjectTypeCatalogTests
    {
        internal const string CatalogPath = "Assets/Crimedoku/MapObjects/ObjectTypeCatalog.asset";

        // The catalog made by the test, or null. Not the real asset: we must never destroy that one.
        private ObjectTypeCatalog _testCatalog;

        [TearDown]
        public void TearDown()
        {
            // Unity does not delete a ScriptableObject by itself when the test ends.
            if (_testCatalog != null)
                UnityEngine.Object.DestroyImmediate(_testCatalog);
        }

        // ---------- The code ----------

        [Test]
        public void CreateTypes_TwoEntries_ReturnsBothTypes()
        {
            // Arrange
            ObjectTypeCatalog catalog = CreateCatalog(
                "{ \"_id\": \"sofa\", \"_canStandOn\": true }, { \"_id\": \"table\", \"_canStandOn\": false }");

            // Act
            IReadOnlyDictionary<string, MapObjectType> types = catalog.CreateTypes();

            // Assert
            Assert.AreEqual(2, types.Count);

            // The key and the id of the type must be the same: clues compare the ids.
            Assert.AreEqual("sofa", types["sofa"].Id);
            Assert.IsTrue(types["sofa"].CanStandOn);
            Assert.AreEqual("table", types["table"].Id);
            Assert.IsFalse(types["table"].CanStandOn);
        }

        [Test]
        public void CreateTypes_NoEntries_ReturnsEmptyDictionary()
        {
            Assert.AreEqual(0, CreateCatalog("").CreateTypes().Count);
        }

        // The "+" button in the Inspector copies the last entry, so this is an easy mistake.
        [Test]
        public void CreateTypes_RepeatedId_ThrowsWithThisId()
        {
            // Arrange
            ObjectTypeCatalog catalog = CreateCatalog(
                "{ \"_id\": \"sofa\", \"_canStandOn\": true }, { \"_id\": \"sofa\", \"_canStandOn\": false }");

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => catalog.CreateTypes());

            // Assert
            StringAssert.Contains("sofa", exception.Message);
        }

        [TestCase("")]
        [TestCase("  ")]
        public void CreateTypes_EmptyId_ThrowsWithNumberOfEntry(string id)
        {
            // Arrange
            // The second entry is empty, so the number is 1, as in the Inspector ("Element 1").
            ObjectTypeCatalog catalog = CreateCatalog(
                $"{{ \"_id\": \"sofa\", \"_canStandOn\": true }}, {{ \"_id\": \"{id}\", \"_canStandOn\": true }}");

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => catalog.CreateTypes());

            // Assert
            StringAssert.Contains("element 1", exception.Message);
        }

        // ---------- The real asset ----------

        // It also finds empty and repeated ids in the asset: then CreateTypes throws.
        [Test]
        public void RealCatalog_HasTypes()
        {
            Assert.Greater(LoadRealCatalog().CreateTypes().Count, 0);
        }

        // Not the whole list, only examples of both kinds: if someone changes "can stand on",
        // the solutions of the ready levels can become wrong.
        [TestCase("sofa", true)]
        [TestCase("rug", true)]
        [TestCase("table", false)]
        [TestCase("plant", false)]
        [TestCase("fireplace", false)]
        [TestCase("office_table", false)]
        public void RealCatalog_KnownType_HasCorrectCanStandOn(string id, bool expected)
        {
            // Act
            IReadOnlyDictionary<string, MapObjectType> types = LoadRealCatalog().CreateTypes();

            // Assert
            Assert.IsTrue(types.ContainsKey(id), $"There is no type '{id}' in the catalog.");
            Assert.AreEqual(expected, types[id].CanStandOn);
        }

        // ---------- Helpers ----------

        // The list in the catalog is private, so we fill it like Unity does: from serialized data.
        // "_entries", "_id" and "_canStandOn" are the names of the private fields.
        private ObjectTypeCatalog CreateCatalog(string entriesJson)
        {
            _testCatalog = ScriptableObject.CreateInstance<ObjectTypeCatalog>();
            JsonUtility.FromJsonOverwrite($"{{ \"_entries\": [{entriesJson}] }}", _testCatalog);
            return _testCatalog;
        }

        private static ObjectTypeCatalog LoadRealCatalog()
        {
            ObjectTypeCatalog catalog = AssetDatabase.LoadAssetAtPath<ObjectTypeCatalog>(CatalogPath);
            Assert.IsTrue(catalog != null, $"There is no ObjectTypeCatalog at {CatalogPath}.");
            return catalog;
        }
    }
}
