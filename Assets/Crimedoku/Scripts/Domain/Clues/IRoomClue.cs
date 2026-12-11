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
        int RoomId { get; }
    }
}
