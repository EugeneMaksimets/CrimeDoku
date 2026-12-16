using System;
using System.IO;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// One level file that is open in the level editor: where the file is and what is in it.
    /// All work with the file is here, and the window only shows it. So this class
    /// does not use Unity, and tests can check it without a window.
    /// </summary>
    public sealed class LevelDocument
    {
        // The text of the file when we read or wrote it last time. See IsChangedOnDisk.
        private string _lastKnownText;

        public string FilePath { get; }

        // The editor changes this object. It is a LevelDto and not a LevelData, because:
        // - a LevelData can not be changed;
        // - a LevelData can not be made from some unfinished levels (for example, with an empty
        //   name key), but the author must be able to save the work and continue tomorrow.
        public LevelDto Level { get; }

        // Private, so a document always comes from a file that was read without errors.
        private LevelDocument(string filePath, LevelDto level, string text)
        {
            FilePath = filePath;
            Level = level;
            _lastKnownText = text;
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

        // It does not check the game rules: an unfinished level can be saved too.
        public void Save()
        {
            // First the whole text, then the file. If Write throws, the old file stays as it was.
            string text = LevelJson.Write(Level);

            File.WriteAllText(FilePath, text);
            _lastKnownText = text;
        }

        // Was the file changed (or deleted) by someone else after we opened it:
        // by hand in a code editor, or by git? Then Save would delete those changes,
        // so the window asks this question first.
        public bool IsChangedOnDisk()
        {
            return !File.Exists(FilePath) || File.ReadAllText(FilePath) != _lastKnownText;
        }
    }
}
