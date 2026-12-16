using System;
using System.IO;
using Crimedoku.Domain.Level;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for LevelDocument: open a level file, change it, save it.
    /// Every test works with its own temporary file, never with a real level of the game.
    /// </summary>
    [TestFixture]
    public class LevelDocumentTests
    {
        private string _filePath;

        [SetUp]
        public void SetUp()
        {
            // A new name every time, so two test runs can not touch the same file.
            _filePath = Path.Combine(Path.GetTempPath(), $"crimedoku_{Guid.NewGuid():N}.json");

            // The text as the editor writes it. TestLevelJson.Valid has single quotes,
            // so it would change after the first save.
            File.WriteAllText(_filePath, LevelJson.Write(LevelJson.Read(TestLevelJson.Valid)));
        }

        [TearDown]
        public void TearDown()
        {
            File.Delete(_filePath);
        }

        // ---------- Open and save ----------

        [Test]
        public void Open_ValidFile_ReadsLevel()
        {
            // Act
            LevelDocument document = LevelDocument.Open(_filePath);

            // Assert
            Assert.AreEqual(_filePath, document.FilePath);
            Assert.AreEqual(LevelDifficulty.Medium, document.Level.Difficulty);
            Assert.AreEqual(3, document.Level.Characters.Count);
        }

        // If nothing was changed, git must show nothing.
        [Test]
        public void Save_WithoutChanges_KeepsSameText()
        {
            // Arrange
            string before = File.ReadAllText(_filePath);

            // Act
            LevelDocument.Open(_filePath).Save();

            // Assert
            Assert.AreEqual(before, File.ReadAllText(_filePath));
        }

        [Test]
        public void Save_ChangedDifficulty_IsInFile()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            document.Level.Difficulty = LevelDifficulty.Hard;

            // Act
            document.Save();

            // Assert
            Assert.AreEqual(LevelDifficulty.Hard, LevelDocument.Open(_filePath).Level.Difficulty);
        }

        // An empty name key: LevelMapper can not make a LevelData from it.
        // But the author can save the work and finish it later.
        [Test]
        public void Save_UnfinishedLevel_IsInFile()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            document.Level.Characters[0].NameKey = "";
            document.Level.Clues.Clear();

            // Act
            document.Save();

            // Assert
            LevelDto saved = LevelDocument.Open(_filePath).Level;
            Assert.AreEqual("", saved.Characters[0].NameKey);
            Assert.AreEqual(0, saved.Clues.Count);
        }

        // ---------- Problems with the file ----------

        [Test]
        public void Open_BrokenJson_ThrowsAndKeepsFile()
        {
            // Arrange
            const string broken = "{ \"version\": 1, ";
            File.WriteAllText(_filePath, broken);

            // Act & Assert
            Assert.Throws<LevelFormatException>(() => LevelDocument.Open(_filePath));
            Assert.AreEqual(broken, File.ReadAllText(_filePath));
        }

        [Test]
        public void Open_NoFile_ThrowsFileNotFoundException()
        {
            // Arrange
            File.Delete(_filePath);

            // Act & Assert
            Assert.Throws<FileNotFoundException>(() => LevelDocument.Open(_filePath));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void Open_EmptyPath_ThrowsArgumentException(string filePath)
        {
            var exception = Assert.Throws<ArgumentException>(() => LevelDocument.Open(filePath));
            Assert.AreEqual("filePath", exception.ParamName);
        }

        // ---------- Changes from outside ----------

        [Test]
        public void IsChangedOnDisk_AfterOpen_IsFalse()
        {
            Assert.IsFalse(LevelDocument.Open(_filePath).IsChangedOnDisk());
        }

        // Our own save is not a change from outside.
        [Test]
        public void IsChangedOnDisk_AfterSave_IsFalse()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            document.Level.Difficulty = LevelDifficulty.Hard;

            // Act
            document.Save();

            // Assert
            Assert.IsFalse(document.IsChangedOnDisk());
        }

        [Test]
        public void IsChangedOnDisk_FileWasEdited_IsTrue()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);

            // Act
            File.AppendAllText(_filePath, "\n");

            // Assert
            Assert.IsTrue(document.IsChangedOnDisk());
        }

        [Test]
        public void IsChangedOnDisk_FileWasDeleted_IsTrue()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);

            // Act
            File.Delete(_filePath);

            // Assert
            Assert.IsTrue(document.IsChangedOnDisk());
        }
    }
}
