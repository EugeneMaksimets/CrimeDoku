using System;
using System.Collections.Generic;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Presentation.Floors;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for RoomFloors: the floor popup of a room in the level editor.
    /// The floor catalog is made in memory, not the real asset of the game.
    /// </summary>
    [TestFixture]
    public class RoomFloorsTests
    {
        private readonly List<Object> _created = new List<Object>();

        private FloorCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = CreateCatalog("oak", "oak", "grass", "marble");
            SetTone(_catalog, "marble", FloorTone.Light);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        [Test]
        public void GetChoices_Catalog_DefaultFirstThenFloorsOfCatalog()
        {
            CollectionAssert.AreEqual(
                new[] { RoomFloors.DefaultChoice, "oak", "grass", "marble" },
                RoomFloors.GetChoices(_catalog));
        }

        // The level is in no season: the author can only leave the default floor.
        [Test]
        public void GetChoices_NoCatalog_OnlyDefault()
        {
            CollectionAssert.AreEqual(new[] { RoomFloors.DefaultChoice }, RoomFloors.GetChoices(null));
        }

        [Test]
        public void GetChoice_RoomWithoutFloor_IsDefault()
        {
            Assert.AreEqual(RoomFloors.DefaultChoice, RoomFloors.GetChoice(new RoomDto { Id = 1 }));
        }

        [Test]
        public void GetChoice_RoomWithFloor_IsItsFloor()
        {
            Assert.AreEqual("grass", RoomFloors.GetChoice(new RoomDto { Id = 1, Floor = "grass" }));
        }

        [Test]
        public void SetChoice_Floor_IsWrittenToRoom()
        {
            // Arrange
            RoomDto room = new RoomDto { Id = 1 };

            // Act
            RoomFloors.SetChoice(room, "grass");

            // Assert
            Assert.AreEqual("grass", room.Floor);
        }

        // null, not "": a file with an empty floor can not be loaded (LevelMapper throws).
        [Test]
        public void SetChoice_Default_RoomHasNoFloor()
        {
            // Arrange
            RoomDto room = new RoomDto { Id = 1, Floor = "grass" };

            // Act
            RoomFloors.SetChoice(room, RoomFloors.DefaultChoice);

            // Assert
            Assert.IsNull(room.Floor);
        }

        // The whole way: the default choice writes no "floor" field into the file.
        [Test]
        public void SetChoice_Default_FileHasNoFloorField()
        {
            // Arrange
            LevelDto level = LevelJson.Read(TestLevelJson.Valid);
            RoomDto room = level.Rooms[0];
            RoomFloors.SetChoice(room, "grass");

            // Act
            RoomFloors.SetChoice(room, RoomFloors.DefaultChoice);

            // Assert
            StringAssert.DoesNotContain("\"floor\"", LevelJson.Write(level));
        }

        [Test]
        public void GetText_Default_ShowsDefaultFloorOfCatalogAndItsTone()
        {
            Assert.AreEqual("Default (oak, dark)", RoomFloors.GetText(RoomFloors.DefaultChoice, _catalog));
        }

        [Test]
        public void GetText_FloorOfCatalog_IsItsIdAndTone()
        {
            Assert.AreEqual("grass (dark)", RoomFloors.GetText("grass", _catalog));
            Assert.AreEqual("marble (light)", RoomFloors.GetText("marble", _catalog));
        }

        // A broken catalog has no default floor, so there is no tone, but the text still works.
        [Test]
        public void GetText_DefaultNotInCatalog_ShowsOnlyItsId()
        {
            // Arrange
            FloorCatalog broken = CreateCatalog("stone", "grass");

            // Act & Assert
            Assert.AreEqual("Default (stone)", RoomFloors.GetText(RoomFloors.DefaultChoice, broken));
        }

        [Test]
        public void GetToneHelp_EachTone_SaysWhichGridLines()
        {
            StringAssert.Contains("dark", RoomFloors.GetToneHelp(FloorTone.Light));
            StringAssert.Contains("light", RoomFloors.GetToneHelp(FloorTone.Dark));
            StringAssert.Contains("gold", RoomFloors.GetToneHelp(FloorTone.Mixed));
        }

        // A floor of another era, or a typo in the file: the author must see the mistake.
        [Test]
        public void GetText_FloorNotInCatalog_SaysSo()
        {
            Assert.AreEqual("stone (not in this season)", RoomFloors.GetText("stone", _catalog));
            Assert.AreEqual("stone (not in this season)", RoomFloors.GetText("stone", null));
        }

        [Test]
        public void GetText_DefaultWithoutCatalog_IsDefault()
        {
            Assert.AreEqual("Default", RoomFloors.GetText(RoomFloors.DefaultChoice, null));
        }

        [Test]
        public void GetChoiceAndSetChoice_NullRoom_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => RoomFloors.GetChoice(null));
            Assert.Throws<ArgumentNullException>(() => RoomFloors.SetChoice(null, "oak"));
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

        // The fields are private, so we fill them like the Inspector does.
        private FloorCatalog CreateCatalog(string defaultId, params string[] ids)
        {
            FloorCatalog catalog = ScriptableObject.CreateInstance<FloorCatalog>();
            _created.Add(catalog);

            SerializedObject serializedCatalog = new SerializedObject(catalog);
            serializedCatalog.FindProperty("_defaultFloorId").stringValue = defaultId;

            SerializedProperty list = serializedCatalog.FindProperty("_entries");
            list.arraySize = ids.Length;

            for (int i = 0; i < ids.Length; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_id").stringValue = ids[i];
                entry.FindPropertyRelative("_sprite").objectReferenceValue = CreateSprite(ids[i]);
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        // A catalog skips an entry without a sprite, so every floor needs one.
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
