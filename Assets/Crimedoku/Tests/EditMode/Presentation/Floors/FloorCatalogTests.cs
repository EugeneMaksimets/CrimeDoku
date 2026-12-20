using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crimedoku.Presentation.Floors;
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
    /// That every floor of a level is in the catalog of its season is checked in SeasonTests.
    /// </summary>
    [TestFixture]
    public class FloorCatalogTests
    {
        private const float Tolerance = 0.0001f;

        // Brightness from 0 to 1. Between the two numbers a floor can have any tone.
        private const float DarkBrightness = 0.4f;
        private const float LightBrightness = 0.6f;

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

        // A floor with a second picture is a chessboard: the cells take the pictures in turn.
        [Test]
        public void GetSprite_FloorWithSecondPicture_MakesChessboard()
        {
            // Arrange
            Sprite light = CreateSprite("light");
            Sprite dark = CreateSprite("dark");
            FloorCatalog catalog = CreateCatalog("oak", ("oak", CreateSprite("oak")), ("checker", light));
            SetSecondSprite(catalog, "checker", dark);

            // Act & Assert
            Assert.AreSame(light, catalog.GetSprite("checker", 0, 0));
            Assert.AreSame(dark, catalog.GetSprite("checker", 1, 0));
            Assert.AreSame(dark, catalog.GetSprite("checker", 0, 1));
            Assert.AreSame(light, catalog.GetSprite("checker", 1, 1));
            Assert.AreSame(light, catalog.GetSprite("checker", 4, 2));
            Assert.AreSame(dark, catalog.GetSprite("checker", 3, 6));
        }

        // The preview in the level editor shows the first picture.
        [Test]
        public void GetSprite_WithoutPosition_ReturnsFirstPicture()
        {
            // Arrange
            Sprite light = CreateSprite("light");
            FloorCatalog catalog = CreateCatalog("oak", ("oak", CreateSprite("oak")), ("checker", light));
            SetSecondSprite(catalog, "checker", CreateSprite("dark"));

            // Act & Assert
            Assert.AreSame(light, catalog.GetSprite("checker"));
        }

        // A usual floor has one picture: every cell gets it.
        [Test]
        public void GetSprite_FloorWithoutSecondPicture_SameOnEveryCell()
        {
            // Arrange
            Sprite oak = CreateSprite("oak");
            FloorCatalog catalog = CreateCatalog("oak", ("oak", oak));

            // Act & Assert
            Assert.AreSame(oak, catalog.GetSprite("oak", 0, 0));
            Assert.AreSame(oak, catalog.GetSprite("oak", 1, 0));
            Assert.AreSame(oak, catalog.GetSprite(null, 2, 3));
        }

        [Test]
        public void GetTone_KnownId_ReturnsItsTone()
        {
            // Arrange
            FloorCatalog catalog = CreateCatalog("oak", ("oak", CreateSprite("oak")), ("marble", CreateSprite("marble")));
            SetTone(catalog, "marble", FloorTone.Light);

            // Act & Assert
            Assert.AreEqual(FloorTone.Light, catalog.GetTone("marble"));
            Assert.AreEqual(FloorTone.Dark, catalog.GetTone("oak"));
        }

        // The tone must belong to the picture that GetSprite gives, so the same default rules.
        [Test]
        public void GetTone_NullOrUnknownId_ReturnsToneOfDefaultFloor()
        {
            // Arrange
            FloorCatalog catalog = CreateCatalog("marble", ("oak", CreateSprite("oak")), ("marble", CreateSprite("marble")));
            SetTone(catalog, "marble", FloorTone.Light);

            // Act & Assert
            Assert.AreEqual(FloorTone.Light, catalog.GetTone(null));
            Assert.AreEqual(FloorTone.Light, catalog.GetTone("stone"));
        }

        [Test]
        public void GetTone_NoDefaultFloor_Throws()
        {
            // Arrange
            FloorCatalog catalog = CreateCatalog("marble", ("oak", CreateSprite("oak")));

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => catalog.GetTone(null));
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
            List<(string id, Sprite sprite, Sprite second)> entries = ReadEntries(path);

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

            // Assert
            CollectionAssert.Contains(catalog.FloorIds, catalog.DefaultFloorId);
        }

        // One floor picture must cover exactly one cell (1 cell = 1 unit), the second picture
        // of a chessboard floor too. It finds a new picture with a wrong Pixels Per Unit.
        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_EverySpriteIsOneCell(string path)
        {
            foreach ((string id, Sprite sprite, Sprite second) in ReadEntries(path))
            {
                foreach (Sprite picture in new[] { sprite, second }.Where(item => item != null))
                {
                    Vector3 size = picture.bounds.size;

                    Assert.AreEqual(1f, size.x, Tolerance, $"Floor '{id}' ({picture.name}) is {size.x} units wide.");
                    Assert.AreEqual(1f, size.y, Tolerance, $"Floor '{id}' ({picture.name}) is {size.y} units high.");
                }
            }
        }

        // The tone is set by hand, so it is easy to forget it for a new floor
        // (a new line in the Inspector gets Dark). A clearly dark picture must be Dark,
        // a clearly light one Light. A floor in the middle (the checkerboard) can be any tone.
        // A chessboard floor is seen as both pictures together, so we take their middle.
        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_ToneMatchesBrightnessOfPicture(string path)
        {
            FloorCatalog catalog = AssetDatabase.LoadAssetAtPath<FloorCatalog>(path);

            foreach ((string id, Sprite sprite, Sprite second) in ReadEntries(path).Where(entry => entry.sprite != null))
            {
                float brightness = second != null
                    ? (GetBrightness(sprite) + GetBrightness(second)) / 2f
                    : GetBrightness(sprite);

                if (brightness < DarkBrightness)
                    Assert.AreEqual(FloorTone.Dark, catalog.GetTone(id), $"Floor '{id}' is dark ({brightness:0.00}).");

                if (brightness > LightBrightness)
                    Assert.AreEqual(FloorTone.Light, catalog.GetTone(id), $"Floor '{id}' is light ({brightness:0.00}).");
            }
        }

        // ---------- Helpers ----------

        // The average brightness of a picture, from 0 (black) to 1 (white).
        // The texture of a sprite can not be read (Read/Write is off to save memory),
        // so we read the PNG file itself.
        private float GetBrightness(Sprite sprite)
        {
            byte[] file = File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite.texture));
            Texture2D texture = new Texture2D(2, 2);
            _created.Add(texture);
            texture.LoadImage(file);

            Color32[] pixels = texture.GetPixels32();
            double sum = 0;

            foreach (Color32 pixel in pixels)
                sum += 0.299 * pixel.r + 0.587 * pixel.g + 0.114 * pixel.b;

            return (float)(sum / pixels.Length / 255.0);
        }

        private static void SetSecondSprite(FloorCatalog catalog, string id, Sprite sprite)
        {
            SerializedObject serializedCatalog = new SerializedObject(catalog);
            SerializedProperty list = serializedCatalog.FindProperty("_entries");

            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);

                if (entry.FindPropertyRelative("_id").stringValue == id)
                    entry.FindPropertyRelative("_secondSprite").objectReferenceValue = sprite;
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetTone(FloorCatalog catalog, string id, FloorTone tone)
        {
            SerializedObject serializedCatalog = new SerializedObject(catalog);
            SerializedProperty list = serializedCatalog.FindProperty("_entries");

            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);

                if (entry.FindPropertyRelative("_id").stringValue == id)
                    entry.FindPropertyRelative("_tone").enumValueIndex = (int)tone;
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
        }

        // Every FloorCatalog asset in the project: the catalog of a new season is checked at once.
        private static IEnumerable<string> GetCatalogPaths()
        {
            return AssetDatabase.FindAssets($"t:{nameof(FloorCatalog)}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path);
        }

        // The entries as they are saved, with the broken ones: FloorIds skips them.
        // second is the picture of every second cell of a chessboard floor, or null.
        private static List<(string id, Sprite sprite, Sprite second)> ReadEntries(string path)
        {
            FloorCatalog catalog = AssetDatabase.LoadAssetAtPath<FloorCatalog>(path);
            Assert.IsTrue(catalog != null, $"There is no FloorCatalog at {path}.");

            SerializedProperty entries = new SerializedObject(catalog).FindProperty("_entries");
            List<(string id, Sprite sprite, Sprite second)> result = new List<(string id, Sprite sprite, Sprite second)>();

            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                result.Add((
                    entry.FindPropertyRelative("_id").stringValue,
                    entry.FindPropertyRelative("_sprite").objectReferenceValue as Sprite,
                    entry.FindPropertyRelative("_secondSprite").objectReferenceValue as Sprite));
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
