using System;
using System.Linq;
using Crimedoku.LevelEditor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for Palette: which buttons it has and which one is chosen.
    /// </summary>
    [TestFixture]
    public class PaletteTests
    {
        private Palette<int> _palette;

        [SetUp]
        public void SetUp()
        {
            _palette = new Palette<int>();
        }

        [Test]
        public void Show_TwoItems_HasTwoButtonsAndFirstIsSelected()
        {
            // Act
            Show(3, 5);

            // Assert
            CollectionAssert.AreEqual(new[] { "item 3", "item 5" }, GetButtons().Select(button => button.text));
            Assert.IsTrue(_palette.HasSelection);
            Assert.AreEqual(3, _palette.SelectedKey);
        }

        [Test]
        public void Show_ItemWithTextColor_ButtonHasIt()
        {
            // Act
            _palette.Show(new[]
            {
                new PaletteItem<int>(1, "placed", Color.gray, Color.green),
                new PaletteItem<int>(2, "not placed", Color.gray)
            });

            // Assert
            Button[] buttons = GetButtons().ToArray();
            Assert.AreEqual(Color.green, buttons[0].style.color.value);
            Assert.AreEqual(Color.white, buttons[1].style.color.value);
        }

        // A character is placed after Show: the same button must get the new text colour.
        [Test]
        public void Show_SameKeysNewTextColor_ChangesIt()
        {
            // Arrange
            _palette.Show(new[] { new PaletteItem<int>(1, "a", Color.gray) });

            // Act
            _palette.Show(new[] { new PaletteItem<int>(1, "a", Color.gray, Color.green) });

            // Assert
            Assert.AreEqual(Color.green, GetButtons().Single().style.color.value);
        }

        // It happens after every Undo: the author must not choose the room again.
        [Test]
        public void Show_NewListHasSelectedItem_KeepsIt()
        {
            // Arrange
            Show(3, 5);
            _palette.Select(5);

            // Act
            Show(3, 4, 5);

            // Assert
            Assert.AreEqual(5, _palette.SelectedKey);
        }

        [Test]
        public void Show_NewListHasNoSelectedItem_SelectsFirst()
        {
            // Arrange
            Show(3, 5);
            _palette.Select(5);

            // Act
            Show(1, 2);

            // Assert
            Assert.AreEqual(1, _palette.SelectedKey);
        }

        [Test]
        public void Show_EmptyList_HasNoSelection()
        {
            // Arrange
            Show(3);

            // Act
            Show();

            // Assert
            Assert.IsFalse(_palette.HasSelection);
            CollectionAssert.IsEmpty(GetButtons());
        }

        [Test]
        public void Show_SameKeyTwice_HasOneButton()
        {
            Show(4, 4);
            Assert.AreEqual(1, GetButtons().Length);
        }

        // If the button was made again, a click that is going on now would be lost.
        [Test]
        public void Show_SameKeysNewText_KeepsButton()
        {
            // Arrange
            Show(3);
            Button before = GetButtons()[0];

            // Act
            _palette.Show(new[] { new PaletteItem<int>(3, "new name", Color.red) });

            // Assert
            Assert.AreSame(before, GetButtons()[0]);
            Assert.AreEqual("new name", before.text);
        }

        [Test]
        public void Select_UnknownKey_ThrowsArgumentException()
        {
            Show(3);
            Assert.Throws<ArgumentException>(() => _palette.Select(9));
        }

        private void Show(params int[] keys)
        {
            _palette.Show(keys.Select(key => new PaletteItem<int>(key, $"item {key}", Color.red)));
        }

        private Button[] GetButtons()
        {
            return _palette.Query<Button>().ToList().ToArray();
        }
    }
}
