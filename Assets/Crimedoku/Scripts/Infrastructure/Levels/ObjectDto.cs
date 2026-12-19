using Newtonsoft.Json;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// One object on the map (sofa, table...) in the JSON file. It becomes a MapObject.
    /// Example: { "id": 6, "type": "bench", "cells": [[1, 2], [2, 2]], "look": "garden_bench" }
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ObjectDto
    {
        public int Id { get; set; }

        // Only the id of the type, for example "sofa". "Can a character stand on it"
        // is not in the file: the catalog of types knows it, the same for all levels.
        public string Type { get; set; }

        // A list of cells, each cell is [x, y]: a sofa can take more than one cell.
        // y = 0 is the South (the bottom row), like in the domain.
        public int[][] Cells { get; set; }

        // Which picture of the type to draw ("garden_bench"). Not required, like the floor
        // of a room: levels made before looks have no "look" and must still load.
        // A missing field is null, and a null look is not written (see LevelJson).
        [JsonProperty(Required = Required.Default)]
        public string Look { get; set; }
    }
}
