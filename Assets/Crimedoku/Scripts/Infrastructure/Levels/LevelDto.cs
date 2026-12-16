using System.Collections.Generic;
using Crimedoku.Domain.Level;
using Newtonsoft.Json;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// One level exactly as it is written in the JSON file.
    /// DTO = "data transfer object": it only carries data from the file to the mapper.
    /// The mapper then makes a LevelData from it, and the game works only with LevelData.
    /// So a DTO has only simple types (numbers, strings, lists, enums) and other DTOs.
    /// Domain classes are not used here: they have no setters and check their data
    /// in the constructor, so the JSON reader can not fill them field by field.
    /// </summary>
    // Required.Always: a missing field or a null is an error with the name of the field.
    // Without it the reader would quietly put 0 or null there.
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class LevelDto
    {
        // The version of the file format, not of the level. When the format changes,
        // we can still see how to read the old files.
        public int Version { get; set; }

        // In the file it is a word: "Easy", "Medium" or "Hard".
        public LevelDifficulty Difficulty { get; set; }

        // Room ids, row by row, in the same order as in the file: Grid[0] is the top row,
        // the North. In the domain y = 0 is the South, so the mapper turns the rows over.
        public int[][] Grid { get; set; }

        public List<RoomDto> Rooms { get; set; }

        public List<ObjectDto> Objects { get; set; }

        public List<CharacterDto> Characters { get; set; }

        // All clues of all characters in one list: every clue says whose it is.
        public List<ClueDto> Clues { get; set; }

        // One item for each character. The order does not matter.
        public List<SolutionCellDto> Solution { get; set; }
    }
}
