using System;
using System.Linq;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Presentation.Floors;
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
    /// Tests for the floor part of RoomView. The panel is made without a window:
    /// a VisualElement works without it. The real season of the game is used,
    /// so a broken Season01 is found here too.
    /// A choice in the popup is not tested here: outside of a window UI Toolkit does not
    /// send the change event. What the choice does is tested in RoomFloorsTests.
    /// </summary>
    [TestFixture]
    public class RoomViewTests
    {
        private const string SeasonPath = "Assets/Crimedoku/Seasons/Season01/Season01.asset";

        private LevelDto _level;
        private Season _season;
        private FakeChanger _changer;

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
            _season = AssetDatabase.LoadAssetAtPath<Season>(SeasonPath);
            Assert.IsTrue(_season != null, $"There is no Season at {SeasonPath}.");
            _changer = new FakeChanger();
        }

        [Test]
        public void New_Season_PopupHasDefaultAndAllFloorsOfSeason()
        {
            // Act
            PopupField<string> popup = CreateView(_level.Rooms[0]).Q<PopupField<string>>();

            // Assert
            CollectionAssert.AreEqual(RoomFloors.GetChoices(_season.FloorCatalog), popup.choices);
        }

        // The room of the test level has the floor "dark_brown_oak".
        [Test]
        public void New_RoomWithFloor_PreviewShowsItsPicture()
        {
            // Arrange
            RoomDto room = _level.Rooms[0];

            // Act
            Image preview = CreateView(room).Q<Image>();

            // Assert
            Assert.AreSame(_season.FloorCatalog.GetSprite(room.Floor), preview.sprite);
        }

        // The author sees under the picture if the floor is dark or light.
        [Test]
        public void New_RoomWithFloor_ShowsToneOfItsFloor()
        {
            // Arrange
            RoomDto room = _level.Rooms[0];
            string expected = RoomFloors.GetToneHelp(_season.FloorCatalog.GetTone(room.Floor));

            // Act
            RoomView view = CreateView(room);

            // Assert
            Assert.IsTrue(view.Query<Label>().ToList().Any(label => label.text == expected),
                $"There is no label '{expected}'.");
        }

        // The default choice is an empty string: the popup must accept it as its value.
        [Test]
        public void New_RoomWithoutFloor_PopupShowsDefault()
        {
            // Arrange
            RoomDto room = _level.Rooms[0];
            room.Floor = null;

            // Act
            PopupField<string> popup = CreateView(room).Q<PopupField<string>>();

            // Assert
            Assert.AreEqual(RoomFloors.DefaultChoice, popup.value);
        }

        // A level that is in no season: only the default floor, no picture, no exception.
        // The floor of the room is still in the list (first, see EditorControls.CreatePopup),
        // so the author sees what is in the file.
        [Test]
        public void New_NoSeason_OnlyDefaultAndNoPreview()
        {
            // Act
            RoomView view = new RoomView(_level, _level.Rooms[0], null, _changer);

            // Assert
            CollectionAssert.AreEqual(new[] { _level.Rooms[0].Floor, RoomFloors.DefaultChoice },
                view.Q<PopupField<string>>().choices);
            Assert.IsNull(view.Q<Image>());
        }

        // A broken catalog (no default floor) must not break the whole panel.
        [Test]
        public void New_CatalogWithoutDefaultFloor_ShowsErrorInsteadOfPreview()
        {
            // Arrange
            FloorCatalog emptyCatalog = ScriptableObject.CreateInstance<FloorCatalog>();
            Season brokenSeason = ScriptableObject.CreateInstance<Season>();

            try
            {
                SerializedObject serializedSeason = new SerializedObject(brokenSeason);
                serializedSeason.FindProperty("_floorCatalog").objectReferenceValue = emptyCatalog;
                serializedSeason.ApplyModifiedPropertiesWithoutUndo();

                // Act
                RoomView view = new RoomView(_level, _level.Rooms[0], brokenSeason, _changer);

                // Assert
                Assert.IsNull(view.Q<Image>());
                Assert.IsNotNull(view.Q<HelpBox>());
            }
            finally
            {
                Object.DestroyImmediate(brokenSeason);
                Object.DestroyImmediate(emptyCatalog);
            }
        }

        private RoomView CreateView(RoomDto room)
        {
            return new RoomView(_level, room, _season, _changer);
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
