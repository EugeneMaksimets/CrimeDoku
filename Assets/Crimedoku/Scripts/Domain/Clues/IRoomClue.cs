namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// A clue that names a room, for example "was in the kitchen" or "was not in the kitchen".
    /// LevelValidator checks that this room is on the map, without knowing the exact class.
    /// AloneInRoomClue and NotAloneInRoomClue do not have it: they name no room,
    /// they use the room where the character stands.
    /// </summary>
    public interface IRoomClue
    {
        // null = the clue CAN name a room, but this one does not
        // ("was in a corner of his room" instead of "in a corner of the kitchen").
        // Then there is nothing to check. InRoomClue and NotInRoomClue always name a room.
        int? RoomId { get; }
    }
}
