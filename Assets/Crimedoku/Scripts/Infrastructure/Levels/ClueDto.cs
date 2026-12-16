using Crimedoku.Domain.Grid;
using Newtonsoft.Json;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// One clue in the JSON file. ClueRegistry makes a Clue from it.
    /// In the domain every kind of clue is its own class. Here it is one flat class for all
    /// kinds: the field "type" says which clue it is, and each kind uses only some of the
    /// other fields. A field that is not in the file stays null.
    /// </summary>
    // Not Required.Always like in the other DTOs: here most fields are optional.
    // So a typo in a name ("romId") would be skipped quietly. MissingMemberHandling.Error
    // makes an unknown name an error.
    [JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
    public sealed class ClueDto
    {
        // The name of the kind, for example "inRoom". All names are in ClueRegistry.
        [JsonProperty(Required = Required.Always)]
        public string Type { get; set; }

        // The character this clue is about.
        [JsonProperty(Required = Required.Always)]
        public int CharacterId { get; set; }

        // "int?", not "int": with a simple int we could not see the difference
        // between "no room in the file" and "room 0".
        public int? RoomId { get; set; }

        // The id of the object type, for example "sofa", like ObjectDto.Type.
        public string ObjectType { get; set; }

        public int? OtherCharacterId { get; set; }

        // In the file it is a word: "North", "South", "East" or "West".
        // "?" is important here: the default Direction is North,
        // so a forgotten direction would quietly become North.
        public Direction? Direction { get; set; }
    }
}
