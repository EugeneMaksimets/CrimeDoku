using System;
using System.Collections.Generic;
using System.IO;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// One level file that is open in the level editor: where the file is, what is in it,
    /// and how to undo the changes. All work with the file is here, and the window
    /// only shows it. So this class does not use Unity, and tests can check it without a window.
    /// </summary>
    public sealed class LevelDocument
    {
        // The whole level as JSON before every finished change, the newest on top.
        // A text and not a LevelDto: a LevelDto can be changed later, a string can not.
        // And everything in the file can be undone, also new fields that we add one day.
        private readonly Stack<string> _undoHistory = new Stack<string>();

        // The text of the file when we read or wrote it last time. See IsChangedOnDisk.
        private string _lastKnownText;

        // The level as JSON when we opened or saved it last time. See HasUnsavedChanges.
        // It is not the same as _lastKnownText: a file written by hand can have other spaces,
        // and then it would look changed right after opening.
        private string _lastSavedLevelText;

        // The level as JSON when the open change began. null = no change is open.
        private string _changeStartText;

        public string FilePath { get; }

        // See Restore.
        public string FileText => _lastKnownText;

        // The editor changes this object. It is a LevelDto and not a LevelData, because:
        // - a LevelData can not be changed;
        // - a LevelData can not be made from some unfinished levels (for example, with an empty
        //   name key), but the author must be able to save the work and continue tomorrow.
        // Undo puts a new object here, so do not keep the old one (or a LevelMap made from it).
        public LevelDto Level { get; private set; }

        // An open change counts too, because Undo finishes it first.
        public bool CanUndo => _undoHistory.Count > 0 || IsOpenChangeNotEmpty();

        // It compares the levels, not "was something clicked": after Undo back
        // to the saved level there is nothing to save again.
        public bool HasUnsavedChanges => LevelJson.Write(Level) != _lastSavedLevelText;

        // Private, so a document always comes from a file that was read without errors.
        private LevelDocument(string filePath, LevelDto level, string text)
        {
            FilePath = filePath;
            Level = level;
            _lastKnownText = text;
            _lastSavedLevelText = LevelJson.Write(level);
        }

        // Throws LevelFormatException if the file is written wrong,
        // and IOException if the file can not be read.
        public static LevelDocument Open(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be empty", nameof(filePath));

            string text = File.ReadAllText(filePath);

            return new LevelDocument(filePath, LevelJson.Read(text), text);
        }

        // Writes a new level file. The window opens it after that, like any other file.
        public static void CreateFile(string filePath, LevelDto level)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be empty", nameof(filePath));

            File.WriteAllText(filePath, LevelJson.Write(level));
        }

        // Brings back a document with unsaved changes. When Unity compiles scripts, it destroys
        // our objects, but the window can keep two texts: FileText and CreateLevelText.
        // It does not read the file again: the file could change in the meantime,
        // and then IsChangedOnDisk must still see it. The history of Undo is lost.
        public static LevelDocument Restore(string filePath, string fileText, string levelText)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be empty", nameof(filePath));

            // First the saved level, then the changed one on top of it.
            LevelDocument document = new LevelDocument(filePath, LevelJson.Read(fileText), fileText);
            document.Level = LevelJson.Read(levelText);

            return document;
        }

        // The level as it is now, with unsaved changes. See Restore.
        public string CreateLevelText()
        {
            return LevelJson.Write(Level);
        }

        // It does not check the game rules: an unfinished level can be saved too.
        // It does not finish an open change: if we save in the middle of a stroke,
        // the whole stroke is still one step for Undo.
        public void Save()
        {
            // First the whole text, then the file. If Write throws, the old file stays as it was.
            string text = LevelJson.Write(Level);

            File.WriteAllText(FilePath, text);
            _lastKnownText = text;
            _lastSavedLevelText = text;
        }

        // Was the file changed (or deleted) by someone else after we opened it:
        // by hand in a code editor, or by git? Then Save would delete those changes,
        // so the window asks this question first.
        public bool IsChangedOnDisk()
        {
            return !File.Exists(FilePath) || File.ReadAllText(FilePath) != _lastKnownText;
        }

        // Everything between BeginChange and EndChange is one step for Undo:
        // one stroke of the mouse paints many cells, but one click on "Undo" takes it all back.
        // The end of a stroke can be lost (the mouse button was released outside the window),
        // so BeginChange and Undo first finish the old change.
        public void BeginChange()
        {
            EndChange();
            _changeStartText = LevelJson.Write(Level);
        }

        // An empty change (a click on a cell that already has this room) is not kept:
        // "Undo" would do nothing, and the author would think that it is broken.
        public void EndChange()
        {
            if (IsOpenChangeNotEmpty())
                _undoHistory.Push(_changeStartText);

            _changeStartText = null;
        }

        // Returns false if there is nothing to undo.
        // It does not touch the file. Save does not clear the history, so a saved change
        // can be undone too, and then the level has unsaved changes again.
        public bool Undo()
        {
            EndChange();

            if (_undoHistory.Count == 0)
                return false;

            Level = LevelJson.Read(_undoHistory.Pop());

            return true;
        }

        private bool IsOpenChangeNotEmpty()
        {
            return _changeStartText != null && LevelJson.Write(Level) != _changeStartText;
        }
    }
}
