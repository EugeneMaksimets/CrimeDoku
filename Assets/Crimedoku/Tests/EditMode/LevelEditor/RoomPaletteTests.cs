using System.Collections.Generic;
using System.Linq;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for RoomPalette: which rooms are in the list and which one is chosen.
    /// </summary>
    [TestFixture]
    public class RoomPaletteTests
    {
        private RoomPalette _palette;

        [SetUp]
        public void SetUp()
        {
            _palette = new RoomPalette();
        }

        [Test]
        public void Show_TwoRooms_HasTwoButtonsAndFirstIsSelected()
        {
            // Act
            _palette.Show(CreateRooms(3, 5));

            // Assert
            CollectionAssert.AreEqual(new[] { "3  room.3", "5  room.5" }, GetButtonTexts());
            Assert.AreEqual(3, _palette.SelectedRoomId);
        }

        // It happens after every Undo: the author must not choose the room again.
        [Test]
        public void Show_NewListHasSelectedRoom_KeepsIt()
        {
            // Arrange
            _palette.Show(CreateRooms(3, 5));
            _palette.Select(5);

            // Act
            _palette.Show(CreateRooms(3, 4, 5));

            // Assert
            Assert.AreEqual(5, _palette.SelectedRoomId);
        }

        [Test]
        public void Show_NewListHasNoSelectedRoom_SelectsFirst()
        {
            // Arrange
            _palette.Show(CreateRooms(3, 5));
            _palette.Select(5);

            // Act
            _palette.Show(CreateRooms(1, 2));

            // Assert
            Assert.AreEqual(1, _palette.SelectedRoomId);
        }

        [Test]
        public void Show_NullOrNoRooms_SelectsNothing()
        {
            // Arrange
            _palette.Show(CreateRooms(3));

            // Act & Assert
            _palette.Show(new List<RoomDto>());
            Assert.AreEqual(LevelMap.NoRoom, _palette.SelectedRoomId);
            CollectionAssert.IsEmpty(GetButtonTexts());

            _palette.Show(null);
            Assert.AreEqual(LevelMap.NoRoom, _palette.SelectedRoomId);
        }

        // null, ids that are not positive, and the same id twice.
        [Test]
        public void Show_RoomsWithMistakes_SkipsThem()
        {
            // Arrange
            List<RoomDto> rooms = CreateRooms(0, -1, 4, 4);
            rooms.Insert(0, null);

            // Act
            _palette.Show(rooms);

            // Assert
            CollectionAssert.AreEqual(new[] { "4  room.4" }, GetButtonTexts());
            Assert.AreEqual(4, _palette.SelectedRoomId);
        }

        [Test]
        public void Select_UnknownRoom_SelectsNothing()
        {
            // Arrange
            _palette.Show(CreateRooms(3, 5));

            // Act
            _palette.Select(9);

            // Assert
            Assert.AreEqual(LevelMap.NoRoom, _palette.SelectedRoomId);
        }

        private static List<RoomDto> CreateRooms(params int[] ids)
        {
            return ids.Select(id => new RoomDto { Id = id, NameKey = $"room.{id}" }).ToList();
        }

        private string[] GetButtonTexts()
        {
            return _palette.Query<Button>().ToList().Select(button => button.text).ToArray();
        }
    }
}
