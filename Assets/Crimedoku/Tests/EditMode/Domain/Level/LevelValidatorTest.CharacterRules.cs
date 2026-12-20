using Crimedoku.Domain.Character;
using Crimedoku.Domain.Level;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    // Tests for LevelValidator.CharacterRules.cs. Helpers are in LevelValidatorTest.cs.
    public partial class LevelValidatorTest
    {
        // ---------- Characters ----------

        [Test]
        public void Validate_CharacterCountEqualsGridSize_ReturnsValidResult()
        {
            // Arrange
            // 3 x 3 grid, 3 characters, 1 victim, different ids.
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters(TestCharacters.CreateCast(3))
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_TooFewCharacters_ReturnsWrongCharacterCountError()
        {
            // Arrange
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters(TestCharacters.CreateCast(2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.WrongCharacterCount(2, 3));
        }

        [Test]
        public void Validate_TooManyCharacters_ReturnsWrongCharacterCountError()
        {
            // Arrange
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters(TestCharacters.CreateCast(4))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.WrongCharacterCount(4, 3));
        }

        [Test]
        public void Validate_NoCharacters_ReturnsCountAndVictimErrors()
        {
            // Arrange
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(0, 3));
            AssertHasError(result, LevelValidationError.WrongVictimCount(0));
        }

        [Test]
        public void Validate_NotSquareGrid_DoesNotCheckCharacterCount()
        {
            // Arrange
            // 4 x 3: N is not defined, so only GridNotSquare is reported,
            // even though 2 characters is wrong for both 3 and 4.
            LevelData level = new LevelBuilder(4, 3)
                .WithRoom(2, (0, 0))
                .WithBackgroundRoom(1)
                .WithCharacters(TestCharacters.CreateCast(2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.GridNotSquare(4, 3));
        }

        [Test]
        public void Validate_NoVictim_ReturnsWrongVictimCountError()
        {
            // Arrange
            // CreateMany makes only suspects.
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters(TestCharacters.CreateMany(1, 2, 3))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.WrongVictimCount(0));
        }

        [Test]
        public void Validate_TwoVictims_ReturnsWrongVictimCountError()
        {
            // Arrange
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.CreateVictim(2),
                    TestCharacters.Create(3))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.WrongVictimCount(2));
        }

        [Test]
        public void Validate_DuplicateCharacterId_ReturnsDuplicateError()
        {
            // Arrange
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(2, "name.other"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateCharacterId(2));
        }

        [Test]
        public void Validate_SameIdThreeTimes_ReturnsOneErrorForThisId()
        {
            // Arrange
            // Id 2 is used 3 times, but it is one problem, so one error.
            // Different names, so the test gets no errors about names.
            LevelData level = CreateTwoRoomLevel(4)
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(2, "name.other"),
                    TestCharacters.Create(2, "name.third"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateCharacterId(2));
        }

        [Test]
        public void Validate_TwoDifferentDuplicateIds_ReturnsErrorForEachId()
        {
            // Arrange
            // The rule must not stop after the first repeated id.
            LevelData level = CreateTwoRoomLevel(4)
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(1, "name.other"),
                    TestCharacters.Create(2),
                    TestCharacters.Create(2, "name.third"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateCharacterId(1));
            AssertHasError(result, LevelValidationError.DuplicateCharacterId(2));
        }

        // ---------- Character names ----------
        // Names are given in the tests, so it is easy to see which ones repeat.

        [Test]
        public void Validate_UniqueCharacterNames_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.boris"),
                    TestCharacters.Create(3, "name.clara"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_TwoCharactersWithSameName_ReturnsErrorForSecond()
        {
            // Arrange
            // The first Anna keeps her name, the second one must be renamed.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.anna"),
                    TestCharacters.Create(3, "name.clara"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateCharacterName(2));
        }

        [Test]
        public void Validate_ThreeCharactersWithSameName_ReturnsErrorForEachRepeat()
        {
            // Arrange
            // One error for each character that repeats an earlier name:
            // the level designer sees every character to rename (2 and 3).
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.anna"),
                    TestCharacters.Create(3, "name.anna"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateCharacterName(2));
            AssertHasError(result, LevelValidationError.DuplicateCharacterName(3));
        }

        [Test]
        public void Validate_TwoPairsWithSameNames_ReturnsErrorForEachPair()
        {
            // Arrange
            // The rule must not stop after the first repeated name.
            LevelData level = TestLevels.CreateLShapeLevel(4)
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.boris"),
                    TestCharacters.Create(3, "name.anna"),
                    TestCharacters.Create(4, "name.boris"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateCharacterName(3));
            AssertHasError(result, LevelValidationError.DuplicateCharacterName(4));
        }

        [Test]
        public void Validate_NamesDifferOnlyInCase_ReturnsValidResult()
        {
            // Arrange
            // Name keys are technical ids, not the text the player reads,
            // so they are compared exactly: "name.anna" and "name.Anna" are different keys.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.Anna"),
                    TestCharacters.Create(3, "name.clara"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_SameNameAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules. The name rule is not a solution rule,
            // so a repeated name must still be reported.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.anna"),
                    TestCharacters.Create(3, "name.clara"),
                    TestCharacters.Create(4, "name.dora"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.DuplicateCharacterName(2));
        }

        [Test]
        public void Validate_SameNameAndSolutionError_ReturnsBothErrors()
        {
            // Arrange
            // DuplicateCharacterName is not a blocking error: the solution rules
            // do not read names. So a solution error must still be reported.
            // Character 3 has no cell in the solution.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.anna"),
                    TestCharacters.Create(3, "name.clara"))
                .WithSolution((1, 1, 0), (2, 2, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateCharacterName(2));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));
        }

        // ---------- Character portraits ----------
        // Portraits are given in the tests, so it is easy to see which ones repeat.

        [Test]
        public void Validate_UniqueCharacterPortraits_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithCharacters(CreateWithPortraits("lady", "butler", "maid"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_TwoCharactersWithSamePortrait_ReturnsErrorForSecond()
        {
            // Arrange
            // The first butler keeps the portrait, the second one must get another.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(CreateWithPortraits("lady", "butler", "butler"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateCharacterPortrait(3));
        }

        [Test]
        public void Validate_ThreeCharactersWithSamePortrait_ReturnsErrorForEachRepeat()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithCharacters(CreateWithPortraits("butler", "butler", "butler"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateCharacterPortrait(2));
            AssertHasError(result, LevelValidationError.DuplicateCharacterPortrait(3));
        }

        [Test]
        public void Validate_PortraitsDifferOnlyInCase_ReturnsValidResult()
        {
            // Arrange
            // Portrait ids are technical ids, so they are compared exactly, like name keys.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(CreateWithPortraits("lady", "Lady", "maid"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_SamePortraitAndSolutionError_ReturnsBothErrors()
        {
            // Arrange
            // DuplicateCharacterPortrait is not a blocking error: the solution rules
            // do not read portraits. Character 3 has no cell in the solution.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(CreateWithPortraits("lady", "butler", "butler"))
                .WithSolution((1, 1, 0), (2, 2, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateCharacterPortrait(3));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));
        }

        // Character 1 is the victim, the others are suspects; names are different.
        private static CharacterData[] CreateWithPortraits(params string[] portraitIds)
        {
            CharacterData[] characters = new CharacterData[portraitIds.Length];

            for (int i = 0; i < portraitIds.Length; i++)
            {
                int id = i + 1;
                characters[i] = new CharacterData(
                    id,
                    $"name.{id}",
                    "bio",
                    id == 1 ? CharacterRole.Victim : CharacterRole.Suspect,
                    portraitIds[i]);
            }

            return characters;
        }
    }
}
