using System.Collections.Generic;
using System.Linq;
using Crimedoku.Infrastructure.MapObjects;
using Crimedoku.Presentation.MapObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.MapObjects
{
    /// <summary>
    /// Tests for ObjectSpriteCatalog. The first part checks the code with small catalogs
    /// made in the test. The second part checks every object catalog asset of the game
    /// (one for each season): they are filled by hand, and the game skips broken
    /// looks without an error, so only these tests find them.
    /// </summary>
    [TestFixture]
    public class ObjectSpriteCatalogTests
    {
        private const string ObjectTypeCatalogPath = "Assets/Crimedoku/MapObjects/ObjectTypeCatalog.asset";

        // Things made by a test. Not the real assets: we must never destroy those.
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- The size of a picture ----------

        [TestCase(512, 512, 512f, 1, 1)]
        [TestCase(1024, 512, 512f, 2, 1)]
        [TestCase(512, 1024, 512f, 1, 2)]
        [TestCase(64, 64, 64f, 1, 1)]
        public void TryGetCellSize_WholeCells_ReturnsSize(int width, int height, float pixelsPerUnit, int cellsWide, int cellsHigh)
        {
            // Act
            bool found = ObjectSpriteCatalog.TryGetCellSize(CreateSprite(width, height, pixelsPerUnit), out Vector2Int size);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(new Vector2Int(cellsWide, cellsHigh), size);
        }

        // A picture imported with the default 100 Pixels Per Unit: 5.12 cells is not a size.
        [TestCase(512, 512, 100f)]
        [TestCase(100, 100, 512f)]
        public void TryGetCellSize_NotWholeCells_ReturnsFalse(int width, int height, float pixelsPerUnit)
        {
            Assert.IsFalse(ObjectSpriteCatalog.TryGetCellSize(CreateSprite(width, height, pixelsPerUnit), out _));
        }

        [Test]
        public void TryGetCellSize_Null_ReturnsFalse()
        {
            Assert.IsFalse(ObjectSpriteCatalog.TryGetCellSize(null, out _));
        }

        // ---------- The code ----------

        [Test]
        public void TryGetSprite_ChosenLook_ReturnsItsPicture()
        {
            // Arrange
            Sprite garden = CreateCellSprite(2, 1);
            ObjectSpriteCatalog catalog = CreateCatalog(
                ("bench", "bench", new[] { CreateCellSprite(2, 1) }),
                ("garden_bench", "bench", new[] { garden }));

            // Act
            bool found = catalog.TryGetSprite("bench", "garden_bench", 2, 1, out Sprite sprite);

            // Assert
            Assert.IsTrue(found);
            Assert.AreSame(garden, sprite);
        }

        // No look in the level: the first look of the type is the default one.
        [Test]
        public void TryGetSprite_NoLook_ReturnsFirstLookOfType()
        {
            // Arrange
            Sprite first = CreateCellSprite(2, 1);
            ObjectSpriteCatalog catalog = CreateCatalog(
                ("bench", "bench", new[] { first }),
                ("garden_bench", "bench", new[] { CreateCellSprite(2, 1) }));

            // Act & Assert
            Assert.IsTrue(catalog.TryGetSprite("bench", null, 2, 1, out Sprite sprite));
            Assert.AreSame(first, sprite);
        }

        // The chosen look has no 1x2 picture, the next look has one.
        [Test]
        public void TryGetSprite_LookWithoutThisSize_TakesAnotherLookOfType()
        {
            // Arrange
            Sprite vertical = CreateCellSprite(1, 2);
            ObjectSpriteCatalog catalog = CreateCatalog(
                ("bench", "bench", new[] { CreateCellSprite(2, 1) }),
                ("bench_v1", "bench", new[] { vertical }));

            // Act & Assert
            Assert.IsTrue(catalog.TryGetSprite("bench", "bench", 1, 2, out Sprite sprite));
            Assert.AreSame(vertical, sprite);
        }

        // "sofa" is a look of another type: a table must not be drawn as a sofa.
        [Test]
        public void TryGetSprite_LookOfAnotherType_IsNotUsed()
        {
            // Arrange
            Sprite table = CreateCellSprite(2, 1);
            ObjectSpriteCatalog catalog = CreateCatalog(
                ("sofa", "sofa", new[] { CreateCellSprite(2, 1) }),
                ("table", "table", new[] { table }));

            // Act & Assert
            Assert.IsTrue(catalog.TryGetSprite("table", "sofa", 2, 1, out Sprite sprite));
            Assert.AreSame(table, sprite);
        }

        [Test]
        public void TryGetSprite_NoPictureOfThisSize_ReturnsFalse()
        {
            // Arrange
            ObjectSpriteCatalog catalog = CreateCatalog(("sofa", "sofa", new[] { CreateCellSprite(2, 1) }));

            // Act & Assert
            Assert.IsFalse(catalog.TryGetSprite("sofa", null, 1, 1, out Sprite sprite));
            Assert.IsNull(sprite);
        }

        [Test]
        public void TryGetSprite_UnknownType_ReturnsFalse()
        {
            // Arrange
            ObjectSpriteCatalog catalog = CreateCatalog(("sofa", "sofa", new[] { CreateCellSprite(1, 1) }));

            // Act & Assert
            Assert.IsFalse(catalog.TryGetSprite("piano", null, 1, 1, out _));
        }

        [Test]
        public void GetLookIds_OnlyLooksOfTypeWithThisSize_InOrder()
        {
            // Arrange
            ObjectSpriteCatalog catalog = CreateCatalog(
                ("bench", "bench", new[] { CreateCellSprite(2, 1) }),
                ("bench_v1", "bench", new[] { CreateCellSprite(1, 2) }),
                ("garden_bench", "bench", new[] { CreateCellSprite(1, 2), CreateCellSprite(2, 1) }),
                ("sofa", "sofa", new[] { CreateCellSprite(2, 1) }));

            // Act & Assert
            CollectionAssert.AreEqual(new[] { "bench", "garden_bench" }, catalog.GetLookIds("bench", 2, 1));
            CollectionAssert.IsEmpty(catalog.GetLookIds("bench", 2, 2));
            CollectionAssert.IsEmpty(catalog.GetLookIds(null, 2, 1));
        }

        // Broken lines are skipped; a repeated look id and a repeated size: the first one wins.
        [Test]
        public void Lookup_BrokenLooksAndPictures_AreSkipped()
        {
            // Arrange
            Sprite first = CreateCellSprite(1, 1);
            ObjectSpriteCatalog catalog = CreateCatalog(
                ("", "chair", new[] { CreateCellSprite(1, 1) }),
                ("no_type", "", new[] { CreateCellSprite(1, 1) }),
                ("chair", "chair", new[] { null, CreateSprite(512, 512, 100f), first, CreateCellSprite(1, 1) }),
                ("chair", "chair", new[] { CreateCellSprite(1, 1) }));

            // Act & Assert
            CollectionAssert.AreEqual(new[] { "chair" }, catalog.GetLookIds("chair", 1, 1));
            Assert.IsTrue(catalog.TryGetSprite("chair", "chair", 1, 1, out Sprite sprite));
            Assert.AreSame(first, sprite);
            CollectionAssert.IsEmpty(catalog.GetLookIds("", 1, 1));
        }

        [Test]
        public void IsFlat_PicturesOfFlatLook_True_OthersFalse()
        {
            // Arrange
            Sprite rug = CreateCellSprite(2, 1);
            Sprite sofa = CreateCellSprite(2, 1);
            ObjectSpriteCatalog catalog = CreateCatalog(
                ("rug", "rug", new[] { rug }),
                ("sofa", "sofa", new[] { sofa }));
            SetFlat(catalog, 0);

            // Act & Assert
            Assert.IsTrue(catalog.IsFlat(rug));
            Assert.IsFalse(catalog.IsFlat(sofa));
            Assert.IsFalse(catalog.IsFlat(CreateCellSprite(1, 1)), "A picture that is not in the catalog.");
            Assert.IsFalse(catalog.IsFlat(null));
        }

        // ---------- The real assets of the game ----------

        // A rug or a pool with a shadow looks like a thick board lying on the floor.
        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_RugsAndPoolsAreFlat(string path)
        {
            // Arrange
            ObjectSpriteCatalog catalog = AssetDatabase.LoadAssetAtPath<ObjectSpriteCatalog>(path);
            string[] flatTypes = { "rug", "pool" };

            // Act
            List<string> notFlat = ReadLooks(path)
                .Where(look => flatTypes.Contains(look.type))
                .Where(look => look.sprites.Any(sprite => sprite != null && !catalog.IsFlat(sprite)))
                .Select(look => look.id)
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(notFlat);
        }

        // Without this test an empty project would pass all the other tests of the assets.
        [Test]
        public void Project_HasObjectSpriteCatalog()
        {
            CollectionAssert.IsNotEmpty(GetCatalogPaths());
        }

        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_EveryLookHasIdTypeAndPictures(string path)
        {
            // Arrange
            List<(string id, string type, List<Sprite> sprites)> looks = ReadLooks(path);

            // Assert
            CollectionAssert.IsNotEmpty(looks, "The catalog has no looks.");

            for (int i = 0; i < looks.Count; i++)
            {
                // The number is the same as in the Inspector ("Element 5").
                Assert.IsFalse(string.IsNullOrWhiteSpace(looks[i].id), $"Element {i} has no id.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(looks[i].type), $"Look '{looks[i].id}' has no type.");
                CollectionAssert.IsNotEmpty(looks[i].sprites, $"Look '{looks[i].id}' has no pictures.");

                // "!= null", not Assert.IsNotNull: for a deleted picture Unity keeps
                // a C# object that is not a real null.
                Assert.IsTrue(looks[i].sprites.All(sprite => sprite != null), $"Look '{looks[i].id}' has an empty slot.");
            }
        }

        // A typo in the type ("sofaa") would make the look unusable without any error.
        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_EveryTypeIsInObjectTypeCatalog(string path)
        {
            // Arrange
            ObjectTypeCatalog typeCatalog = AssetDatabase.LoadAssetAtPath<ObjectTypeCatalog>(ObjectTypeCatalogPath);
            Assert.IsTrue(typeCatalog != null, $"There is no ObjectTypeCatalog at {ObjectTypeCatalogPath}.");
            ICollection<string> knownTypes = typeCatalog.CreateTypes().Keys.ToList();

            // Act
            List<string> unknown = ReadLooks(path)
                .Where(look => !knownTypes.Contains(look.type))
                .Select(look => $"{look.id}: '{look.type}'")
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(unknown);
        }

        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_LookIdsAreUnique(string path)
        {
            // Act
            List<string> repeated = ReadLooks(path)
                .GroupBy(look => look.id)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(repeated);
        }

        // It finds a new picture with a wrong Pixels Per Unit or a wrong size of the file.
        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_EveryPictureIsWholeCells(string path)
        {
            // Act
            List<string> wrong = ReadLooks(path)
                .SelectMany(look => look.sprites
                    .Where(sprite => sprite != null && !ObjectSpriteCatalog.TryGetCellSize(sprite, out _))
                    .Select(sprite => $"{look.id}: {sprite.name} is {sprite.bounds.size.x} x {sprite.bounds.size.y} units"))
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(wrong);
        }

        // Two pictures of one size in one look: the second one is never drawn.
        [TestCaseSource(nameof(GetCatalogPaths))]
        public void Catalog_LookHasOnePictureOfEachSize(string path)
        {
            // Act
            List<string> repeated = ReadLooks(path)
                .SelectMany(look => look.sprites
                    .Where(sprite => ObjectSpriteCatalog.TryGetCellSize(sprite, out _))
                    .GroupBy(sprite =>
                    {
                        ObjectSpriteCatalog.TryGetCellSize(sprite, out Vector2Int size);
                        return size;
                    })
                    .Where(group => group.Count() > 1)
                    .Select(group => $"{look.id}: two pictures of {group.Key.x}x{group.Key.y}"))
                .ToList();

            // Assert
            CollectionAssert.IsEmpty(repeated);
        }

        // ---------- Helpers ----------

        // Every catalog asset in the project: the catalog of a new season is checked at once.
        private static IEnumerable<string> GetCatalogPaths()
        {
            return AssetDatabase.FindAssets($"t:{nameof(ObjectSpriteCatalog)}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path);
        }

        // The looks as they are saved, with the broken ones: the catalog itself skips them.
        private static List<(string id, string type, List<Sprite> sprites)> ReadLooks(string path)
        {
            ObjectSpriteCatalog catalog = AssetDatabase.LoadAssetAtPath<ObjectSpriteCatalog>(path);
            Assert.IsTrue(catalog != null, $"There is no ObjectSpriteCatalog at {path}.");

            SerializedProperty looks = new SerializedObject(catalog).FindProperty("_looks");
            List<(string id, string type, List<Sprite> sprites)> result = new List<(string, string, List<Sprite>)>();

            for (int i = 0; i < looks.arraySize; i++)
            {
                SerializedProperty look = looks.GetArrayElementAtIndex(i);
                SerializedProperty sprites = look.FindPropertyRelative("_sprites");
                List<Sprite> pictures = new List<Sprite>();

                for (int j = 0; j < sprites.arraySize; j++)
                    pictures.Add(sprites.GetArrayElementAtIndex(j).objectReferenceValue as Sprite);

                result.Add((
                    look.FindPropertyRelative("_id").stringValue,
                    look.FindPropertyRelative("_objectType").stringValue,
                    pictures));
            }

            return result;
        }

        // The fields are private, so we fill them like the Inspector does.
        private ObjectSpriteCatalog CreateCatalog(params (string id, string type, Sprite[] sprites)[] looks)
        {
            ObjectSpriteCatalog catalog = ScriptableObject.CreateInstance<ObjectSpriteCatalog>();
            _created.Add(catalog);

            SerializedObject serializedCatalog = new SerializedObject(catalog);
            SerializedProperty list = serializedCatalog.FindProperty("_looks");
            list.arraySize = looks.Length;

            for (int i = 0; i < looks.Length; i++)
            {
                SerializedProperty look = list.GetArrayElementAtIndex(i);
                look.FindPropertyRelative("_id").stringValue = looks[i].id;
                look.FindPropertyRelative("_objectType").stringValue = looks[i].type;

                SerializedProperty sprites = look.FindPropertyRelative("_sprites");
                sprites.arraySize = looks[i].sprites.Length;

                for (int j = 0; j < looks[i].sprites.Length; j++)
                    sprites.GetArrayElementAtIndex(j).objectReferenceValue = looks[i].sprites[j];
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        private static void SetFlat(ObjectSpriteCatalog catalog, int lookIndex)
        {
            SerializedObject serializedCatalog = new SerializedObject(catalog);
            serializedCatalog.FindProperty("_looks").GetArrayElementAtIndex(lookIndex).FindPropertyRelative("_flat").boolValue = true;
            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
        }

        // A picture of width x height cells, 4 pixels per cell: small and fast.
        private Sprite CreateCellSprite(int width, int height)
        {
            return CreateSprite(width * 4, height * 4, 4f);
        }

        private Sprite CreateSprite(int width, int height, float pixelsPerUnit)
        {
            Texture2D texture = new Texture2D(width, height);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit);

            _created.Add(sprite);
            _created.Add(texture);
            return sprite;
        }
    }
}
