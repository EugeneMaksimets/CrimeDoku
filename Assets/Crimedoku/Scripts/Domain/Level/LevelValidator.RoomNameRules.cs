using System.Collections.Generic;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Level
{
    // Part of LevelValidator. Room name rules: the rooms of the grid and the room names (RoomInfo) must match.
    // The order of all rules is in Validate (LevelValidator.cs).
    public sealed partial class LevelValidator
    {
        // Rule: every room of the grid has a name.
        // Clues and the level screen call a room by its name ("was in the kitchen").
        // Without a name the player would see an empty place.
        private static void ValidateEveryRoomHasName(LevelData level, List<LevelValidationError> errors)
        {
            foreach (RoomData room in level.Rooms)
            {
                if (!level.TryGetRoomInfo(room.RoomId, out _))
                    errors.Add(LevelValidationError.RoomHasNoName(room.RoomId));
            }
        }

        // Rule: every room name belongs to a room that exists in the grid.
        // Most likely a typo of the level designer: the name is for room 7,
        // but the grid has room 8.
        private static void ValidateEveryRoomInfoHasRoom(LevelData level, List<LevelValidationError> errors)
        {
            // Two names for the same missing room give one error, not two
            // (ValidateRoomInfoIdsAreUnique reports the repeat itself).
            HashSet<int> reportedIds = new HashSet<int>();

            foreach (RoomInfo roomInfo in level.RoomInfos)
            {
                if (!level.TryGetRoom(roomInfo.RoomId, out _) && reportedIds.Add(roomInfo.RoomId))
                    errors.Add(LevelValidationError.RoomInfoWithoutRoom(roomInfo.RoomId));
            }
        }

        // Rule: one room has one name.
        // With two names it is not clear which one to show. LevelData takes the first one,
        // and this rule tells the level designer about the problem.
        // One error for each repeated id, like for character and object ids.
        private static void ValidateRoomInfoIdsAreUnique(LevelData level, List<LevelValidationError> errors)
        {
            HashSet<int> seenIds = new HashSet<int>();
            HashSet<int> reportedIds = new HashSet<int>();

            foreach (RoomInfo roomInfo in level.RoomInfos)
            {
                if (!seenIds.Add(roomInfo.RoomId) && reportedIds.Add(roomInfo.RoomId))
                    errors.Add(LevelValidationError.DuplicateRoomInfo(roomInfo.RoomId));
            }
        }
    }
}
