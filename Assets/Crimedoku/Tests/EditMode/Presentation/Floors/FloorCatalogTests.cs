using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Presentation.Floors;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Floors
{
    /// <summary>
    /// Tests for FloorCatalog. The first part checks the code with small catalogs
    /// made in the test. The second part checks every floor catalog asset of the game
    /// (one for each season): they are filled by hand, so a person can make a mistake.
    /// The game skips broken entries without an error, so only these tests find them.
    /// </summary>
    [TestFixture]
    public class FloorCatalogTests
    {
        private const float Tolerance = 0.0001f;

        // Things made by a test. Not the real assets: we must never destroy those.
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            // Unity does not delete ScriptableObjects, sprites and textures by itself.
            foreach (UnityEngine.Object created in _created)
                UnityEngine.Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- The code ----------

        [Test]
        public void GetSprite_KnownId_ReturnsItsSprite()
        {
            // Arrange
            Sprite oak = CreateSprite("oak");
            Sprite grass = CreateSprite("grass");
            FloorCatalog catalog = CreateCatalog("oak", ("oak", oak), ("grass", grass));

            // Act & Assert
            Assert.AreSame(grass, catalog.GetSprite("grass"));
        }

        [Test]
        public void GetSprite_Null_ReturnsDefaultFloor()
        {
            // Arrange
            Sprite oak = CreateSprite("oak");
            FloorCatalog catalog = CreateCatalog("oak", ("oak", oak), ("grass", CreateSprite("grass")));

            // Act & Assert
            Assert.AreSame(oak, catalog.GetSprite(null));
        }

        // A level can name a floor that was removed from the catalog: the game still works.
        [Test]
        public void GetSprite_UnknownId_ReturnsDefaultFloor()
        {
            // Arrange
            Sprite oak = CreateSprite("oak");
            FloorCatalog catalog = CreateCatalog("oak", ("oak", oak));

            // Act & Assert
            Assert.AreSame(oak, catalog.GetSprite("marble"));
        }

        [Test]
        public void GetSprite_NoDefaultFloor_ThrowsWithItsId()
        {
            // Arrange
            FloorCatalog catalog = CreateCatalog("marble", ("oak", CreateSprite("oak")));

            // Act
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => catalog.GetSprite(null));

            // Assert
            StringAssert.Contains("marble", exception.Message);
        }

        // Broken entries are skipped; for a repeated id the first entry wins.
        [Test]
        public void FloorIds_BrokenEntries_AreSkipped()
        {
            // Arrange
            Sprite oak = CreateSprite("oak");
            FloorCatalog catalog = CreateCatalog(
                "oak",
                ("oak", oak),
                ("", CreateSprite("empty")),
                ("no_sprite", null),
                ("oak", CreateSprite("second oak")));

            // Act & Assert
            CollectionAssert.AreEqual(new[] { "oak" }, catalog.FloorIds);
            Assert.AreSame(oak, catalog.GetSprite("oak"));
        }

        // ---------- The real assets of the game ----------

        // Without this test an empty project would pass all the other tests of the assets.
        [Test]
        public void Project_HasFloorCatalog()
        {
            CollectionAssert.IsNotEmpty(GetCatalogPaths());
        }

        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_EveryEntryHasIdAndSprite(string path)
        {
            // Arrange
            List<(string id, Sprite sprite)> entries = ReadEntries(path);

            // Assert
            CollectionAssert.IsNotEmpty(entries, "The catalog has no floors.");

            for (int i = 0; i < entries.Count; i++)
            {
                // The number is the same as in the Inspector ("Element 5").
                Assert.IsFalse(string.IsNullOrWhiteSpace(entries[i].id), $"Element {i} has no id.");

                // "!= null", not Assert.IsNotNull: for a deleted picture Unity keeps
                // a C# object that is not a real null.
                Assert.IsTrue(entries[i].sprite != null, $"Floor '{entries[i].id}' has no sprite.");
            }
        }

        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_IdsAreUnique(string path)
        {
            // Act
            List<string> repeatedIds = ReadEntries(path)
                .GroupBy(entry => entry.id)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(repeatedIds);
        }

        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_DefaultFloorIsInList(string path)
        {
            // Arrange
            FloorCatalog catalog = AssetDatabase.LoadAssetAtPath<FloorCatalog>(path);
            string defaultId = new SerializedObject(catalog).FindProperty("_defaultFloorId").stringValue;

            // Assert
            CollectionAssert.Contains(catalog.FloorIds, defaultId);
        }

        // One floor picture must cover exactly one cell (1 cell = 1 unit).
        // It finds a new picture with a wrong Pixels Per Unit.
        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_EverySpriteIsOneCell(string path)
        {
            foreach ((string id, Sprite sprite) in ReadEntries(path).Where(entry => entry.sprite != null))
            {
                Vector3 size = sprite.bounds.size;

                Assert.AreEqual(1f, size.x, Tolerance, $"Floor '{id}' is {size.x} units wide.");
                Assert.AreEqual(1f, size.y, Tolerance, $"Floor '{id}' is {size.y} units high.");
            }
        }

        // A floor that is in no catalog is drawn as the default floor without any error,
        // so this is the only place where such a mistake is found.
        // When the Season asset exists (step 5V), this test will check that a level
        // uses only the floors of its own season.
        [Test]
        public void Levels_EveryFloorIsInCatalog()
        {
            // Arrange
            HashSet<string> knownIds = new HashSet<string>(
                GetCatalogPaths().SelectMany(path => AssetDatabase.LoadAssetAtPath<FloorCatalog>(path).FloorIds));

            LevelCatalog levels = AssetDatabase.LoadAssetAtPath<LevelCatalog>(LevelCatalogTests.CatalogPath);
            Assert.IsTrue(levels != null, $"There is no LevelCatalog at {LevelCatalogTests.CatalogPath}.");

            // Act
            // Only the file is read, not the whole level: the floors are in the rooms of the file.
            // Empty slots are checked in LevelCatalogTests.
            List<string> unknownFloors = levels.Levels
                .Where(level => level != null)
                .SelectMany(level => LevelJson.Read(level.text).Rooms
                    .Where(room => room.Floor != null && !knownIds.Contains(room.Floor))
                    .Select(room => $"{level.name}, room {room.Id}: '{room.Floor}'"))
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(unknownFloors);
        }

        // ---------- Helpers ----------

        // Every FloorCatalog asset in the project: the catalog of a new season is checked at once.
        private static IEnumerable<string> GetCatalogPaths()
        {
            return AssetDatabase.FindAssets($"t:{nameof(FloorCatalog)}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path);
        }

        // The entries as they are saved, with the broken ones: FloorIds skips them.
        private static List<(string id, Sprite sprite)> ReadEntries(string path)
        {
            FloorCatalog catalog = AssetDatabase.LoadAssetAtPath<FloorCatalog>(path);
            Assert.IsTrue(catalog != null, $"There is no FloorCatalog at {path}.");

            SerializedProperty entries = new SerializedObject(catalog).FindProperty("_entries");
            List<(string id, Sprite sprite)> result = new List<(string id, Sprite sprite)>();

            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                result.Add((
                    entry.FindPropertyRelative("_id").stringValue,
                    entry.FindPropertyRelative("_sprite").objectReferenceValue as Sprite));
            }

            return result;
        }

        // The fields are private, so we fill them like the Inspector does.
        private FloorCatalog CreateCatalog(string defaultId, params (string id, Sprite sprite)[] entries)
        {
            FloorCatalog catalog = ScriptableObject.CreateInstance<FloorCatalog>();
            _created.Add(catalog);

            SerializedObject serializedCatalog = new SerializedObject(catalog);
            serializedCatalog.FindProperty("_defaultFloorId").stringValue = defaultId;

            SerializedProperty list = serializedCatalog.FindProperty("_entries");
            list.arraySize = entries.Length;

            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_id").stringValue = entries[i].id;
                entry.FindPropertyRelative("_sprite").objectReferenceValue = entries[i].sprite;
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        private Sprite CreateSprite(string spriteName)
        {
            Texture2D texture = new Texture2D(1, 1);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            sprite.name = spriteName;

            _created.Add(sprite);
            _created.Add(texture);
            return sprite;
        }
    }
}
