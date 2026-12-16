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
    /// Tests for LevelDocument: open a level file, change it, undo the change, save it.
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

        // ---------- Undo ----------
        // The top row of the test level (y = 2) is 1, 1, 1. The tests paint it with room 2.

        [Test]
        public void Undo_AfterOpen_ReturnsFalse()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            string before = LevelJson.Write(document.Level);

            // Act & Assert
            Assert.IsFalse(document.CanUndo);
            Assert.IsFalse(document.Undo());
            Assert.AreEqual(before, LevelJson.Write(document.Level));
        }

        [Test]
        public void Undo_StrokeOfThreeCells_TakesBackAllCells()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            string before = LevelJson.Write(document.Level);
            PaintStroke(document, 0, 1, 2);
            CollectionAssert.AreEqual(new[] { 2, 2, 2 }, document.Level.Grid[0]);

            // Act
            bool isUndone = document.Undo();

            // Assert
            Assert.IsTrue(isUndone);
            Assert.AreEqual(before, LevelJson.Write(document.Level));
            Assert.IsFalse(document.CanUndo);
        }

        [Test]
        public void Undo_TwoStrokes_TakesBackNewestFirst()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            PaintStroke(document, 0);
            PaintStroke(document, 1);

            // Act & Assert
            Assert.IsTrue(document.Undo());
            CollectionAssert.AreEqual(new[] { 2, 1, 1 }, document.Level.Grid[0]);
            Assert.IsTrue(document.CanUndo);

            Assert.IsTrue(document.Undo());
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, document.Level.Grid[0]);
            Assert.IsFalse(document.CanUndo);
        }

        // Undo makes a new Level, so we check that the next stroke works with it.
        [Test]
        public void Undo_ThenNewStroke_CanBeUndoneAgain()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            PaintStroke(document, 0);
            document.Undo();
            PaintStroke(document, 2);
            CollectionAssert.AreEqual(new[] { 1, 1, 2 }, document.Level.Grid[0]);

            // Act
            document.Undo();

            // Assert
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, document.Level.Grid[0]);
        }

        // Undo knows nothing about rooms: it must work for every part of the level.
        [Test]
        public void Undo_ChangedObjectsAndDifficulty_TakesBackThemToo()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            string before = LevelJson.Write(document.Level);

            document.BeginChange();
            document.Level.Objects.Clear();
            document.Level.Difficulty = LevelDifficulty.Hard;
            document.EndChange();

            // Act
            document.Undo();

            // Assert
            Assert.AreEqual(before, LevelJson.Write(document.Level));
        }

        // The level is kept as JSON, so JSON must not lose strange data of a broken level.
        [Test]
        public void Undo_LevelWithMistakes_KeepsMistakes()
        {
            // Arrange
            LevelDto broken = LevelJson.Read(TestLevelJson.Valid);
            broken.Grid = new[] { new[] { 1, 1 }, new[] { -1 }, null };
            broken.Objects.Add(null);
            File.WriteAllText(_filePath, LevelJson.Write(broken));

            LevelDocument document = LevelDocument.Open(_filePath);
            PaintStroke(document, 0);

            // Act
            document.Undo();

            // Assert
            CollectionAssert.AreEqual(new[] { new[] { 1, 1 }, new[] { -1 }, null }, document.Level.Grid);
            Assert.IsNull(document.Level.Objects[1]);
        }

        [Test]
        public void EndChange_NothingChanged_IsNotInHistory()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);

            // Act
            document.BeginChange();
            document.EndChange();

            // Assert
            Assert.IsFalse(document.CanUndo);
        }

        [Test]
        public void EndChange_WithoutBegin_DoesNothing()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);

            // Act
            document.EndChange();

            // Assert
            Assert.IsFalse(document.CanUndo);
        }

        // ---------- A stroke without an end ----------

        [Test]
        public void BeginChange_OldChangeIsOpen_KeepsItAsOwnStep()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            BeginStroke(document, 0);

            // Act
            PaintStroke(document, 1);

            // Assert
            document.Undo();
            CollectionAssert.AreEqual(new[] { 2, 1, 1 }, document.Level.Grid[0]);
            document.Undo();
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, document.Level.Grid[0]);
        }

        // The button "Undo" asks CanUndo. If it said "no" here, this stroke could not be undone.
        [Test]
        public void Undo_ChangeIsOpen_TakesItBack()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            BeginStroke(document, 0);

            // Act & Assert
            Assert.IsTrue(document.CanUndo);
            Assert.IsTrue(document.Undo());
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, document.Level.Grid[0]);
        }

        [Test]
        public void CanUndo_OpenChangeIsEmpty_IsFalse()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);

            // Act
            document.BeginChange();

            // Assert
            Assert.IsFalse(document.CanUndo);
            Assert.IsFalse(document.Undo());
        }

        // Saved at the very beginning of a stroke: the stroke must not be lost for Undo.
        [Test]
        public void Save_ChangeIsOpen_StrokeCanBeUndone()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            document.BeginChange();

            // Act
            document.Save();

            // Assert
            new LevelMap(document.Level).SetRoomId(0, 2, 2);
            document.EndChange();
            Assert.IsTrue(document.Undo());
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, document.Level.Grid[0]);
        }

        // ---------- Unsaved changes ----------

        // TestLevelJson.Valid has single quotes and other spaces than our own files.
        [Test]
        public void HasUnsavedChanges_FileWrittenByHand_IsFalseAfterOpen()
        {
            // Arrange
            File.WriteAllText(_filePath, TestLevelJson.Valid);

            // Act
            LevelDocument document = LevelDocument.Open(_filePath);

            // Assert
            Assert.IsFalse(document.HasUnsavedChanges);
            Assert.IsFalse(document.IsChangedOnDisk());
        }

        [Test]
        public void HasUnsavedChanges_AfterStrokeAndSave_IsTrueThenFalse()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);

            // Act & Assert
            PaintStroke(document, 0);
            Assert.IsTrue(document.HasUnsavedChanges);

            document.Save();
            Assert.IsFalse(document.HasUnsavedChanges);
        }

        [Test]
        public void HasUnsavedChanges_UndoToSavedLevel_IsFalse()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            PaintStroke(document, 0);

            // Act
            document.Undo();

            // Assert
            Assert.IsFalse(document.HasUnsavedChanges);
        }

        // The file has the painted cell, and the level does not have it any more.
        [Test]
        public void HasUnsavedChanges_UndoAfterSave_IsTrue()
        {
            // Arrange
            LevelDocument document = LevelDocument.Open(_filePath);
            PaintStroke(document, 0);
            document.Save();

            // Act
            bool isUndone = document.Undo();

            // Assert
            Assert.IsTrue(isUndone);
            Assert.IsTrue(document.HasUnsavedChanges);
            CollectionAssert.AreEqual(new[] { 2, 1, 1 }, LevelDocument.Open(_filePath).Level.Grid[0]);
        }

        // ---------- New file ----------

        [Test]
        public void CreateFile_NewLevel_CanBeOpened()
        {
            // Act
            LevelDocument.CreateFile(_filePath, NewLevel.Create(4));

            // Assert
            LevelDocument document = LevelDocument.Open(_filePath);
            Assert.AreEqual(4, document.Level.Grid.Length);
            Assert.IsFalse(document.HasUnsavedChanges);
        }

        // ---------- Restore after a compilation of scripts ----------

        [Test]
        public void Restore_UnsavedLevel_HasChangesAndIsStillUnsaved()
        {
            // Arrange
            LevelDocument before = LevelDocument.Open(_filePath);
            PaintStroke(before, 0);

            // Act
            LevelDocument after = LevelDocument.Restore(_filePath, before.FileText, before.CreateLevelText());

            // Assert
            CollectionAssert.AreEqual(new[] { 2, 1, 1 }, after.Level.Grid[0]);
            Assert.IsTrue(after.HasUnsavedChanges);
            Assert.IsFalse(after.IsChangedOnDisk());
            Assert.IsFalse(after.CanUndo);
        }

        // git changed the file while Unity was compiling. Save must not delete that change.
        [Test]
        public void Restore_FileWasChangedInMeantime_IsChangedOnDisk()
        {
            // Arrange
            LevelDocument before = LevelDocument.Open(_filePath);
            PaintStroke(before, 0);
            File.AppendAllText(_filePath, "\n");

            // Act
            LevelDocument after = LevelDocument.Restore(_filePath, before.FileText, before.CreateLevelText());

            // Assert
            Assert.IsTrue(after.IsChangedOnDisk());
        }

        // Paints cells of the top row with room 2, like one stroke of the mouse.
        private static void PaintStroke(LevelDocument document, params int[] xs)
        {
            BeginStroke(document, xs);
            document.EndChange();
        }

        // The same, but the mouse button is still down (or its release was lost).
        private static void BeginStroke(LevelDocument document, params int[] xs)
        {
            document.BeginChange();

            // A new map every time: after Undo the document has another Level.
            LevelMap map = new LevelMap(document.Level);

            foreach (int x in xs)
                map.SetRoomId(x, map.Height - 1, 2);
        }
    }
}
