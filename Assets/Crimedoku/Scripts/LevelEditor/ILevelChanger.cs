using System;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The panels change the level only through this interface. LevelEditorWindow has the code:
    /// every call is one step for Undo, and after it all parts of the window show the new level.
    /// </summary>
    public interface ILevelChanger
    {
        // After it the panels are made again, so new and deleted things are seen.
        void Change(Action change);

        // For text fields. The panels stay as they are: if they were made again,
        // the author could not go to the next field with Tab.
        void ChangeText(Action change);
    }
}
