using System;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Marks;
using Crimedoku.Domain.Moves;
using Crimedoku.Presentation.Grid;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.Grid
{
    /// <summary>
    /// Tests for VisibleMarks: which crosses the player sees on the map.
    /// The marks and the characters are put by PlayerMoves, like in the game,
    /// so the tests do not depend on how CellMarks and PlacementState are made.
    /// The level is 3 x 3: characters 1, 2 and 3, a table in (2, 2).
    /// </summary>
    [TestFixture]
    public class VisibleMarksTests
    {
        private static readonly GridPosition FirstCell = new GridPosition(0, 0);
        private static readonly GridPosition SecondCell = new GridPosition(1, 0);
        private static readonly GridPosition UpperCell = new GridPosition(0, 1);

        private PlayerMoves _moves;

        [SetUp]
        public void SetUp()
        {
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithBlockedCell(1, (2, 2))
                .WithCharacters(
                    new CharacterData(1, "name.lady", "bio", CharacterRole.Victim, "lady"),
                    new CharacterData(2, "name.butler", "bio", CharacterRole.Suspect, "butler"),
                    new CharacterData(3, "name.maid", "bio", CharacterRole.Suspect, "maid"))
                .Build();

            _moves = new PlayerMoves(level);
        }

        [Test]
        public void Find_NoMarks_ReturnsEmpty()
        {
            CollectionAssert.IsEmpty(Find());
        }

        [Test]
        public void Find_MarkOnFreeCell_ReturnsIt()
        {
            // Arrange
            _moves.ToggleMark(FirstCell);

            // Act & Assert
            CollectionAssert.AreEqual(new[] { FirstCell }, Find());
        }

        // The token covers the cell, so the cross is not drawn, but it is not lost.
        [Test]
        public void Find_MarkUnderCharacter_IsNotInList()
        {
            // Arrange
            _moves.ToggleMark(FirstCell);
            _moves.ToggleMark(SecondCell);
            _moves.Place(2, FirstCell);

            // Act & Assert
            CollectionAssert.AreEqual(new[] { SecondCell }, Find());
            Assert.IsTrue(_moves.Marks.IsMarked(FirstCell), "The mark under the character was removed.");
        }

        [Test]
        public void Find_CharacterLeftMarkedCell_MarkIsSeenAgain()
        {
            // Arrange
            _moves.ToggleMark(FirstCell);
            _moves.Place(2, FirstCell);
            _moves.ReturnToHand(2);

            // Act & Assert
            CollectionAssert.AreEqual(new[] { FirstCell }, Find());
        }

        [Test]
        public void Find_CharacterMovedToOtherCell_MarkUnderOldCellIsSeen()
        {
            // Arrange
            _moves.ToggleMark(FirstCell);
            _moves.Place(2, FirstCell);
            _moves.Place(2, SecondCell);

            // Act & Assert
            CollectionAssert.AreEqual(new[] { FirstCell }, Find());
        }

        // A character on a cell without a mark does not add anything.
        [Test]
        public void Find_CharacterOnCellWithoutMark_ReturnsOnlyMarks()
        {
            // Arrange
            _moves.ToggleMark(FirstCell);
            _moves.Place(2, SecondCell);

            // Act & Assert
            CollectionAssert.AreEqual(new[] { FirstCell }, Find());
        }

        // The same order as CellMarks gives: by row, then by column.
        [Test]
        public void Find_SeveralMarks_ByRowThenByColumn()
        {
            // Arrange
            _moves.ToggleMark(UpperCell);
            _moves.ToggleMark(SecondCell);
            _moves.ToggleMark(FirstCell);

            // Act & Assert
            CollectionAssert.AreEqual(new[] { FirstCell, SecondCell, UpperCell }, Find());
        }

        // ---------- Mistakes ----------

        [Test]
        public void Find_NullMarks_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => VisibleMarks.Find(null, _moves.Placement));
            Assert.AreEqual("marks", exception.ParamName);
        }

        [Test]
        public void Find_NullPlacement_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => VisibleMarks.Find(new CellMarks(), null));
            Assert.AreEqual("placement", exception.ParamName);
        }

        // ---------- Helpers ----------

        private GridPosition[] Find()
        {
            return VisibleMarks.Find(_moves.Marks, _moves.Placement).ToArray();
        }
    }
}
