using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    // Tests for LevelValidator.SolutionRules.cs. Helpers are in LevelValidatorTest.cs.
    public partial class LevelValidatorTest
    {
        // ---------- Solution: every character has a cell ----------
        // CreateSolvedLevel is a correct 3 x 3 level; CorrectSolution is its answer.
        // Tests remove a part of the answer or break the map, and check what happens.

        [Test]
        public void Validate_EveryCharacterHasCell_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_CharacterWithoutCell_ReturnsSolutionError()
        {
            // Arrange: character 3 has no cell. The victim (1) and character 2
            // are still alone in room 2, so no other solution rule can complain.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.CharacterNotInSolution(3));
        }

        // One error for each character, not one error for the whole solution:
        // the designer sees at once which characters are missing.
        [Test]
        public void Validate_EmptySolution_ReturnsErrorForEachCharacter()
        {
            // Arrange: no WithSolution, so the solution is empty.
            LevelData level = CreateSolvedLevel().Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(4, result.Errors.Count, "Expected 4 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(1));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(2));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));

            // Without solution cells LevelBuilder gives always-true default clues,
            // they leave every cell, so nobody is a starting character (rule 18).
            AssertHasError(result, LevelValidationError.NoStartingCharacter());
        }

        // A blocking error (a row without a free cell): a correct solution can not exist,
        // so solution errors would be only noise. Only the map error is reported.
        [Test]
        public void Validate_BlockingErrorAndEmptySolution_ReturnsNoSolutionErrors()
        {
            // Arrange: the same map as in Validate_RowWithoutFreeCell_ReturnsRowError.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2))
                .WithBlockedCell(1, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.RowHasNoFreeCell(0));
        }

        // A non-blocking error (rooms without names) does not change the answer,
        // so it must not hide the solution errors.
        [Test]
        public void Validate_NonBlockingErrorAndEmptySolution_ReturnsSolutionErrors()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithRoomInfos()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(6, result.Errors.Count, "Expected 6 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.RoomHasNoName(1));
            AssertHasError(result, LevelValidationError.RoomHasNoName(2));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(1));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(2));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));

            // Empty solution: always-true default clues, no starting character (rule 18).
            AssertHasError(result, LevelValidationError.NoStartingCharacter());
        }

        // The other way round: a non-blocking error with a correct solution
        // gives only its own error, the solution rules add nothing.
        [Test]
        public void Validate_NonBlockingErrorAndCorrectSolution_ReturnsOnlyThatError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithRoomInfos(new RoomInfo(2, "room.hall"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.RoomHasNoName(1));
        }

        // ---------- Solution: only known characters ----------

        // A typo: the solution says 4 instead of 3. The designer gets both sides of it.
        // The cell (0, 2) is the same as in CorrectSolution, so the victim and
        // character 2 are still alone in room 2.
        [Test]
        public void Validate_TypoInSolutionId_ReturnsMissingAndUnknownErrors()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (4, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));
            AssertHasError(result, LevelValidationError.SolutionUnknownCharacter(4));
        }

        // Real character ids start from 1, so id 0 is never a known character.
        [Test]
        public void Validate_SolutionWithIdZero_ReturnsUnknownError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (0, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));
            AssertHasError(result, LevelValidationError.SolutionUnknownCharacter(0));
        }

        // One error for each unknown id, not one error for the whole solution.
        // Character 2 stays with the victim, so the victim's room rule has nothing to report.
        [Test]
        public void Validate_TwoUnknownIds_ReturnsErrorForEachId()
        {
            // Arrange: 4 instead of 3, and an extra entry 5.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (4, 0, 2), (5, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(3, result.Errors.Count, "Expected 3 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));
            AssertHasError(result, LevelValidationError.SolutionUnknownCharacter(4));
            AssertHasError(result, LevelValidationError.SolutionUnknownCharacter(5));
        }

        // An extra entry on top of a correct solution gives only one error.
        // Character 99 stands on (2, 2): the same row as character 3, the same column
        // as character 2 and in the victim's room. So this test also checks the decision
        // "the other solution rules skip unknown characters": if a future rule
        // (rows, columns, victim's room) counts character 99, this test fails.
        [Test]
        public void Validate_ExtraUnknownEntry_ReturnsOnlyUnknownError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 2), (99, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionUnknownCharacter(99));
        }

        // ---------- Solution: inside the grid ----------
        // Most tests move only character 3 (room 1). The victim and character 2
        // stay alone in room 2, so the other solution rules have nothing to report.

        [Test]
        public void Validate_SolutionCellRightOfGrid_ReturnsOutsideError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 3, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOutsideGrid(3, new GridPosition(3, 2)));
        }

        [Test]
        public void Validate_SolutionCellWithNegativeX_ReturnsOutsideError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, -1, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOutsideGrid(3, new GridPosition(-1, 2)));
        }

        // y = 3 is above the top row of a 3 x 3 grid (North).
        [Test]
        public void Validate_SolutionCellAboveGrid_ReturnsOutsideError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 3))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOutsideGrid(3, new GridPosition(0, 3)));
        }

        // One error for each character outside the grid.
        // Character 2 leaves the victim's room too. Characters outside the grid are
        // skipped by the other rules, so the victim's room rule (step 3.6) may report
        // that the victim is alone - decide it there.
        [Test]
        public void Validate_TwoCharactersOutsideGrid_ReturnsErrorForEach()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 5, 1), (3, 3, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertHasError(result, LevelValidationError.SolutionOutsideGrid(2, new GridPosition(5, 1)));
            AssertHasError(result, LevelValidationError.SolutionOutsideGrid(3, new GridPosition(3, 2)));
        }

        // An unknown character outside the grid is reported only once, as unknown.
        [Test]
        public void Validate_UnknownCharacterOutsideGrid_ReturnsOnlyUnknownError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 2), (99, 5, 5))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionUnknownCharacter(99));
        }

        // ---------- Solution: not on Blocked cells ----------
        // The tables stand under characters of CorrectSolution. After each table every row,
        // column and room still has a free cell, so no blocking error stops the solution rules.

        [Test]
        public void Validate_CharacterOnTable_ReturnsBlockedError()
        {
            // Arrange: a table under character 3.
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(1, (0, 2))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOnBlockedCell(3, new GridPosition(0, 2)));
        }

        [Test]
        public void Validate_TwoCharactersOnTables_ReturnsErrorForEach()
        {
            // Arrange: tables under character 2 (room 2) and character 3 (room 1).
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(2, (2, 1))
                .WithBlockedCell(1, (0, 2))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(3, result.Errors.Count, "Expected 3 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.SolutionOnBlockedCell(2, new GridPosition(2, 1)));
            AssertHasError(result, LevelValidationError.SolutionOnBlockedCell(3, new GridPosition(0, 2)));

            // The default clues of LevelBuilder point at the solution cells, and both are
            // tables now. Nobody can stand there, so nobody is a starting character (rule 18).
            AssertHasError(result, LevelValidationError.NoStartingCharacter());
        }

        // A character can sit on a sofa: an object on the cell is not always an error.
        [Test]
        public void Validate_CharacterOnSofa_ReturnsValidResult()
        {
            // Arrange: a sofa under character 3.
            LevelData level = CreateSolvedLevel()
                .WithObject(1, TestObjectTypes.Sofa, (0, 2))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        // A table and character 3 on the same cell outside the grid.
        // IsBlocked does not check the grid bounds, so the rule must skip this cell itself.
        // Each problem gives one error: the object is outside, the character is outside.
        [Test]
        public void Validate_CharacterOnTableOutsideGrid_ReturnsOnlyOutsideErrors()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithObject(50, TestObjectTypes.Table, (3, 2))
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 3, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectOutsideGrid(50));
            AssertHasError(result, LevelValidationError.SolutionOutsideGrid(3, new GridPosition(3, 2)));
        }

        // An unknown character on a table is reported only once, as unknown.
        [Test]
        public void Validate_UnknownCharacterOnTable_ReturnsOnlyUnknownError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(2, (2, 2))
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 2), (99, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionUnknownCharacter(99));
        }

        // ---------- Solution: one character per row and column ----------
        // In every test the victim (1) and character 2 stay alone in room 2,
        // so only the row and column rules can find a problem.

        [Test]
        public void Validate_TwoCharactersInOneRow_ReturnsRowError()
        {
            // Arrange: character 3 moves to row 1, where character 2 already is.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionRowConflict(1));
        }

        [Test]
        public void Validate_TwoCharactersInOneColumn_ReturnsColumnError()
        {
            // Arrange: character 2 moves to column 1, where the victim already is.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 1, 1), (3, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionColumnConflict(1));
        }

        // Two characters on one cell are in the same row AND the same column.
        // There is no separate rule for it (see the decision log): these two errors are enough.
        [Test]
        public void Validate_TwoCharactersOnOneCell_ReturnsRowAndColumnErrors()
        {
            // Arrange: character 2 stands on the cell of the victim.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 1, 0), (3, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.SolutionRowConflict(0));
            AssertHasError(result, LevelValidationError.SolutionColumnConflict(1));
        }

        // Three characters in one row are still one problem, so one error.
        //     y=2   .  .  .
        //     y=1  [3][1][2]
        //     y=0   .  .  .
        [Test]
        public void Validate_ThreeCharactersInOneRow_ReturnsOneError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 1), (2, 2, 1), (3, 0, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionRowConflict(1));
        }

        // The error must name the row, not the number of characters in it.
        // Three characters in row 0: with the bug "count instead of row" the error
        // would say row 3, and a 3 x 3 grid has no row 3 at all.
        [Test]
        public void Validate_RowConflict_ReturnsRowNumberNotCount()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 0), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionRowConflict(0));
        }

        // Character 3 is outside the grid, but "in row 1" with character 2.
        // It is already reported as outside, so it is not counted in the row.
        [Test]
        public void Validate_CharacterOutsideGridInBusyRow_ReturnsOnlyOutsideError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 5, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOutsideGrid(3, new GridPosition(5, 1)));
        }

        // A character on a table is still counted in its row: "on a table" and
        // "two in one row" are two different problems.
        [Test]
        public void Validate_CharacterOnTableInBusyRow_ReturnsBlockedAndRowErrors()
        {
            // Arrange: character 3 moves to (0, 1) and stands on a table there.
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(1, (0, 1))
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.SolutionOnBlockedCell(3, new GridPosition(0, 1)));
            AssertHasError(result, LevelValidationError.SolutionRowConflict(1));
        }

        // ---------- Solution: the victim is alone with the killer ----------
        // On CreateSolvedLevel the victim can not be alone without a row or column conflict,
        // so the first two tests use their own small maps.

        // Three rooms, one for each column: every character is alone in its room.
        //     y=2  [3] .  .
        //     y=1   .  . [2]
        //     y=0   . [1] .
        //         r1  r2  r3
        [Test]
        public void Validate_VictimAloneInRoom_ReturnsVictimError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (0, 2))
                .WithRoom(2, (1, 0), (1, 1), (1, 2))
                .WithRoom(3, (2, 0), (2, 1), (2, 2))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.VictimNotAloneWithKiller(2, 1));
        }

        // Room 1 is only the corner cell (0, 0), nobody stands there.
        // All three characters are in room 2, so the killer is not clear.
        [Test]
        public void Validate_ThreeCharactersInVictimRoom_ReturnsVictimError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0))
                .WithBackgroundRoom(2)
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.VictimNotAloneWithKiller(2, 3));
        }

        // The victim stands on a table, but is still in room 2 with character 2.
        // Only the table is a problem.
        [Test]
        public void Validate_VictimOnTableWithKiller_ReturnsOnlyBlockedError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(2, (1, 0))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOnBlockedCell(1, new GridPosition(1, 0)));
        }

        // The victim is outside the grid: it has no room, so this rule has nothing to check.
        [Test]
        public void Validate_VictimOutsideGrid_ReturnsOnlyOutsideError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 5, 0), (2, 2, 1), (3, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOutsideGrid(1, new GridPosition(5, 0)));
        }

        [Test]
        public void Validate_VictimWithoutCell_ReturnsOnlyMissingError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((2, 2, 1), (3, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.CharacterNotInSolution(1));
        }

        // Character 2 is outside the grid, so on the grid the victim is alone in room 2.
        // Decision: the rule reports it too - it says what it sees on the grid,
        // and the designer sees that this error comes from the other one.
        [Test]
        public void Validate_KillerOutsideGrid_ReturnsOutsideAndVictimErrors()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 5, 1), (3, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.SolutionOutsideGrid(2, new GridPosition(5, 1)));
            AssertHasError(result, LevelValidationError.VictimNotAloneWithKiller(2, 1));
        }

        // ---------- Rule 19: every clue is true for the solution ----------
        // CorrectSolution: victim 1 at (1, 0) and 2 at (2, 1) in room 2, 3 at (0, 2) in room 1.

        [Test]
        public void Validate_CluesTrueForSolution_ReturnsValidResult()
        {
            // Arrange
            // Three different kinds of clues, all true: the rule asks each clue itself.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new NotSameRoomAsClue(3, "clue.not_with_2", 2))
                .WithClue(new MapCornerClue(3, "clue.map_corner"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_FalseClueNotFirst_ReturnsItsIndex()
        {
            // Arrange
            // Character 3 is in room 1, not in room 2. The false clue is the third one:
            // catches "the index is always 0" bugs.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new MapCornerClue(3, "clue.map_corner"))
                .WithClue(new InRoomClue(3, "clue.room_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueFalseForSolution(2));
        }

        [Test]
        public void Validate_TwoFalseClues_ReturnsErrorForEach()
        {
            // Arrange
            // We do not stop at the first false clue: the designer sees all of them.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(3, "clue.room_2", 2))
                .WithClue(new SameRoomAsClue(2, "clue.with_3", 3))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueFalseForSolution(0));
            AssertHasError(result, LevelValidationError.ClueFalseForSolution(1));
        }

        [Test]
        public void Validate_ClueWithUnknownRoom_ReturnsOnlyUnknownRoomError()
        {
            // Arrange
            // "In room 9" is always false, but the real reason is "no room 9".
            // One problem, one error: rule 19 skips a clue that already has an error.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.attic", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        [Test]
        public void Validate_ClueWithUnknownObjectType_ReturnsOnlyUnknownTypeError()
        {
            // Arrange
            // No rug on the map: "on the rug" is always false. Only the real reason is reported.
            LevelData level = CreateLevelWithSofa()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_rug", TestObjectTypes.Rug.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        [Test]
        public void Validate_OnTableClue_ReturnsOnlyBlockedObjectError()
        {
            // Arrange
            // "On the table" is always false: ClueOnBlockedObject already says why.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueOnBlockedObject(0));
        }

        [Test]
        public void Validate_FalseClueAboutVictim_ReturnsOnlyClueAboutVictimError()
        {
            // Arrange
            // "3 in one room with the victim" is false too (3 is in room 1),
            // but rule 30 already reports this clue.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(3, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void Validate_ClueOwnerNotInSolution_ReturnsOnlyCharacterNotInSolution()
        {
            // Arrange
            // Character 3 has no cell, so its clue answers Unknown, not Violated.
            // Unknown is not an error: CharacterNotInSolution already tells the reason.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1))
                .WithClue(new InRoomClue(3, "clue.room_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.CharacterNotInSolution(3));
        }

        [Test]
        public void Validate_FalseClueAndBlockingError_ReturnsOnlyBlockingError()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // Rule 19 is a solution rule, so it does not run, and the false clue is not reported.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(3, "clue.room_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.WrongCharacterCount(4, 3));
        }

        // ---------- Rule 18: the level has a starting character ----------
        // CreateSolvedLevel: room 1 is the column x = 0, room 2 is the rest.
        // Room 1 has two corners, (0, 0) and (0, 2); (0, 1) has walls only West and East.
        // Most tests put a table on (0, 0), so room 1 has one free corner: (0, 2),
        // the cell of character 3 in CorrectSolution.
        // WithoutDefaultClues: every clue is written in the test.
        // Character 2 always has "in room 2": true, but many cells, so not a starting one.

        [Test]
        public void Validate_CornerOfRoomFromTwoClues_ReturnsValidResult()
        {
            // Arrange
            // Variant B: "in room 1" alone leaves (0, 1) and (0, 2), "in a corner" alone
            // leaves corners of every room. Together they leave only (0, 2):
            // character 3 is the starting one, though it is not the first suspect.
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(1, (0, 0))
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .WithClue(new RoomCornerClue(3, "clue.corner"))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_OnlyRoomClues_ReturnsNoStartingCharacter()
        {
            // Arrange
            // "In room 1" leaves two free cells, (0, 1) and (0, 2): not a starting character.
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(1, (0, 0))
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.NoStartingCharacter());
        }

        [Test]
        public void Validate_SecondCornerFree_ReturnsNoStartingCharacter()
        {
            // Arrange
            // No table on (0, 0) here: room 1 has two free corners, so "in a corner of
            // room 1" leaves two cells. Together with the next test it shows
            // that Blocked cells are not counted.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .WithClue(new RoomCornerClue(3, "clue.corner"))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.NoStartingCharacter());
        }

        [Test]
        public void Validate_ClueAboutOtherCharacterOnCard_DoesNotRemoveCells()
        {
            // Arrange
            // "Not in one room with 2" says Unknown while 2 is in the hand, so it does
            // not remove (0, 2). Character 3 is still the starting one.
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(1, (0, 0))
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .WithClue(new RoomCornerClue(3, "clue.corner"))
                .WithClue(new NotSameRoomAsClue(3, "clue.not_with_2", 2))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ClueWithErrorOnCard_IsSkipped()
        {
            // Arrange
            // "In room 9" says Violated on every cell and would remove (0, 2) too.
            // It already has its own error, so rule 18 skips it: one problem, one error.
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(1, (0, 0))
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .WithClue(new RoomCornerClue(3, "clue.corner"))
                .WithClue(new InRoomClue(3, "clue.attic", 9))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(3, 9));
        }

        [Test]
        public void Validate_NoStartingCharacterAndBlockingError_ReturnsOnlyBlockingError()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // Rule 18 is a solution rule, so it does not run, though nobody is a starting one.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .WithClue(new InRoomClue(4, "clue.room_1", 1))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.WrongCharacterCount(4, 3));
        }
    }
}
