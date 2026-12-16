using Newtonsoft.Json;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// The name of one room in the JSON file. It becomes a RoomInfo.
    /// The cells of the room are not here: they are in LevelDto.Grid.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoomDto
    {
        // The same number as in LevelDto.Grid.
        public int Id { get; set; }

        // A localization key, not the text itself.
        public string NameKey { get; set; }
    }
}
