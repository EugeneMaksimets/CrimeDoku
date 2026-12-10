using System;
using System.Collections.Generic;
using System.Linq;

namespace Crimedoku.Domain.Checking
{
    /// <summary>
    /// One broken rule of the solution in the player's placement,
    /// for example "characters 2 and 5 stand in row 3".
    /// The move is still allowed (the player may make mistakes),
    /// the UI only highlights the characters from CharacterIds.
    /// It is a class, not a struct like LevelValidationError: it keeps a list,
    /// and Equals of a struct would compare the list reference, not the ids.
    /// </summary>
    public sealed class SolutionViolation
    {
        // A conflict needs at least two people: one person can not conflict with himself.
        private const int MinConflictCharacterCount = 2;

        // A violation about one person: the owner of a false clue, or the victim alone.
        private const int MinSingleCharacterCount = 1;

        public SolutionViolationCode Code { get; }

        // The characters to highlight. Sorted by id, so the UI and the tests
        // always get the same order.
        public IReadOnlyList<int> CharacterIds { get; }

        // Where the problem is. Each kind of violation fills only its own field,
        // all other fields stay null. See the factory methods below.
        public int? Row { get; }
        public int? Column { get; }

        // Index in LevelData.Clues.
        public int? ClueIndex { get; }

        public int? RoomId { get; }

        // Private, so nobody can create a violation with a wrong set of fields.
        // Use the factory methods instead.
        private SolutionViolation(
            SolutionViolationCode code,
            IEnumerable<int> characterIds,
            int? row = null,
            int? column = null,
            int? clueIndex = null,
            int? roomId = null)
        {
            if (characterIds == null)
                throw new ArgumentNullException(nameof(characterIds));

            // Our own copy: if the caller changes their list later,
            // this violation must not change.
            int[] ids = characterIds.ToArray();

            // A wrong number of characters is a bug in the code that found the violation
            // (SolutionChecker), not a mistake of the player, so we throw.
            int expectedMinCount = GetMinCharacterCount(code);
            if (ids.Length < expectedMinCount)
            {
                throw new ArgumentException(
                    $"{code} needs at least {expectedMinCount} characters, got {ids.Length}",
                    nameof(characterIds));
            }

            // The same character twice in one violation is also a bug.
            if (ids.Distinct().Count() != ids.Length)
                throw new ArgumentException("Character ids cannot repeat", nameof(characterIds));

            Array.Sort(ids);

            Code = code;
            // AsReadOnly, not the array itself: nobody can cast it back to an array and change it.
            CharacterIds = Array.AsReadOnly(ids);
            Row = row;
            Column = column;
            ClueIndex = clueIndex;
            RoomId = roomId;
        }

        public static SolutionViolation RowConflict(int row, IEnumerable<int> characterIds)
        {
            return new SolutionViolation(SolutionViolationCode.RowConflict, characterIds, row: row);
        }

        public static SolutionViolation ColumnConflict(int column, IEnumerable<int> characterIds)
        {
            return new SolutionViolation(SolutionViolationCode.ColumnConflict, characterIds, column: column);
        }

        // Only one character: the one whose clue is false.
        // Other characters that the clue talks about are not highlighted,
        // the player sees them in the clue text.
        public static SolutionViolation ClueViolated(int clueIndex, int characterId)
        {
            if (clueIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(clueIndex), "Clue index cannot be negative");

            return new SolutionViolation(SolutionViolationCode.ClueViolated, new[] { characterId }, clueIndex: clueIndex);
        }

        // All people in the victim's room, the victim too.
        public static SolutionViolation TooManyInVictimRoom(int roomId, IEnumerable<int> characterIds)
        {
            return new SolutionViolation(SolutionViolationCode.TooManyInVictimRoom, characterIds, roomId: roomId);
        }

        // Only the victim: nobody else is in the room, so there is nobody else to highlight.
        public static SolutionViolation VictimAlone(int roomId, int victimId)
        {
            return new SolutionViolation(SolutionViolationCode.VictimAlone, new[] { victimId }, roomId: roomId);
        }

        // How many characters a violation of this kind must have at least.
        // ClueViolated and VictimAlone are about one person, all others are conflicts
        // between several people.
        private static int GetMinCharacterCount(SolutionViolationCode code)
        {
            switch (code)
            {
                case SolutionViolationCode.ClueViolated:
                case SolutionViolationCode.VictimAlone:
                    return MinSingleCharacterCount;

                default:
                    return MinConflictCharacterCount;
            }
        }
    }
}
