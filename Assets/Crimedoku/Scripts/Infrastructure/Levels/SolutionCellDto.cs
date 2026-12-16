using Newtonsoft.Json;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// The correct cell of one character in the JSON file.
    /// All these items together become a Solution.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SolutionCellDto
    {
        public int CharacterId { get; set; }

        // [x, y]. y = 0 is the South (the bottom row), like in the domain.
        // It is not a GridCell: a GridCell is what is in the cell (the room id),
        // and here we need where the cell is.
        public int[] Cell { get; set; }
    }
}
