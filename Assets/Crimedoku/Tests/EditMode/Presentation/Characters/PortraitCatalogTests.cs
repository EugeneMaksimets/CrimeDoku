using System.Collections.Generic;
using System.Linq;
using Crimedoku.Presentation.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Characters
{
    /// <summary>
    /// Tests for PortraitCatalog. The first part checks the code with small catalogs
    /// made in the test. The second part checks every portrait catalog asset of the game:
    /// they are filled by hand, and the game skips broken entries without an error.
    /// That every character of a level has a portrait of its season is checked in SeasonTests.
    /// </summary>
    [TestFixture]
    public class PortraitCatalogTests
    {
        private const float Tolerance = 0.0001f;

        // Things made by a test. Not the real assets: we must never destroy those.
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- The code ----------

        [Test]
        public void TryGetSprite_KnownId_ReturnsItsSprite()
        {
            // Arrange
            Sprite butler = CreateSprite("butler");
            PortraitCatalog catalog = CreateCatalog(("lady", CreateSprite("lady")), ("butler", butler));

            // Act
            bool found = catalog.TryGetSprite("butler", out Sprite sprite);

            // Assert
            Assert.IsTrue(found);
            Assert.AreSame(butler, sprite);
        }

        // No default portrait: a stranger's face would look like another person.
        [TestCase("cook")]
        [TestCase(null)]
        public void TryGetSprite_UnknownIdOrNull_ReturnsFalse(string portraitId)
        {
            // Arrange
            PortraitCatalog catalog = CreateCatalog(("lady", CreateSprite("lady")));

            // Act
            bool found = catalog.TryGetSprite(portraitId, out Sprite sprite);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(sprite);
        }

        // Broken lines are skipped, and for a repeated id the first line wins.
        [Test]
        public void PortraitIds_BrokenEntries_AreSkipped()
        {
            // Arrange
            Sprite firstLady = CreateSprite("first lady");
            PortraitCatalog catalog = CreateCatalog(
                ("lady", firstLady),
                ("", CreateSprite("empty")),
                ("maid", null),
                ("lady", CreateSprite("second lady")),
                ("cook", CreateSprite("cook")));

            // Act & Assert
            CollectionAssert.AreEqual(new[] { "lady", "cook" }, catalog.PortraitIds);
            Assert.IsTrue(catalog.TryGetSprite("lady", out Sprite lady));
            Assert.AreSame(firstLady, lady);
        }

        // ---------- The assets of the game ----------

        [Test]
        public void Project_HasPortraitCatalog()
        {
            CollectionAssert.IsNotEmpty(GetCatalogPaths());
        }

        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_EveryEntryHasIdAndSprite(string path)
        {
            // Arrange
            List<(string id, Sprite sprite)> entries = ReadEntries(path);

            // Assert
            CollectionAssert.IsNotEmpty(entries, "The catalog has no portraits.");

            for (int i = 0; i < entries.Count; i++)
            {
                // The number is the same as in the Inspector ("Element 5").
                Assert.IsFalse(string.IsNullOrWhiteSpace(entries[i].id), $"Element {i} has no id.");

                // "!= null", not Assert.IsNotNull: for a deleted picture Unity keeps
                // a C# object that is not a real null.
                Assert.IsTrue(entries[i].sprite != null, $"Portrait '{entries[i].id}' has no sprite.");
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

        // Two ids with one picture are two characters with one face.
        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_SpritesAreUnique(string path)
        {
            // Act
            List<string> repeatedSprites = ReadEntries(path)
                .Where(entry => entry.sprite != null)
                .GroupBy(entry => entry.sprite)
                .Where(group => group.Count() > 1)
                .Select(group => string.Join(", ", group.Select(entry => entry.id)))
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(repeatedSprites);
        }

        // The portrait is cut into a circle on the map, so a picture that is not square
        // would be cut in a wrong place.
        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_EverySpriteIsSquare(string path)
        {
            foreach ((string id, Sprite sprite) in ReadEntries(path).Where(entry => entry.sprite != null))
            {
                Vector2 size = sprite.rect.size;
                Assert.AreEqual(size.x, size.y, Tolerance, $"Portrait '{id}' is {size.x} x {size.y} pixels.");
            }
        }

        // ---------- Helpers ----------

        // Every PortraitCatalog asset in the project: the catalog of a new season is checked at once.
        private static IEnumerable<string> GetCatalogPaths()
        {
            return AssetDatabase.FindAssets($"t:{nameof(PortraitCatalog)}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path);
        }

        // The entries as they are saved, with the broken ones: PortraitIds skips them.
        private static List<(string id, Sprite sprite)> ReadEntries(string path)
        {
            PortraitCatalog catalog = AssetDatabase.LoadAssetAtPath<PortraitCatalog>(path);
            Assert.IsTrue(catalog != null, $"There is no PortraitCatalog at {path}.");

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
        private PortraitCatalog CreateCatalog(params (string id, Sprite sprite)[] entries)
        {
            PortraitCatalog catalog = ScriptableObject.CreateInstance<PortraitCatalog>();
            _created.Add(catalog);

            SerializedObject serializedCatalog = new SerializedObject(catalog);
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
