using System;
using System.Collections.Generic;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Presentation.MapObjects;
using Crimedoku.Presentation.Seasons;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for ObjectLooks (the look popup of an object in the level editor)
    /// and for ObjectLooksView with the real season of the game.
    /// The sofa of TestLevelJson.Valid is 2x1 and has no look.
    /// </summary>
    [TestFixture]
    public class ObjectLooksTests
    {
        private const string SeasonPath = "Assets/Crimedoku/Seasons/Season01/Season01.asset";

        private readonly List<Object> _created = new List<Object>();

        private LevelDto _level;
        private ObjectDto _sofa;
        private ObjectSpriteCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
            _sofa = _level.Objects[0];
            _catalog = CreateCatalog(
                ("green_sofa", "sofa", new[] { CreateSprite(2, 1) }),
                ("red_sofa", "sofa", new[] { CreateSprite(2, 1), CreateSprite(1, 1) }),
                ("tall_sofa", "sofa", new[] { CreateSprite(1, 2) }),
                ("table", "table", new[] { CreateSprite(2, 1) }));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        [Test]
        public void TryGetArea_Sofa_IsTwoByOne()
        {
            // Act
            bool found = ObjectLooks.TryGetArea(_sofa, out MapObjectArea area);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(2, area.Width);
            Assert.AreEqual(1, area.Height);
        }

        // A file with broken cells: the popup must still work.
        [Test]
        public void TryGetArea_NoCorrectCells_ReturnsFalse()
        {
            _sofa.Cells = new[] { null, new[] { 1 } };
            Assert.IsFalse(ObjectLooks.TryGetArea(_sofa, out _));
        }

        // Only sofas, and only those with a 2x1 picture.
        [Test]
        public void GetChoices_Sofa_DefaultThenLooksOfTypeAndSize()
        {
            CollectionAssert.AreEqual(
                new[] { ObjectLooks.DefaultChoice, "green_sofa", "red_sofa" },
                ObjectLooks.GetChoices(_catalog, _sofa));
        }

        [Test]
        public void GetChoices_NoCatalog_OnlyDefault()
        {
            CollectionAssert.AreEqual(new[] { ObjectLooks.DefaultChoice }, ObjectLooks.GetChoices(null, _sofa));
        }

        [Test]
        public void SetChoice_Look_IsWrittenToObject()
        {
            // Act
            ObjectLooks.SetChoice(_sofa, "red_sofa");

            // Assert
            Assert.AreEqual("red_sofa", _sofa.Look);
            Assert.AreEqual("red_sofa", ObjectLooks.GetChoice(_sofa));
        }

        // null, not "": a file with an empty look can not be loaded (LevelMapper throws),
        // and a null look is not written into the file at all.
        [Test]
        public void SetChoice_Default_FileHasNoLookField()
        {
            // Arrange
            ObjectLooks.SetChoice(_sofa, "red_sofa");

            // Act
            ObjectLooks.SetChoice(_sofa, ObjectLooks.DefaultChoice);

            // Assert
            Assert.IsNull(_sofa.Look);
            Assert.AreEqual(ObjectLooks.DefaultChoice, ObjectLooks.GetChoice(_sofa));
            StringAssert.DoesNotContain("\"look\"", LevelJson.Write(_level));
        }

        [Test]
        public void GetText_Default_ShowsLookTheGameTakes()
        {
            Assert.AreEqual("Default (green_sofa)", ObjectLooks.GetText(ObjectLooks.DefaultChoice, _catalog, _sofa));
        }

        [Test]
        public void GetText_DefaultWithoutPicture_SaysPlaceholder()
        {
            // Arrange
            _sofa.Cells = new[] { new[] { 0, 0 }, new[] { 1, 0 }, new[] { 0, 1 }, new[] { 1, 1 } };

            // Act & Assert
            Assert.AreEqual(
                "Default (no picture: placeholder)",
                ObjectLooks.GetText(ObjectLooks.DefaultChoice, _catalog, _sofa));
        }

        // tall_sofa has no 2x1 picture: for example, the sofa was made longer later.
        [Test]
        public void GetText_LookThatDoesNotFit_SaysSo()
        {
            Assert.AreEqual("red_sofa", ObjectLooks.GetText("red_sofa", _catalog, _sofa));
            Assert.AreEqual("tall_sofa (does not fit)", ObjectLooks.GetText("tall_sofa", _catalog, _sofa));
            Assert.AreEqual("table (does not fit)", ObjectLooks.GetText("table", _catalog, _sofa));
        }

        [Test]
        public void NullObject_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ObjectLooks.GetChoice(null));
            Assert.Throws<ArgumentNullException>(() => ObjectLooks.SetChoice(null, "red_sofa"));
            Assert.Throws<ArgumentNullException>(() => ObjectLooks.TryGetArea(null, out _));
        }

        // ---------- The panel with the real season ----------

        // A choice in a popup is not tested: outside of a window UI Toolkit does not send
        // the change event. What a choice does is tested above.
        [Test]
        public void View_RealSeason_RowForEveryObjectWithPreview()
        {
            // Arrange
            Season season = AssetDatabase.LoadAssetAtPath<Season>(SeasonPath);
            Assert.IsTrue(season != null, $"There is no Season at {SeasonPath}.");

            // Act
            ObjectLooksView view = new ObjectLooksView(_level, season, new FakeChanger());

            // Assert
            PopupField<string> popup = view.Q<PopupField<string>>();
            CollectionAssert.AreEqual(ObjectLooks.GetChoices(season.ObjectSpriteCatalog, _sofa), popup.choices);
            Assert.IsTrue(view.Q<Image>().sprite != null, "The season has a 2x1 sofa, so the preview has a picture.");
        }

        [Test]
        public void View_NoSeason_OnlyHelp()
        {
            // Act
            ObjectLooksView view = new ObjectLooksView(_level, null, new FakeChanger());

            // Assert
            Assert.IsNull(view.Q<PopupField<string>>());
        }

        // ---------- Helpers ----------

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

        // A picture of width x height cells, 4 pixels per cell.
        private Sprite CreateSprite(int width, int height)
        {
            Texture2D texture = new Texture2D(width * 4, height * 4);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width * 4, height * 4), new Vector2(0.5f, 0.5f), 4f);

            _created.Add(sprite);
            _created.Add(texture);
            return sprite;
        }

        // Does the change at once, like the window.
        private sealed class FakeChanger : ILevelChanger
        {
            public void Change(Action change)
            {
                change();
            }

            public void ChangeText(Action change)
            {
                change();
            }
        }
    }
}
