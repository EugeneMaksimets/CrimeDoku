using UnityEngine;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The keys of the level editor: 1, 2, 3 open the modes, Ctrl+Z is Undo, Ctrl+S is Save.
    /// On a Mac Cmd works too, but Unity can take Cmd+Z and Cmd+S for the scene first,
    /// so Ctrl is the safe choice there.
    /// Here only "which key = which action", without UI, so it is easy to test.
    /// </summary>
    public static class EditorHotkeys
    {
        // isCommand = Ctrl or Cmd is pressed. Other keys with Ctrl are not ours:
        // Ctrl+1 must not change the mode.
        public static EditorHotkey Find(KeyCode key, bool isCommand)
        {
            if (isCommand)
            {
                switch (key)
                {
                    case KeyCode.Z:
                        return EditorHotkey.Undo;

                    case KeyCode.S:
                        return EditorHotkey.Save;

                    default:
                        return EditorHotkey.None;
                }
            }

            switch (key)
            {
                case KeyCode.Alpha1:
                case KeyCode.Keypad1:
                    return EditorHotkey.RoomsMode;

                case KeyCode.Alpha2:
                case KeyCode.Keypad2:
                    return EditorHotkey.ObjectsMode;

                case KeyCode.Alpha3:
                case KeyCode.Keypad3:
                    return EditorHotkey.CharactersMode;

                default:
                    return EditorHotkey.None;
            }
        }

        // The same order as the buttons of the modes: "1. Rooms", "2. Objects"...
        // false = the key does not open a mode.
        public static bool TryGetMode(EditorHotkey hotkey, out EditorMode mode)
        {
            switch (hotkey)
            {
                case EditorHotkey.RoomsMode:
                    mode = EditorMode.Rooms;
                    return true;

                case EditorHotkey.ObjectsMode:
                    mode = EditorMode.Objects;
                    return true;

                case EditorHotkey.CharactersMode:
                    mode = EditorMode.Characters;
                    return true;

                default:
                    mode = default;
                    return false;
            }
        }
    }
}
