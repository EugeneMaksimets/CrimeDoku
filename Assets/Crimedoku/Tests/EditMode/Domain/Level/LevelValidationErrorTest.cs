using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    [TestFixture]
    public class LevelValidationErrorTest
    {
        [Test]
        public void RowHasNoFreeCell_SetsCodeAndRow()
        {
            // Act
            LevelValidationError error = LevelValidationError.RowHasNoFreeCell(3);

            // Assert
            Assert.AreEqual(LevelErrorCode.RowHasNoFreeCell, error.Code);
            Assert.AreEqual(3, error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.GridHeight);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.Position);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void GridNotSquare_SetsCodeAndSize()
        {
            // Act
            // Width and height are different, so the test fails if the factory mixes them up.
            LevelValidationError error = LevelValidationError.GridNotSquare(4, 5);

            // Assert
            Assert.AreEqual(LevelErrorCode.GridNotSquare, error.Code);
            Assert.AreEqual(4, error.GridWidth);
            Assert.AreEqual(5, error.GridHeight);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.Position);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void GridSizeOutOfRange_SetsCodeAndSize()
        {
            // Act
            // Width and height are different, so the test fails if the factory mixes them up.
            LevelValidationError error = LevelValidationError.GridSizeOutOfRange(2, 13);

            // Assert
            Assert.AreEqual(LevelErrorCode.GridSizeOutOfRange, error.Code);
            Assert.AreEqual(2, error.GridWidth);
            Assert.AreEqual(13, error.GridHeight);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.Position);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void TooFewRooms_SetsCodeAndRoomCount()
        {
            // Act
            LevelValidationError error = LevelValidationError.TooFewRooms(1);

            // Assert
            Assert.AreEqual(LevelErrorCode.TooFewRooms, error.Code);
            Assert.AreEqual(1, error.RoomCount);
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.GridHeight);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.Position);
        }

        [Test]
        public void TooFewRooms_DifferentRoomCount_IsNotEqual()
        {
            // RoomCount is a new field. If Equals forgets it, these two errors look the same.
            Assert.AreNotEqual(LevelValidationError.TooFewRooms(0), LevelValidationError.TooFewRooms(1));
        }

        [Test]
        public void WrongCharacterCount_SetsCodeAndBothCounts()
        {
            // Act
            // The two numbers are different, so the test fails if the factory mixes them up.
            LevelValidationError error = LevelValidationError.WrongCharacterCount(2, 3);

            // Assert
            Assert.AreEqual(LevelErrorCode.WrongCharacterCount, error.Code);
            Assert.AreEqual(2, error.CharacterCount);
            Assert.AreEqual(3, error.ExpectedCharacterCount);
            Assert.IsNull(error.VictimCount);
            Assert.IsNull(error.CharacterId);
            Assert.IsNull(error.RoomCount);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.GridHeight);
        }

        [Test]
        public void WrongVictimCount_SetsCodeAndVictimCount()
        {
            // Act
            LevelValidationError error = LevelValidationError.WrongVictimCount(2);

            // Assert
            Assert.AreEqual(LevelErrorCode.WrongVictimCount, error.Code);
            Assert.AreEqual(2, error.VictimCount);
            Assert.IsNull(error.CharacterCount);
            Assert.IsNull(error.ExpectedCharacterCount);
            Assert.IsNull(error.CharacterId);
        }

        [Test]
        public void DuplicateCharacterId_SetsCodeAndCharacterId()
        {
            // Act
            LevelValidationError error = LevelValidationError.DuplicateCharacterId(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.DuplicateCharacterId, error.Code);
            Assert.AreEqual(5, error.CharacterId);
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.CharacterCount);
            Assert.IsNull(error.VictimCount);
        }

        [Test]
        public void CharacterNotInSolution_SetsCodeAndCharacterId()
        {
            // Act
            LevelValidationError error = LevelValidationError.CharacterNotInSolution(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.CharacterNotInSolution, error.Code);
            Assert.AreEqual(5, error.CharacterId);
            Assert.IsNull(error.Position);
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
        }

        [Test]
        public void SolutionUnknownCharacter_SetsCodeAndCharacterId()
        {
            // Act
            LevelValidationError error = LevelValidationError.SolutionUnknownCharacter(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.SolutionUnknownCharacter, error.Code);
            Assert.AreEqual(5, error.CharacterId);
            Assert.IsNull(error.Position);
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
        }

        [Test]
        public void SolutionOutsideGrid_SetsCodeCharacterIdAndPosition()
        {
            // Act
            LevelValidationError error = LevelValidationError.SolutionOutsideGrid(5, new GridPosition(3, 2));

            // Assert
            Assert.AreEqual(LevelErrorCode.SolutionOutsideGrid, error.Code);
            Assert.AreEqual(5, error.CharacterId);
            Assert.AreEqual(new GridPosition(3, 2), error.Position);
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
        }

        // The same character on two different cells gives two different errors.
        [Test]
        public void SolutionOutsideGrid_DifferentPositions_AreNotEqual()
        {
            // Act & Assert
            Assert.AreNotEqual(
                LevelValidationError.SolutionOutsideGrid(3, new GridPosition(3, 2)),
                LevelValidationError.SolutionOutsideGrid(3, new GridPosition(4, 2)));
        }

        [Test]
        public void SolutionOnBlockedCell_SetsCodeCharacterIdAndPosition()
        {
            // Act
            LevelValidationError error = LevelValidationError.SolutionOnBlockedCell(5, new GridPosition(0, 2));

            // Assert
            Assert.AreEqual(LevelErrorCode.SolutionOnBlockedCell, error.Code);
            Assert.AreEqual(5, error.CharacterId);
            Assert.AreEqual(new GridPosition(0, 2), error.Position);
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
        }

        // Same character and cell, different code: "outside" and "on a table" are different errors.
        [Test]
        public void SolutionOnBlockedCell_AndSolutionOutsideGrid_AreNotEqual()
        {
            // Act & Assert
            Assert.AreNotEqual(
                LevelValidationError.SolutionOnBlockedCell(3, new GridPosition(0, 2)),
                LevelValidationError.SolutionOutsideGrid(3, new GridPosition(0, 2)));
        }

        [Test]
        public void SolutionRowConflict_SetsCodeAndRow()
        {
            // Act
            LevelValidationError error = LevelValidationError.SolutionRowConflict(1);

            // Assert
            Assert.AreEqual(LevelErrorCode.SolutionRowConflict, error.Code);
            Assert.AreEqual(1, error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.CharacterId);
            Assert.IsNull(error.Position);
        }

        [Test]
        public void SolutionColumnConflict_SetsCodeAndColumn()
        {
            // Act
            LevelValidationError error = LevelValidationError.SolutionColumnConflict(1);

            // Assert
            Assert.AreEqual(LevelErrorCode.SolutionColumnConflict, error.Code);
            Assert.AreEqual(1, error.Column);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.CharacterId);
            Assert.IsNull(error.Position);
        }

        // Row 1 and column 1 are different places, so the errors must not be equal.
        [Test]
        public void SolutionRowConflict_AndSolutionColumnConflict_AreNotEqual()
        {
            // Act & Assert
            Assert.AreNotEqual(
                LevelValidationError.SolutionRowConflict(1),
                LevelValidationError.SolutionColumnConflict(1));
        }

        [Test]
        public void VictimNotAloneWithKiller_SetsCodeRoomIdAndCharacterCount()
        {
            // Act
            LevelValidationError error = LevelValidationError.VictimNotAloneWithKiller(2, 3);

            // Assert
            Assert.AreEqual(LevelErrorCode.VictimNotAloneWithKiller, error.Code);
            Assert.AreEqual(2, error.RoomId);
            Assert.AreEqual(3, error.CharacterCount);
            Assert.IsNull(error.CharacterId);
            Assert.IsNull(error.Position);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
        }

        // "Alone" (1) and "three people" (3) in the same room are different problems.
        [Test]
        public void VictimNotAloneWithKiller_DifferentCounts_AreNotEqual()
        {
            // Act & Assert
            Assert.AreNotEqual(
                LevelValidationError.VictimNotAloneWithKiller(2, 1),
                LevelValidationError.VictimNotAloneWithKiller(2, 3));
        }

        // Same id, different code: the two solution errors must not be equal,
        // or a test could pass with the wrong error.
        [Test]
        public void CharacterNotInSolution_AndSolutionUnknownCharacter_AreNotEqual()
        {
            // Act & Assert
            Assert.AreNotEqual(
                LevelValidationError.CharacterNotInSolution(5),
                LevelValidationError.SolutionUnknownCharacter(5));
        }

        [Test]
        public void ObjectOutsideGrid_SetsCodeAndObjectId()
        {
            // Act
            LevelValidationError error = LevelValidationError.ObjectOutsideGrid(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.ObjectOutsideGrid, error.Code);
            Assert.AreEqual(5, error.ObjectId);
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.CharacterId);
        }

        [Test]
        public void DuplicateObjectId_SetsCodeAndObjectId()
        {
            // Act
            LevelValidationError error = LevelValidationError.DuplicateObjectId(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.DuplicateObjectId, error.Code);
            Assert.AreEqual(5, error.ObjectId);
            // CharacterId is the most similar field, so this is the easiest mistake.
            Assert.IsNull(error.CharacterId);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void ObjectsOverlap_SetsCodeAndPosition()
        {
            // Act
            LevelValidationError error = LevelValidationError.ObjectsOverlap(new GridPosition(1, 2));

            // Assert
            Assert.AreEqual(LevelErrorCode.ObjectsOverlap, error.Code);
            Assert.AreEqual(new GridPosition(1, 2), error.Position);
            // The error is about a cell, not about one object.
            Assert.IsNull(error.ObjectId);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void ObjectInSeveralRooms_SetsCodeAndObjectId()
        {
            // Act
            LevelValidationError error = LevelValidationError.ObjectInSeveralRooms(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.ObjectInSeveralRooms, error.Code);
            Assert.AreEqual(5, error.ObjectId);
            // The error is about an object: it does not name the rooms.
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.CharacterId);
        }

        [Test]
        public void ObjectDisconnected_SetsCodeAndObjectId()
        {
            // Act
            LevelValidationError error = LevelValidationError.ObjectDisconnected(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.ObjectDisconnected, error.Code);
            Assert.AreEqual(5, error.ObjectId);
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.CharacterId);
        }

        [Test]
        public void ObjectNotRectangle_SetsCodeAndObjectId()
        {
            // Act
            LevelValidationError error = LevelValidationError.ObjectNotRectangle(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.ObjectNotRectangle, error.Code);
            Assert.AreEqual(5, error.ObjectId);
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.CharacterId);
        }

        [Test]
        public void RoomHasNoName_SetsCodeAndRoomId()
        {
            // Act
            LevelValidationError error = LevelValidationError.RoomHasNoName(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.RoomHasNoName, error.Code);
            Assert.AreEqual(5, error.RoomId);
            Assert.IsNull(error.ObjectId);
            Assert.IsNull(error.CharacterId);
        }

        [Test]
        public void RoomInfoWithoutRoom_SetsCodeAndRoomId()
        {
            // Act
            LevelValidationError error = LevelValidationError.RoomInfoWithoutRoom(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.RoomInfoWithoutRoom, error.Code);
            Assert.AreEqual(5, error.RoomId);
            Assert.IsNull(error.ObjectId);
            Assert.IsNull(error.CharacterId);
        }

        [Test]
        public void DuplicateCharacterName_SetsCodeAndCharacterId()
        {
            // Act
            LevelValidationError error = LevelValidationError.DuplicateCharacterName(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.DuplicateCharacterName, error.Code);
            Assert.AreEqual(5, error.CharacterId);
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.ObjectId);
            Assert.IsNull(error.CharacterCount);
        }

        [Test]
        public void DuplicateCharacterName_DifferentIds_AreNotEqual()
        {
            Assert.AreNotEqual(
                LevelValidationError.DuplicateCharacterName(1),
                LevelValidationError.DuplicateCharacterName(2));
        }

        [Test]
        public void DuplicateCharacterName_AndDuplicateCharacterId_SameId_AreNotEqual()
        {
            // Same CharacterId, different problems: the code must be part of Equals.
            Assert.AreNotEqual(
                LevelValidationError.DuplicateCharacterName(5),
                LevelValidationError.DuplicateCharacterId(5));
        }

        [Test]
        public void DuplicateCharacterPortrait_SetsCodeAndCharacterId()
        {
            // Act
            LevelValidationError error = LevelValidationError.DuplicateCharacterPortrait(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.DuplicateCharacterPortrait, error.Code);
            Assert.AreEqual(5, error.CharacterId);
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.ObjectId);
            Assert.IsNull(error.CharacterCount);
        }

        [Test]
        public void DuplicateCharacterPortrait_AndDuplicateCharacterName_SameId_AreNotEqual()
        {
            Assert.AreNotEqual(
                LevelValidationError.DuplicateCharacterPortrait(5),
                LevelValidationError.DuplicateCharacterName(5));
        }

        [Test]
        public void DuplicateRoomInfo_SetsCodeAndRoomId()
        {
            // Act
            LevelValidationError error = LevelValidationError.DuplicateRoomInfo(5);

            // Assert
            Assert.AreEqual(LevelErrorCode.DuplicateRoomInfo, error.Code);
            Assert.AreEqual(5, error.RoomId);
            Assert.IsNull(error.ObjectId);
            Assert.IsNull(error.CharacterId);
        }

        [Test]
        public void Errors_DifferOnlyInNewFields_AreNotEqual()
        {
            // The new fields must be in Equals. If one is forgotten, these pairs look the same.
            Assert.AreNotEqual(
                LevelValidationError.WrongCharacterCount(2, 3),
                LevelValidationError.WrongCharacterCount(2, 4));
            Assert.AreNotEqual(
                LevelValidationError.WrongVictimCount(0),
                LevelValidationError.WrongVictimCount(2));
            Assert.AreNotEqual(
                LevelValidationError.DuplicateCharacterId(1),
                LevelValidationError.DuplicateCharacterId(2));
            Assert.AreNotEqual(
                LevelValidationError.ObjectOutsideGrid(1),
                LevelValidationError.ObjectOutsideGrid(2));
        }

        [Test]
        public void CellHasNoRoom_SetsCodeAndPosition()
        {
            // Act
            LevelValidationError error = LevelValidationError.CellHasNoRoom(new GridPosition(1, 2));

            // Assert
            Assert.AreEqual(LevelErrorCode.CellHasNoRoom, error.Code);
            Assert.AreEqual(new GridPosition(1, 2), error.Position);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.GridHeight);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void ColumnHasNoFreeCell_SetsCodeAndColumn()
        {
            // Act
            LevelValidationError error = LevelValidationError.ColumnHasNoFreeCell(3);

            // Assert
            Assert.AreEqual(LevelErrorCode.ColumnHasNoFreeCell, error.Code);
            Assert.AreEqual(3, error.Column);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.GridHeight);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.Position);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void RoomDisconnected_SetsCodeAndRoomId()
        {
            // Act
            LevelValidationError error = LevelValidationError.RoomDisconnected(7);

            // Assert
            // This error has the same data as RoomHasNoFreeCell, only the code is different.
            Assert.AreEqual(LevelErrorCode.RoomDisconnected, error.Code);
            Assert.AreEqual(7, error.RoomId);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.GridHeight);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.Position);
        }

        [Test]
        public void RoomHasNoFreeCell_SetsCodeAndRoomId()
        {
            // Act
            LevelValidationError error = LevelValidationError.RoomHasNoFreeCell(7);

            // Assert
            Assert.AreEqual(LevelErrorCode.RoomHasNoFreeCell, error.Code);
            Assert.AreEqual(7, error.RoomId);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.GridHeight);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.Position);
        }

        [Test]
        public void ToString_RowHasNoFreeCell_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.RowHasNoFreeCell(0);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Row 0 has no free cell.", text);
        }

        [Test]
        public void ToString_ObjectOutsideGrid_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.ObjectOutsideGrid(1);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Object 1 is outside the grid.", text);
        }

        [Test]
        public void ToString_GridNotSquare_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.GridNotSquare(4, 5);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Grid must be square, got 4x5.", text);
        }

        [Test]
        public void ToString_GridSizeOutOfRange_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.GridSizeOutOfRange(2, 2);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Grid size must be from 3x3 to 12x12, got 2x2.", text);
        }

        [Test]
        public void ToString_TooFewRooms_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.TooFewRooms(1);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Level must have at least 2 rooms, got 1.", text);
        }

        [Test]
        public void ToString_WrongCharacterCount_ReturnsReadableText()
        {
            Assert.AreEqual(
                "Level must have 3 characters, got 2.",
                LevelValidationError.WrongCharacterCount(2, 3).ToString());
        }

        [Test]
        public void ToString_WrongVictimCount_ReturnsReadableText()
        {
            Assert.AreEqual(
                "Level must have exactly 1 victim, got 2.",
                LevelValidationError.WrongVictimCount(2).ToString());
        }

        [Test]
        public void ToString_DuplicateCharacterId_ReturnsReadableText()
        {
            Assert.AreEqual(
                "Character id 5 is used more than once.",
                LevelValidationError.DuplicateCharacterId(5).ToString());
        }

        [Test]
        public void ToString_DuplicateCharacterName_ReturnsReadableText()
        {
            Assert.AreEqual(
                "Character 5 has a name that is already used.",
                LevelValidationError.DuplicateCharacterName(5).ToString());
        }

        [Test]
        public void ToString_DuplicateCharacterPortrait_ReturnsReadableText()
        {
            Assert.AreEqual(
                "Character 5 has a portrait that is already used.",
                LevelValidationError.DuplicateCharacterPortrait(5).ToString());
        }

        [Test]
        public void ToString_DuplicateObjectId_ReturnsReadableText()
        {
            Assert.AreEqual(
                "Object id 5 is used more than once.",
                LevelValidationError.DuplicateObjectId(5).ToString());
        }

        [Test]
        public void ToString_ObjectsOverlap_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.ObjectsOverlap(new GridPosition(1, 2));

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Cell (1, 2) has more than one object.", text);
        }

        [Test]
        public void ToString_ObjectInSeveralRooms_ReturnsReadableText()
        {
            Assert.AreEqual(
                "Object 5 is in more than one room.",
                LevelValidationError.ObjectInSeveralRooms(5).ToString());
        }

        [Test]
        public void ToString_ObjectDisconnected_ReturnsReadableText()
        {
            Assert.AreEqual(
                "Object 5 is not connected.",
                LevelValidationError.ObjectDisconnected(5).ToString());
        }

        [Test]
        public void ToString_ObjectNotRectangle_ReturnsReadableText()
        {
            Assert.AreEqual(
                "Object 5 is not a rectangle.",
                LevelValidationError.ObjectNotRectangle(5).ToString());
        }

        [Test]
        public void ToString_RoomHasNoName_ReturnsReadableText()
        {
            Assert.AreEqual(
                "Room 5 has no name.",
                LevelValidationError.RoomHasNoName(5).ToString());
        }

        [Test]
        public void ToString_RoomInfoWithoutRoom_ReturnsReadableText()
        {
            Assert.AreEqual(
                "Room info 5 has no room in the grid.",
                LevelValidationError.RoomInfoWithoutRoom(5).ToString());
        }

        [Test]
        public void ToString_DuplicateRoomInfo_ReturnsReadableText()
        {
            Assert.AreEqual(
                "Room 5 has more than one name.",
                LevelValidationError.DuplicateRoomInfo(5).ToString());
        }

        [Test]
        public void ToString_CellHasNoRoom_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.CellHasNoRoom(new GridPosition(1, 2));

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Cell (1, 2) has no room.", text);
        }

        [Test]
        public void ToString_ColumnHasNoFreeCell_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.ColumnHasNoFreeCell(0);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Column 0 has no free cell.", text);
        }

        [Test]
        public void ToString_RoomDisconnected_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.RoomDisconnected(3);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Room 3 is disconnected.", text);
        }

        [Test]
        public void ToString_RoomHasNoFreeCell_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.RoomHasNoFreeCell(3);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Room 3 has no free cell.", text);
        }

        [Test]
        public void Equals_SameCodeAndData_ReturnsTrue()
        {
            // Arrange
            LevelValidationError first = LevelValidationError.RowHasNoFreeCell(2);
            LevelValidationError second = LevelValidationError.RowHasNoFreeCell(2);

            // Act & Assert
            Assert.IsTrue(first == second);
            Assert.IsTrue(first.Equals(second));
        }

        [Test]
        public void Equals_DifferentData_ReturnsFalse()
        {
            // Arrange
            LevelValidationError first = LevelValidationError.RowHasNoFreeCell(1);
            LevelValidationError second = LevelValidationError.RowHasNoFreeCell(2);

            // Act & Assert
            Assert.IsTrue(first != second);
            Assert.IsFalse(first.Equals(second));
        }

        [Test]
        public void Equals_DifferentCodeSameData_ReturnsFalse()
        {
            // Arrange
            // Both errors have RoomId = 3, only the code is different.
            // This test fails if Equals forgets to compare the code.
            LevelValidationError first = LevelValidationError.RoomDisconnected(3);
            LevelValidationError second = LevelValidationError.RoomHasNoFreeCell(3);

            // Act & Assert
            Assert.IsTrue(first != second);
            Assert.IsFalse(first.Equals(second));
        }

        [Test]
        public void Equals_Object_ComparesLikeTypedEquals()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.RowHasNoFreeCell(2);
            object same = LevelValidationError.RowHasNoFreeCell(2);
            object otherType = "Row 2 has no free cell.";

            // Act & Assert
            Assert.IsTrue(error.Equals(same));
            Assert.IsFalse(error.Equals(otherType));
            Assert.IsFalse(error.Equals(null));
        }

        [Test]
        public void GetHashCode_EqualErrors_ReturnsSameValue()
        {
            // Arrange
            LevelValidationError first = LevelValidationError.RowHasNoFreeCell(2);
            LevelValidationError second = LevelValidationError.RowHasNoFreeCell(2);

            // Act & Assert
            Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
        }

        [Test]
        public void ClueAboutVictim_SetsCodeAndClueIndex()
        {
            // Act
            LevelValidationError error = LevelValidationError.ClueAboutVictim(2);

            // Assert
            Assert.AreEqual(LevelErrorCode.ClueAboutVictim, error.Code);
            Assert.AreEqual(2, error.ClueIndex);
            Assert.IsNull(error.CharacterId);
            Assert.IsNull(error.ObjectId);
        }

        [Test]
        public void ClueAboutVictim_DifferentClueIndexes_AreNotEqual()
        {
            // ClueIndex must be part of Equals, or two different clues would look like one error.
            Assert.AreNotEqual(
                LevelValidationError.ClueAboutVictim(0),
                LevelValidationError.ClueAboutVictim(1));
        }

        [Test]
        public void ClueAboutVictim_SameClueIndex_HaveSameHashCode()
        {
            Assert.AreEqual(
                LevelValidationError.ClueAboutVictim(3).GetHashCode(),
                LevelValidationError.ClueAboutVictim(3).GetHashCode());
        }

        [Test]
        public void ClueAboutVictim_ToString_ContainsClueIndex()
        {
            // Act
            string text = LevelValidationError.ClueAboutVictim(7).ToString();

            // Assert
            StringAssert.Contains("7", text);
            StringAssert.DoesNotContain("Unknown error", text);
        }

        [Test]
        public void ClueUnknownCharacter_SetsCodeClueIndexAndCharacterId()
        {
            // Act
            LevelValidationError error = LevelValidationError.ClueUnknownCharacter(2, 99);

            // Assert
            Assert.AreEqual(LevelErrorCode.ClueUnknownCharacter, error.Code);
            Assert.AreEqual(2, error.ClueIndex);
            Assert.AreEqual(99, error.CharacterId);
            Assert.IsNull(error.ObjectId);
        }

        [Test]
        public void ClueUnknownCharacter_DifferentClueIndexes_AreNotEqual()
        {
            Assert.AreNotEqual(
                LevelValidationError.ClueUnknownCharacter(0, 99),
                LevelValidationError.ClueUnknownCharacter(1, 99));
        }

        [Test]
        public void ClueUnknownCharacter_DifferentCharacterIds_AreNotEqual()
        {
            // One clue with two unknown ids gives two errors: they must be different.
            Assert.AreNotEqual(
                LevelValidationError.ClueUnknownCharacter(0, 98),
                LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void ClueUnknownCharacter_AndClueAboutVictim_SameClueIndex_AreNotEqual()
        {
            // Same clue, different problems: the code must be part of Equals.
            Assert.AreNotEqual(
                LevelValidationError.ClueUnknownCharacter(0, 1),
                LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void ClueUnknownCharacter_ToString_ContainsClueIndexAndCharacterId()
        {
            // Act
            string text = LevelValidationError.ClueUnknownCharacter(7, 99).ToString();

            // Assert
            StringAssert.Contains("7", text);
            StringAssert.Contains("99", text);
            StringAssert.DoesNotContain("Unknown error", text);
        }

        [Test]
        public void ClueUnknownRoom_SetsCodeClueIndexAndRoomId()
        {
            // Act
            LevelValidationError error = LevelValidationError.ClueUnknownRoom(2, 9);

            // Assert
            Assert.AreEqual(LevelErrorCode.ClueUnknownRoom, error.Code);
            Assert.AreEqual(2, error.ClueIndex);
            Assert.AreEqual(9, error.RoomId);
            Assert.IsNull(error.CharacterId);
        }

        [Test]
        public void ClueUnknownRoom_DifferentClueIndexes_AreNotEqual()
        {
            Assert.AreNotEqual(
                LevelValidationError.ClueUnknownRoom(0, 9),
                LevelValidationError.ClueUnknownRoom(1, 9));
        }

        [Test]
        public void ClueUnknownRoom_DifferentRoomIds_AreNotEqual()
        {
            Assert.AreNotEqual(
                LevelValidationError.ClueUnknownRoom(0, 8),
                LevelValidationError.ClueUnknownRoom(0, 9));
        }

        [Test]
        public void ClueUnknownRoom_ToString_ContainsClueIndexAndRoomId()
        {
            // Act
            string text = LevelValidationError.ClueUnknownRoom(7, 9).ToString();

            // Assert
            StringAssert.Contains("7", text);
            StringAssert.Contains("9", text);
            StringAssert.DoesNotContain("Unknown error", text);
        }

        [Test]
        public void ClueUnknownObjectType_SetsCodeAndClueIndex()
        {
            // Act
            LevelValidationError error = LevelValidationError.ClueUnknownObjectType(2);

            // Assert
            Assert.AreEqual(LevelErrorCode.ClueUnknownObjectType, error.Code);
            Assert.AreEqual(2, error.ClueIndex);
            Assert.IsNull(error.ObjectId);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void ClueUnknownObjectType_DifferentClueIndexes_AreNotEqual()
        {
            Assert.AreNotEqual(
                LevelValidationError.ClueUnknownObjectType(0),
                LevelValidationError.ClueUnknownObjectType(1));
        }

        [Test]
        public void ClueUnknownObjectType_AndClueAboutVictim_SameClueIndex_AreNotEqual()
        {
            // Both errors have only ClueIndex: the code must be part of Equals.
            Assert.AreNotEqual(
                LevelValidationError.ClueUnknownObjectType(0),
                LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void ClueUnknownObjectType_ToString_ContainsClueIndex()
        {
            // Act
            string text = LevelValidationError.ClueUnknownObjectType(7).ToString();

            // Assert
            StringAssert.Contains("7", text);
            StringAssert.DoesNotContain("Unknown error", text);
        }

        [Test]
        public void ClueOnBlockedObject_SetsCodeAndClueIndex()
        {
            // Act
            LevelValidationError error = LevelValidationError.ClueOnBlockedObject(2);

            // Assert
            Assert.AreEqual(LevelErrorCode.ClueOnBlockedObject, error.Code);
            Assert.AreEqual(2, error.ClueIndex);
            Assert.IsNull(error.ObjectId);
        }

        [Test]
        public void ClueOnBlockedObject_DifferentClueIndexes_AreNotEqual()
        {
            Assert.AreNotEqual(
                LevelValidationError.ClueOnBlockedObject(0),
                LevelValidationError.ClueOnBlockedObject(1));
        }

        [Test]
        public void ClueOnBlockedObject_AndClueUnknownObjectType_SameClueIndex_AreNotEqual()
        {
            // Both errors have only ClueIndex: the code must be part of Equals.
            Assert.AreNotEqual(
                LevelValidationError.ClueOnBlockedObject(0),
                LevelValidationError.ClueUnknownObjectType(0));
        }

        [Test]
        public void ClueOnBlockedObject_ToString_ContainsClueIndex()
        {
            // Act
            string text = LevelValidationError.ClueOnBlockedObject(7).ToString();

            // Assert
            StringAssert.Contains("7", text);
            StringAssert.DoesNotContain("Unknown error", text);
        }

        [Test]
        public void ClueFalseForSolution_SetsCodeAndClueIndex()
        {
            // Act
            LevelValidationError error = LevelValidationError.ClueFalseForSolution(2);

            // Assert
            Assert.AreEqual(LevelErrorCode.ClueFalseForSolution, error.Code);
            Assert.AreEqual(2, error.ClueIndex);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void ClueFalseForSolution_DifferentClueIndexes_AreNotEqual()
        {
            Assert.AreNotEqual(
                LevelValidationError.ClueFalseForSolution(0),
                LevelValidationError.ClueFalseForSolution(1));
        }

        [Test]
        public void ClueFalseForSolution_AndClueOnBlockedObject_SameClueIndex_AreNotEqual()
        {
            // Both errors have only ClueIndex: the code must be part of Equals.
            Assert.AreNotEqual(
                LevelValidationError.ClueFalseForSolution(0),
                LevelValidationError.ClueOnBlockedObject(0));
        }

        [Test]
        public void ClueFalseForSolution_ToString_ContainsClueIndex()
        {
            // Act
            string text = LevelValidationError.ClueFalseForSolution(7).ToString();

            // Assert
            StringAssert.Contains("7", text);
            StringAssert.DoesNotContain("Unknown error", text);
        }

        [Test]
        public void VictimHasClue_SetsCodeAndClueIndex()
        {
            // Act
            LevelValidationError error = LevelValidationError.VictimHasClue(2);

            // Assert
            Assert.AreEqual(LevelErrorCode.VictimHasClue, error.Code);
            Assert.AreEqual(2, error.ClueIndex);
            Assert.IsNull(error.CharacterId);
        }

        [Test]
        public void VictimHasClue_DifferentClueIndexes_AreNotEqual()
        {
            Assert.AreNotEqual(
                LevelValidationError.VictimHasClue(0),
                LevelValidationError.VictimHasClue(1));
        }

        [Test]
        public void VictimHasClue_AndClueAboutVictim_SameClueIndex_AreNotEqual()
        {
            // Both errors have only ClueIndex: the code must be part of Equals.
            // They are easy to mix up: the victim OWNS the clue / the clue NAMES the victim.
            Assert.AreNotEqual(
                LevelValidationError.VictimHasClue(0),
                LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void VictimHasClue_ToString_ContainsClueIndex()
        {
            // Act
            string text = LevelValidationError.VictimHasClue(7).ToString();

            // Assert
            StringAssert.Contains("7", text);
            StringAssert.DoesNotContain("Unknown error", text);
        }

        [Test]
        public void SuspectClueCountOutOfRange_SetsCodeCharacterAndCount()
        {
            // Act
            LevelValidationError error = LevelValidationError.SuspectClueCountOutOfRange(3, 4);

            // Assert
            Assert.AreEqual(LevelErrorCode.SuspectClueCountOutOfRange, error.Code);
            Assert.AreEqual(3, error.CharacterId);
            Assert.AreEqual(4, error.ClueCount);
            Assert.IsNull(error.ClueIndex);
        }

        [Test]
        public void SuspectClueCountOutOfRange_DifferentCounts_AreNotEqual()
        {
            // ClueCount is a new field: it must be part of Equals.
            Assert.AreNotEqual(
                LevelValidationError.SuspectClueCountOutOfRange(3, 0),
                LevelValidationError.SuspectClueCountOutOfRange(3, 4));
        }

        [Test]
        public void SuspectClueCountOutOfRange_SameValues_HaveSameHashCode()
        {
            // ClueCount is a new field: equal errors must have equal hash codes.
            Assert.AreEqual(
                LevelValidationError.SuspectClueCountOutOfRange(3, 4).GetHashCode(),
                LevelValidationError.SuspectClueCountOutOfRange(3, 4).GetHashCode());
        }

        [Test]
        public void SuspectClueCountOutOfRange_ToString_ContainsCharacterAndCount()
        {
            // Act
            string text = LevelValidationError.SuspectClueCountOutOfRange(3, 4).ToString();

            // Assert
            StringAssert.Contains("3", text);
            StringAssert.Contains("4", text);
            StringAssert.DoesNotContain("Unknown error", text);
        }

        [Test]
        public void NoStartingCharacter_SetsOnlyCode()
        {
            // Act
            LevelValidationError error = LevelValidationError.NoStartingCharacter();

            // Assert
            // A problem of the whole level: no clue, character or room.
            Assert.AreEqual(LevelErrorCode.NoStartingCharacter, error.Code);
            Assert.IsNull(error.ClueIndex);
            Assert.IsNull(error.CharacterId);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void NoStartingCharacter_TwoErrors_AreEqual()
        {
            Assert.AreEqual(
                LevelValidationError.NoStartingCharacter(),
                LevelValidationError.NoStartingCharacter());
        }

        [Test]
        public void NoStartingCharacter_ToString_IsNotUnknownError()
        {
            // Act
            string text = LevelValidationError.NoStartingCharacter().ToString();

            // Assert
            StringAssert.DoesNotContain("Unknown error", text);
        }

        [Test]
        public void DuplicateClue_SetsCodeAndClueIndex()
        {
            // Act
            LevelValidationError error = LevelValidationError.DuplicateClue(4);

            // Assert
            Assert.AreEqual(LevelErrorCode.DuplicateClue, error.Code);
            Assert.AreEqual(4, error.ClueIndex);
            Assert.IsNull(error.CharacterId);
        }

        [Test]
        public void DuplicateClue_OtherIndex_AreNotEqual()
        {
            Assert.AreNotEqual(
                LevelValidationError.DuplicateClue(1),
                LevelValidationError.DuplicateClue(2));
        }

        [Test]
        public void DuplicateClue_SameIndexAsOtherClueError_AreNotEqual()
        {
            // The same ClueIndex, but another code: the code must be compared too.
            Assert.AreNotEqual(
                LevelValidationError.DuplicateClue(1),
                LevelValidationError.ClueFalseForSolution(1));
        }

        [Test]
        public void DuplicateClue_ToString_ContainsClueIndex()
        {
            // Act
            string text = LevelValidationError.DuplicateClue(4).ToString();

            // Assert
            StringAssert.Contains("4", text);
            StringAssert.DoesNotContain("Unknown error", text);
        }

        // A guard for all codes, also the future ones. It calls every public factory
        // (by reflection, with default arguments: 0, (0, 0)...) and checks that:
        // - every code except None has a factory, so a new code can not be forgotten;
        // - no factory gives "Unknown error", so every code has a line in ToString.
        // Reflection is used only here, in a test: the constructor stays private.
        [Test]
        public void Factories_EveryCodeExceptNone_HasFactoryAndOwnText()
        {
            // Arrange
            IEnumerable<MethodInfo> factories = typeof(LevelValidationError)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(method => method.ReturnType == typeof(LevelValidationError));

            HashSet<LevelErrorCode> codesWithFactory = new HashSet<LevelErrorCode>();

            // Act + Assert
            foreach (MethodInfo factory in factories)
            {
                // All parameters are value types (int, GridPosition), default is enough.
                object[] arguments = factory.GetParameters()
                    .Select(parameter => Activator.CreateInstance(parameter.ParameterType))
                    .ToArray();

                LevelValidationError error = (LevelValidationError)factory.Invoke(null, arguments);
                codesWithFactory.Add(error.Code);

                StringAssert.DoesNotContain("Unknown error", error.ToString(), $"{factory.Name} has no text in ToString");
            }

            foreach (LevelErrorCode code in Enum.GetValues(typeof(LevelErrorCode)))
            {
                if (code != LevelErrorCode.None)
                    Assert.IsTrue(codesWithFactory.Contains(code), $"Code {code} has no factory");
            }
        }
    }
}
