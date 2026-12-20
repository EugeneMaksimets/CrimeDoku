using System.Collections.Generic;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Presentation.Characters;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for CharacterPortraits: the choices and the texts of the portrait popup,
    /// and the free portrait of a new character.
    /// The test level has master (1), maid (2) and gardener (3).
    /// </summary>
    [TestFixture]
    public class CharacterPortraitsTests
    {
        private LevelDto _level;
        private PortraitCatalog _catalog;
        private readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
            _catalog = CreateCatalog("master", "maid", "butler");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        [Test]
        public void GetChoices_PortraitOfSeason_AreAllPortraitsOfCatalog()
        {
            CollectionAssert.AreEqual(
                new[] { "master", "maid", "butler" },
                CharacterPortraits.GetChoices(_catalog, "maid"));
        }

        // The popup must show the current value, so the author sees the mistake.
        [Test]
        public void GetChoices_PortraitNotInSeason_IsFirst()
        {
            CollectionAssert.AreEqual(
                new[] { "gardener", "master", "maid", "butler" },
                CharacterPortraits.GetChoices(_catalog, "gardener"));
        }

        [Test]
        public void GetChoices_NoCatalog_OnlyCurrentPortrait()
        {
            CollectionAssert.AreEqual(new[] { "maid" }, CharacterPortraits.GetChoices(null, "maid"));
        }

        [Test]
        public void GetText_FreePortrait_IsId()
        {
            Assert.AreEqual("butler", CharacterPortraits.GetText(_level, 2, "butler", _catalog));
        }

        // The own portrait of the character is not "taken".
        [Test]
        public void GetText_OwnPortrait_IsId()
        {
            Assert.AreEqual("maid", CharacterPortraits.GetText(_level, 2, "maid", _catalog));
        }

        [Test]
        public void GetText_PortraitOfOtherCharacter_NamesIt()
        {
            Assert.AreEqual("master (character 1)", CharacterPortraits.GetText(_level, 2, "master", _catalog));
        }

        [Test]
        public void GetText_PortraitNotInSeason_SaysIt()
        {
            Assert.AreEqual(
                "gardener (not in this season)",
                CharacterPortraits.GetText(_level, 3, "gardener", _catalog));
        }

        [Test]
        public void FindFree_AllTaken_ReturnsFirst()
        {
            Assert.AreEqual("master", CharacterPortraits.FindFree(_level, new[] { "master", "maid" }, 4));
        }

        // The fields are private, so we fill them like the Inspector does.
        private PortraitCatalog CreateCatalog(params string[] ids)
        {
            PortraitCatalog catalog = ScriptableObject.CreateInstance<PortraitCatalog>();
            _created.Add(catalog);

            SerializedObject serializedCatalog = new SerializedObject(catalog);
            SerializedProperty list = serializedCatalog.FindProperty("_entries");
            list.arraySize = ids.Length;

            for (int i = 0; i < ids.Length; i++)
            {
                Texture2D texture = new Texture2D(1, 1);
                Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                _created.Add(texture);
                _created.Add(sprite);

                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_id").stringValue = ids[i];
                entry.FindPropertyRelative("_sprite").objectReferenceValue = sprite;
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }
    }
}
