using Crimedoku.LevelEditor;
using NUnit.Framework;
using UnityEngine;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for EditorHotkeys: which key does what in the level editor.
    /// </summary>
    [TestFixture]
    public class EditorHotkeysTests
    {
        [TestCase(KeyCode.Alpha1, EditorHotkey.RoomsMode)]
        [TestCase(KeyCode.Alpha2, EditorHotkey.ObjectsMode)]
        [TestCase(KeyCode.Alpha3, EditorHotkey.CharactersMode)]
        [TestCase(KeyCode.Keypad1, EditorHotkey.RoomsMode)]
        [TestCase(KeyCode.Keypad3, EditorHotkey.CharactersMode)]
        [TestCase(KeyCode.Alpha4, EditorHotkey.None)]
        [TestCase(KeyCode.Z, EditorHotkey.None)]
        public void Find_WithoutCommand_OnlyNumbersOpenModes(KeyCode key, EditorHotkey expected)
        {
            Assert.AreEqual(expected, EditorHotkeys.Find(key, false));
        }

        [TestCase(KeyCode.Z, EditorHotkey.Undo)]
        [TestCase(KeyCode.S, EditorHotkey.Save)]
        [TestCase(KeyCode.Alpha1, EditorHotkey.None)]
        [TestCase(KeyCode.X, EditorHotkey.None)]
        public void Find_WithCommand_OnlyUndoAndSave(KeyCode key, EditorHotkey expected)
        {
            Assert.AreEqual(expected, EditorHotkeys.Find(key, true));
        }

        [TestCase(EditorHotkey.RoomsMode, EditorMode.Rooms)]
        [TestCase(EditorHotkey.ObjectsMode, EditorMode.Objects)]
        [TestCase(EditorHotkey.CharactersMode, EditorMode.Characters)]
        public void TryGetMode_ModeKey_GivesMode(EditorHotkey hotkey, EditorMode expected)
        {
            Assert.IsTrue(EditorHotkeys.TryGetMode(hotkey, out EditorMode mode));
            Assert.AreEqual(expected, mode);
        }

        [TestCase(EditorHotkey.None)]
        [TestCase(EditorHotkey.Undo)]
        [TestCase(EditorHotkey.Save)]
        public void TryGetMode_OtherKey_IsFalse(EditorHotkey hotkey)
        {
            Assert.IsFalse(EditorHotkeys.TryGetMode(hotkey, out _));
        }
    }
}
