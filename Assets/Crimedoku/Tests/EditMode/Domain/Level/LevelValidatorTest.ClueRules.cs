using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Room;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    // Tests for LevelValidator.ClueRules.cs. Helpers are in LevelValidatorTest.cs.
    public partial class LevelValidatorTest
    {
        // ---------- Clues: the victim is never the other character (rule 30) ----------
        // CreateSolvedLevel uses the default cast: character 1 is the victim, 2 and 3 are suspects.

        [Test]
        public void Validate_ClueAboutSuspect_ReturnsValidResult()
        {
            // Arrange
            // A NotSameRoomAsClue, so it is true for CorrectSolution (rule 19):
            // character 2 is in room 2, character 3 in room 1.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new NotSameRoomAsClue(2, "clue.not_with_3", 3))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ClueAboutVictim_ReturnsError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(2, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void Validate_ClueAboutVictimNotFirstInList_ReturnsItsIndex()
        {
            // Arrange
            // The bad clue is the third one: catches "the index is always 0" bugs.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room", 2))
                .WithClue(new NotSameRoomAsClue(3, "clue.not_with_2", 2))
                .WithClue(new SameRoomAsClue(3, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueAboutVictim(2));
        }

        [Test]
        public void Validate_VictimNotFirstInCharacters_ReturnsError()
        {
            // Arrange
            // The victim is the second character in the list.
            // Catches a loop that looks only at the first character.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.Create(2),
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(3))
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(2, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void Validate_TwoCluesAboutVictim_ReturnsErrorForEach()
        {
            // Arrange
            // The rule must not stop after the first bad clue.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(2, "clue.with_victim", 1))
                .WithClue(new SameRoomAsClue(3, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueAboutVictim(0));
            AssertHasError(result, LevelValidationError.ClueAboutVictim(1));
        }

        [Test]
        public void Validate_CluesWithoutOtherCharacter_ReturnsValidResult()
        {
            // Arrange
            // These clues name no other character, so they can not point at the victim.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room", 2))
                .WithClue(new AloneInRoomClue(3, "clue.alone"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ClueAboutUnknownCharacter_OnlyUnknownCharacterError()
        {
            // Arrange
            // Character 99 is not in the level. That is reported by ClueUnknownCharacter,
            // so the victim rule must stay quiet: one problem, one error.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(2, "clue.with_nobody", 99))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void Validate_ClueAboutVictimAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new SameRoomAsClue(2, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void Validate_ClueAboutVictimAndSolutionError_ReturnsBothErrors()
        {
            // Arrange
            // ClueAboutVictim is not a blocking error, so a solution error must still be reported.
            // Character 3 has no cell in the solution.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1))
                .WithClue(new SameRoomAsClue(2, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueAboutVictim(0));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));
        }

        [Test]
        public void Validate_DirectionClueAboutVictim_ReturnsError()
        {
            // Arrange
            // "South of the victim": DirectionFromCharacterClue has IOtherCharacterClue,
            // so rule 30 works for it without any change in the validator.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new DirectionFromCharacterClue(2, "clue.south_of_victim", 1, Direction.South))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void Validate_NotSameRoomClueAboutVictim_ReturnsError()
        {
            // Arrange
            // "Not in one room with the victim": NotSameRoomAsClue has IOtherCharacterClue,
            // so rule 30 works for it without any change in the validator.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new NotSameRoomAsClue(2, "clue.not_with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void Validate_NotSameRoomClueAboutUnknownCharacter_ReturnsError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new NotSameRoomAsClue(2, "clue.not_with_nobody", 99))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void Validate_DirectionClueAboutUnknownCharacter_ReturnsError()
        {
            // Arrange
            // The same interface gives the "unknown character" rule for free.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new DirectionFromCharacterClue(2, "clue.south_of_nobody", 99, Direction.South))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        // ---------- Clues: every named character is in the level ----------

        [Test]
        public void Validate_CluesAboutKnownCharacters_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room", 2))
                .WithClue(new NotSameRoomAsClue(3, "clue.not_with_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_UnknownOwner_ReturnsError()
        {
            // Arrange
            // A clue about character 99, but the level has only 1, 2 and 3.
            // Every clue has an owner, so this works for any clue type, not only IOtherCharacterClue.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(99, "clue.room", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void Validate_UnknownOwnerOfOtherCharacterClue_ReturnsError()
        {
            // Arrange
            // The other character (2) is fine, only the owner is unknown.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(99, "clue.with_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void Validate_OwnerAndOtherCharacterUnknown_ReturnsTwoErrors()
        {
            // Arrange
            // One error per missing id: both have the same ClueIndex.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(98, "clue.with_nobody", 99))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueUnknownCharacter(0, 98));
            AssertHasError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void Validate_UnknownCharacterNotFirstClue_ReturnsItsIndex()
        {
            // Arrange
            // The bad clue is the third one: catches "the index is always 0" bugs.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room", 2))
                .WithClue(new NotSameRoomAsClue(3, "clue.not_with_2", 2))
                .WithClue(new InRoomClue(99, "clue.room", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(2, 99));
        }

        [Test]
        public void Validate_UnknownCharacterAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new InRoomClue(99, "clue.room", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        // ---------- Clues: a named room is on the map ----------
        // CreateSolvedLevel has rooms 1 and 2.

        [Test]
        public void Validate_CluesAboutKnownRooms_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room", 2))
                .WithClue(new NotInRoomClue(3, "clue.not_room", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_InRoomClueUnknownRoom_ReturnsError()
        {
            // Arrange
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
        public void Validate_NotInRoomClueUnknownRoom_ReturnsError()
        {
            // Arrange
            // The second class with IRoomClue: the rule must work for it too.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new NotInRoomClue(2, "clue.not_attic", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        [Test]
        public void Validate_RoomCornerClueUnknownRoom_ReturnsError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new RoomCornerClue(2, "clue.attic_corner", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        [Test]
        public void Validate_NotRoomCornerClueUnknownRoom_ReturnsError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new NotRoomCornerClue(2, "clue.not_attic_corner", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        [Test]
        public void Validate_RoomClueWithoutRoom_ReturnsValidResult()
        {
            // Arrange
            // "In a corner of his room": RoomId is null, there is no room to check.
            // Both are true for CorrectSolution (rule 19): 3 at (0, 2) is in a corner of room 1,
            // 2 at (2, 1) has walls only in the East, so it is not in a corner.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new RoomCornerClue(3, "clue.any_corner"))
                .WithClue(new NotRoomCornerClue(2, "clue.not_any_corner"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_UnknownRoomNotFirstClue_ReturnsItsIndex()
        {
            // Arrange
            // The bad clue is the third one: catches "the index is always 0" bugs.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room", 2))
                .WithClue(new AloneInRoomClue(3, "clue.alone"))
                .WithClue(new InRoomClue(3, "clue.attic", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(2, 9));
        }

        [Test]
        public void Validate_TwoCluesWithUnknownRooms_ReturnsErrorForEach()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.attic", 9))
                .WithClue(new NotInRoomClue(3, "clue.not_cellar", 8))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueUnknownRoom(0, 9));
            AssertHasError(result, LevelValidationError.ClueUnknownRoom(1, 8));
        }

        [Test]
        public void Validate_RoomWithNameButNoCells_ReturnsClueUnknownRoom()
        {
            // Arrange
            // Room 9 has a name (RoomInfo), but no cells on the grid.
            // The player can not stand in it, so for the clue it does not exist.
            LevelData level = CreateSolvedLevel()
                .WithRoomInfos(
                    new RoomInfo(1, "room.1"),
                    new RoomInfo(2, "room.2"),
                    new RoomInfo(9, "room.attic"))
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.attic", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.RoomInfoWithoutRoom(9));
            AssertHasError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        [Test]
        public void Validate_UnknownRoomAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new InRoomClue(2, "clue.attic", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        // ---------- Clues: a named object type is on the map ----------
        // CreateLevelWithSofa adds one sofa to CreateSolvedLevel. There is no table.

        [Test]
        public void Validate_CluesAboutTypeOnMap_ReturnsValidResult()
        {
            // Arrange
            // Both clues are true for this solution (rule 19): 2 is on the sofa,
            // 3 is in room 1, behind the wall from the sofa.
            LevelData level = CreateLevelWithSofa()
                .WithSolution(SolutionWithCharacter2OnSofa)
                .WithClue(new OnObjectClue(2, "clue.on_sofa", TestObjectTypes.Sofa.Id))
                .WithClue(new NotNextToObjectClue(3, "clue.not_near_sofa", TestObjectTypes.Sofa.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_OnObjectClueUnknownType_ReturnsError()
        {
            // Arrange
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
        public void Validate_NextToObjectClueUnknownType_ReturnsError()
        {
            // Arrange
            // The second class with IObjectTypeClue: the rule must work for it too.
            LevelData level = CreateLevelWithSofa()
                .WithSolution(CorrectSolution)
                .WithClue(new NextToObjectClue(2, "clue.near_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        [Test]
        public void Validate_ObjectTypeClueOnMapWithoutObjects_ReturnsError()
        {
            // Arrange
            // CreateSolvedLevel has no objects at all.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_sofa", TestObjectTypes.Sofa.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        [Test]
        public void Validate_SameTypeIdButOtherTypeObject_ReturnsValidResult()
        {
            // Arrange
            // The map has a new MapObjectType with the same Id, not TestObjectTypes.Sofa.
            // Like a level loaded from a file. Guards "compare the Ids, not the type objects".
            LevelData level = CreateSolvedLevel()
                .WithObject(1, new MapObjectType(TestObjectTypes.Sofa.Id, true), (1, 2))
                .WithSolution(SolutionWithCharacter2OnSofa)
                .WithClue(new OnObjectClue(2, "clue.on_sofa", TestObjectTypes.Sofa.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_UnknownObjectTypeNotFirstClue_ReturnsItsIndex()
        {
            // Arrange
            // The bad clue is the third one: catches "the index is always 0" bugs.
            LevelData level = CreateLevelWithSofa()
                .WithSolution(SolutionWithCharacter2OnSofa)
                .WithClue(new OnObjectClue(2, "clue.on_sofa", TestObjectTypes.Sofa.Id))
                .WithClue(new InRoomClue(3, "clue.room", 1))
                .WithClue(new NextToObjectClue(3, "clue.near_rug", TestObjectTypes.Rug.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(2));
        }

        [Test]
        public void Validate_TwoCluesWithUnknownTypes_ReturnsErrorForEach()
        {
            // Arrange
            LevelData level = CreateLevelWithSofa()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_rug", TestObjectTypes.Rug.Id))
                .WithClue(new NextToObjectClue(3, "clue.near_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueUnknownObjectType(0));
            AssertHasError(result, LevelValidationError.ClueUnknownObjectType(1));
        }

        [Test]
        public void Validate_UnknownObjectTypeAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateLevelWithSofa()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new OnObjectClue(2, "clue.on_rug", TestObjectTypes.Rug.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        // ---------- Clues: "on an object" only for types you can stand on ----------
        // CreateLevelWithSofaAndTable: a sofa (you can sit on it) and a table (Blocked).

        [Test]
        public void Validate_OnObjectClueAboutSofa_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(SolutionWithCharacter2OnSofa)
                .WithClue(new OnObjectClue(2, "clue.on_sofa", TestObjectTypes.Sofa.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_OnObjectClueAboutTable_ReturnsError()
        {
            // Arrange
            // "Sat on the table" can never be true.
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
        public void Validate_NextToObjectClueAboutTable_ReturnsValidResult()
        {
            // Arrange
            // "Stood next to the table" is a normal clue: the rule is only for OnObjectClue.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new NextToObjectClue(2, "clue.near_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_NotOnObjectClueAboutTable_ReturnsError()
        {
            // Arrange
            // "Did not sit on the table" is always true, so it is useless (decision 2026-12-12).
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new NotOnObjectClue(2, "clue.not_on_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueOnBlockedObject(0));
        }

        [Test]
        public void Validate_NotNextToObjectClueAboutTable_ReturnsValidResult()
        {
            // Arrange
            // "Did not stand next to the table" is a normal clue, like "next to the table".
            // About character 3: it is in room 1, far from the table, so the clue is true
            // (rule 19). Character 2 stands right below the table.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new NotNextToObjectClue(3, "clue.not_near_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_NotOnObjectClueAboutSofa_ReturnsValidResult()
        {
            // Arrange
            // A sofa can be stood on: the rule must not report every NotOnObjectClue.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new NotOnObjectClue(2, "clue.not_on_sofa", TestObjectTypes.Sofa.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [TestCase("not_on")]
        [TestCase("not_near")]
        public void Validate_NegativeObjectClueAboutUnknownType_ReturnsOnlyUnknownTypeError(string kind)
        {
            // Arrange
            // No rug on the map. Both new classes are IObjectTypeClue, so the rule
            // ClueUnknownObjectType works for them without any change in the validator.
            Clue clue = kind == "not_on"
                ? new NotOnObjectClue(2, "clue.not_on_rug", TestObjectTypes.Rug.Id)
                : new NotNextToObjectClue(2, "clue.not_near_rug", TestObjectTypes.Rug.Id);
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(clue)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        [Test]
        public void Validate_OnObjectClueAboutUnknownType_ReturnsOnlyUnknownTypeError()
        {
            // Arrange
            // No rug on the map. ClueUnknownObjectType reports it, so this rule stays quiet:
            // one problem, one error.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_rug", TestObjectTypes.Rug.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        [Test]
        public void Validate_OnTableClueNotFirst_ReturnsItsIndex()
        {
            // Arrange
            // The bad clue is the third one: catches "the index is always 0" bugs.
            // The first two clues are true for the solution (2 sits on the sofa,
            // the table is its East neighbour), so they give no ClueFalseForSolution.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(SolutionWithCharacter2OnSofa)
                .WithClue(new OnObjectClue(2, "clue.on_sofa", TestObjectTypes.Sofa.Id))
                .WithClue(new NextToObjectClue(2, "clue.near_table", TestObjectTypes.Table.Id))
                .WithClue(new OnObjectClue(3, "clue.on_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueOnBlockedObject(2));
        }

        [Test]
        public void Validate_TwoOnTableClues_ReturnsErrorForEach()
        {
            // Arrange
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_table", TestObjectTypes.Table.Id))
                .WithClue(new OnObjectClue(3, "clue.on_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueOnBlockedObject(0));
            AssertHasError(result, LevelValidationError.ClueOnBlockedObject(1));
        }

        [Test]
        public void Validate_OnTableClueAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new OnObjectClue(2, "clue.on_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.ClueOnBlockedObject(0));
        }

        // ---------- Rule 17 (first part): the victim owns no clue ----------
        // The default cast of LevelBuilder: character 1 is the victim.

        [Test]
        public void Validate_CluesOfSuspects_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_VictimClueNotFirst_ReturnsItsIndex()
        {
            // Arrange
            // The victim's clue is the second one: catches "the index is always 0" bugs.
            // The clue is true (the victim is in room 2), so only the owner is wrong.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(1, "clue.victim_room_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.VictimHasClue(1));
        }

        [Test]
        public void Validate_TwoVictimClues_ReturnsErrorForEach()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(1, "clue.victim_room_2", 2))
                .WithClue(new MapEdgeClue(1, "clue.victim_edge"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.VictimHasClue(0));
            AssertHasError(result, LevelValidationError.VictimHasClue(1));
        }

        [Test]
        public void Validate_FalseVictimClue_ReturnsOnlyVictimHasClue()
        {
            // Arrange
            // The victim is in room 2, so "in room 1" is false too.
            // Rule 19 skips a clue that already has an error: one problem, one error.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(1, "clue.victim_room_1", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.VictimHasClue(0));
        }

        [Test]
        public void Validate_ClueOwnerUnknown_ReturnsOnlyUnknownCharacter()
        {
            // Arrange
            // Character 99 is not in the level, so it is not the victim.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(99, "clue.room_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void Validate_VictimClueAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new MapEdgeClue(1, "clue.victim_edge"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.VictimHasClue(0));
        }

        [Test]
        public void Validate_ClueOfEachOfTwoVictims_ReturnsErrorForEach()
        {
            // Arrange
            // A broken level with two victims (WrongVictimCount, a blocking error).
            // The rule must check every victim, not only the first one.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.CreateVictim(2),
                    TestCharacters.Create(3))
                .WithClue(new MapEdgeClue(1, "clue.victim_1_edge"))
                .WithClue(new MapEdgeClue(2, "clue.victim_2_edge"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(3, result.Errors.Count, "Expected three errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongVictimCount(2));
            AssertHasError(result, LevelValidationError.VictimHasClue(0));
            AssertHasError(result, LevelValidationError.VictimHasClue(1));
        }

        // ---------- Rules 17 and 29: every suspect owns 1 to 3 clues ----------
        // WithoutDefaultClues: LevelBuilder would add a clue for every suspect.
        // FakeClue is always Satisfied, so rule 19 stays quiet and only the count matters.
        // One clue in each test is a FakeAtCellClue on the solution cell: it makes
        // a starting character, so rule 18 stays quiet too.
        // The default cast: 1 is the victim, 2 and 3 are suspects.

        [Test]
        public void Validate_OneAndThreeCluesPerSuspect_ReturnsValidResult()
        {
            // Arrange
            // Both limits: 1 (the minimum) and 3 (the maximum) are allowed.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new FakeAtCellClue(2, "clue.2a", new GridPosition(2, 1)))
                .WithClue(new FakeClue(3, "clue.3a"))
                .WithClue(new FakeClue(3, "clue.3b"))
                .WithClue(new FakeClue(3, "clue.3c"))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_SuspectWithoutClues_ReturnsError()
        {
            // Arrange
            // Character 3 has no clue: an empty card.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new FakeAtCellClue(2, "clue.2a", new GridPosition(2, 1)))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SuspectClueCountOutOfRange(3, 0));
        }

        [Test]
        public void Validate_SuspectWithFourClues_ReturnsOneError()
        {
            // Arrange
            // Four clues are one problem, not one error per extra clue.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new FakeClue(2, "clue.2a"))
                .WithClue(new FakeClue(2, "clue.2b"))
                .WithClue(new FakeClue(2, "clue.2c"))
                .WithClue(new FakeClue(2, "clue.2d"))
                .WithClue(new FakeAtCellClue(3, "clue.3a", new GridPosition(0, 2)))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SuspectClueCountOutOfRange(2, 4));
        }

        [Test]
        public void Validate_TwoSuspectsWithoutClues_ReturnsErrorForEach()
        {
            // Arrange
            // The rule must not stop at the first suspect.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(3, result.Errors.Count, "Expected three errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.SuspectClueCountOutOfRange(2, 0));
            AssertHasError(result, LevelValidationError.SuspectClueCountOutOfRange(3, 0));

            // Without any clues nobody is a starting character either (rule 18).
            AssertHasError(result, LevelValidationError.NoStartingCharacter());
        }

        [Test]
        public void Validate_VictimClue_IsNotCountedForSuspects()
        {
            // Arrange
            // The victim's clue is reported by its own rule. It is not counted for anybody:
            // suspect 2 has 3 clues, and with the victim's clue a wrong count would be 4.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new FakeClue(1, "clue.victim"))
                .WithClue(new FakeClue(2, "clue.2a"))
                .WithClue(new FakeClue(2, "clue.2b"))
                .WithClue(new FakeClue(2, "clue.2c"))
                .WithClue(new FakeAtCellClue(3, "clue.3a", new GridPosition(0, 2)))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.VictimHasClue(0));
        }

        [Test]
        public void Validate_SuspectWithoutCluesAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new FakeClue(2, "clue.2a"))
                .WithClue(new FakeClue(3, "clue.3a"))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.SuspectClueCountOutOfRange(4, 0));
        }

        [Test]
        public void Validate_RepeatedSuspectId_ReturnsOnlyDuplicateIdError()
        {
            // Arrange
            // Two suspects with id 2 (a broken level): we can not say whose clue it is,
            // so the count rule skips them. DuplicateCharacterId already reports the problem.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(2, "name.other"))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateCharacterId(2));
        }

        // ---------- Rule 31: no repeated clues on one card ----------
        // All clues here are true for CorrectSolution: 2 is in room 2, 3 is in room 1.

        [Test]
        public void Validate_SameClueTwiceWithOtherText_ReturnsDuplicateClue()
        {
            // Arrange
            // The text keys differ, the fact is the same: the card would say it twice.
            // The error is on the later clue (index 1), the one to delete.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(2, "clue.room_2_again", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateClue(1));
        }

        [Test]
        public void Validate_SameClueThreeTimes_ReturnsErrorForEachRepeat()
        {
            // Arrange
            // One error for each repeat, not for each pair: 2 errors, not 3.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.a", 2))
                .WithClue(new InRoomClue(2, "clue.b", 2))
                .WithClue(new InRoomClue(2, "clue.c", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateClue(1));
            AssertHasError(result, LevelValidationError.DuplicateClue(2));
        }

        [Test]
        public void Validate_RepeatAfterOtherClue_ReturnsErrorOnRepeat()
        {
            // Arrange
            // The repeat is not next to the first clue: the rule compares with every earlier clue.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new NotInRoomClue(2, "clue.not_room_1", 1))
                .WithClue(new InRoomClue(2, "clue.room_2_again", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateClue(2));
        }

        [Test]
        public void Validate_SameClueOfTwoCharacters_ReturnsValidResult()
        {
            // Arrange
            // "2 is not in room 1" and "3 is not in room 2": the same class, other owners.
            // Also "not in room X" twice for one owner with other rooms is fine.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new NotInRoomClue(2, "clue.2_not_room_1", 1))
                .WithClue(new NotInRoomClue(3, "clue.3_not_room_1", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_SameDataOtherKind_ReturnsValidResult()
        {
            // Arrange
            // "In room 2" and "not in a corner of room 2" use the same room, but they are
            // other kinds of clue, so they are not a repeat.
            // Both are true: character 2 is on (2, 1), it has a wall only on the East
            // (the map edge), and a corner needs walls on two sides next to each other.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new NotRoomCornerClue(2, "clue.not_corner_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_FalseClueTwice_ReturnsFalseOnlyForFirst()
        {
            // Arrange
            // "2 is in room 1" is false. The repeat already has DuplicateClue,
            // so rule 19 skips it: the false fact is reported once, on the first clue.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_1", 1))
                .WithClue(new InRoomClue(2, "clue.room_1_again", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueFalseForSolution(0));
            AssertHasError(result, LevelValidationError.DuplicateClue(1));
        }

        [Test]
        public void Validate_DuplicateClueAndBlockingError_ReturnsBoth()
        {
            // Arrange
            // Rule 31 is a clue rule, not a solution rule: a blocking error does not hide it.
            // The grid is 3 x 4, so GridNotSquare blocks the solution rules.
            LevelData level = new LevelBuilder(3, 4)
                .WithRoom(1, (0, 0))
                .WithBackgroundRoom(2)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(2, "clue.room_2_again", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertHasError(result, LevelValidationError.GridNotSquare(3, 4));
            AssertHasError(result, LevelValidationError.DuplicateClue(1));
        }
    }
}
