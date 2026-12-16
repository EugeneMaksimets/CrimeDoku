using System.Linq;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for all brushes: what one stroke of the mouse does with the level.
    /// One brush = one stroke. In the test level the sofa is in (1, 2) and (2, 2),
    /// character 2 is in (0, 1), character 3 is in (2, 2).
    /// </summary>
    [TestFixture]
    public class MapBrushTests
    {
        private LevelDto _level;

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
        }

        // ---------- Rooms ----------

        [Test]
        public void RoomBrush_TwoCells_PaintsThem()
        {
            // Arrange
            LevelMap map = new LevelMap(_level);
            RoomBrush brush = new RoomBrush(map, 2);

            // Act & Assert
            Assert.IsTrue(brush.Touch(0, 2));
            Assert.IsTrue(brush.Touch(1, 2));
            Assert.IsFalse(brush.Touch(1, 2));
            CollectionAssert.AreEqual(new[] { 2, 2, 1 }, _level.Grid[0]);
        }

        // ---------- Objects ----------

        [Test]
        public void ObjectBrush_StrokeOverTwoCells_MakesOneObject()
        {
            // Arrange
            ObjectBrush brush = new ObjectBrush(_level, "bed");

            // Act
            brush.Touch(0, 0);
            brush.Touch(0, 0);
            brush.Touch(1, 0);

            // Assert
            ObjectDto bed = _level.Objects.Last();
            Assert.AreEqual(2, _level.Objects.Count);
            Assert.AreEqual(6, bed.Id);
            Assert.AreEqual("bed", bed.Type);
            CollectionAssert.AreEqual(new[] { new[] { 0, 0 }, new[] { 1, 0 } }, bed.Cells);
        }

        [Test]
        public void ObjectBrush_TwoStrokes_MakeTwoObjects()
        {
            // Act
            new ObjectBrush(_level, "chair").Touch(0, 0);
            new ObjectBrush(_level, "chair").Touch(1, 0);

            // Assert
            Assert.AreEqual(3, _level.Objects.Count);
        }

        [Test]
        public void ObjectBrush_StartsOnSameType_MakesItLonger()
        {
            // Arrange
            ObjectBrush brush = new ObjectBrush(_level, "sofa");

            // Act
            brush.Touch(1, 2);
            brush.Touch(0, 2);

            // Assert
            Assert.AreEqual(1, _level.Objects.Count);
            Assert.AreEqual(3, _level.Objects[0].Cells.Length);
        }

        [Test]
        public void ObjectBrush_CellHasOtherObject_SkipsIt()
        {
            // Arrange
            ObjectBrush brush = new ObjectBrush(_level, "bed");

            // Act & Assert
            Assert.IsFalse(brush.Touch(1, 2));
            Assert.IsTrue(brush.Touch(0, 2));
            CollectionAssert.AreEqual(new[] { new[] { 0, 2 } }, _level.Objects.Last().Cells);
        }

        [Test]
        public void ObjectEraser_OneCellOfSofa_RemovesWholeSofa()
        {
            // Arrange
            ObjectEraser eraser = new ObjectEraser(_level);

            // Act & Assert
            Assert.IsFalse(eraser.Touch(0, 0));
            Assert.IsTrue(eraser.Touch(1, 2));
            CollectionAssert.IsEmpty(_level.Objects);
        }

        // ---------- Characters ----------

        [Test]
        public void CharacterBrush_Stroke_CharacterGoesWithMouse()
        {
            // Arrange
            CharacterBrush brush = new CharacterBrush(_level, 2);

            // Act
            brush.Touch(0, 0);
            brush.Touch(1, 1);

            // Assert
            Assert.IsFalse(brush.Touch(1, 1));
            CollectionAssert.AreEqual(new[] { 1, 1 }, LevelCharacters.FindCell(_level, 2));
        }

        // The mouse moves a little before the button is released: the character must not come back.
        [Test]
        public void CharacterBrush_StartsOnOwnCell_TakesCharacterOffMap()
        {
            // Arrange
            CharacterBrush brush = new CharacterBrush(_level, 2);

            // Act & Assert
            Assert.IsTrue(brush.Touch(0, 1));
            Assert.IsFalse(brush.Touch(0, 1));
            Assert.IsFalse(brush.Touch(1, 1));
            Assert.IsNull(LevelCharacters.FindCell(_level, 2));
        }

        // Back to the cell where the stroke began. It is not a click on it, so the character stays.
        [Test]
        public void CharacterBrush_ReturnsToFirstCell_CharacterStays()
        {
            // Arrange
            CharacterBrush brush = new CharacterBrush(_level, 2);

            // Act
            brush.Touch(0, 0);
            brush.Touch(1, 1);
            brush.Touch(0, 0);

            // Assert
            CollectionAssert.AreEqual(new[] { 0, 0 }, LevelCharacters.FindCell(_level, 2));
        }
    }
}
