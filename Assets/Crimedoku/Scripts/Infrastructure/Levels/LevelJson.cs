using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// The text of a level file. All rules of how the file looks are here:
    /// names start with a small letter, enums are words, empty fields are not written.
    /// The text must be easy to read for a person, because levels are made by hand.
    /// </summary>
    public static class LevelJson
    {
        private static readonly JsonSerializerSettings WriteSettings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,

            // NameKey -> "nameKey".
            ContractResolver = new CamelCasePropertyNamesContractResolver(),

            // A clue uses only some fields of ClueDto. The others are null: we skip them.
            NullValueHandling = NullValueHandling.Ignore,

            Converters =
            {
                // "Medium", not 2.
                new StringEnumConverter(),
                new OneLineArrayConverter()
            }
        };

        public static string Write(LevelDto dto)
        {
            if (dto == null)
                throw new ArgumentNullException(nameof(dto));

            return JsonConvert.SerializeObject(dto, WriteSettings);
        }

        public static LevelDto Read(string json)
        {
            if (json == null)
                throw new ArgumentNullException(nameof(json));

            try
            {
                LevelDto dto = JsonConvert.DeserializeObject<LevelDto>(json);

                if (dto == null)
                {
                    throw new LevelFormatException(
                        "Level file is empty or contains JSON null.");
                }

                return dto;
            }
            catch (JsonException exception)
            {
                throw new LevelFormatException(
                    $"Level file could not be read: {exception.Message}",
                    exception);
            }
        }

        // Formatting.Indented puts every number on its own line, so a 12x12 grid would take
        // more than 144 lines. This converter writes int[] in one line: [1, 1, 2].
        // So one row of the grid is one line, and the grid in the file looks like the map.
        private sealed class OneLineArrayConverter : JsonConverter<int[]>
        {
            // Only for writing. The standard reader reads arrays well.
            public override bool CanRead => false;

            public override void WriteJson(JsonWriter writer, int[] value, JsonSerializer serializer)
            {
                writer.WriteRawValue("[" + string.Join(", ", value) + "]");
            }

            public override int[] ReadJson(
                JsonReader reader,
                Type objectType,
                int[] existingValue,
                bool hasExistingValue,
                JsonSerializer serializer)
            {
                throw new NotSupportedException();
            }
        }
    }
}
