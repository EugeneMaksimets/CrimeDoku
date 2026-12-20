using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Room;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// Makes a LevelData (the level for the game) from a LevelDto (the level as in the file),
    /// and back (ToDto).
    /// If the file is written wrong, it throws LevelFormatException and says where the mistake is.
    /// It does not check the game rules (connected rooms, one victim, cells inside the grid...):
    /// that is the job of LevelValidator, and it can report all problems at once.
    /// </summary>
    public sealed class LevelMapper
    {
        // The version of the file format that this code can read (LevelDto.Version).
        public const int SupportedVersion = 1;

        // objectTypes is the catalog: type id ("sofa") -> the type. The file has only the id,
        // so "can a character stand on it" is the same in every level.
        // A null argument is a bug in the code, not a mistake in the file,
        // so it is ArgumentNullException, not LevelFormatException.
        public LevelData ToLevelData(
            LevelDto dto,
            IReadOnlyDictionary<string, MapObjectType> objectTypes)
        {
            if (dto == null)
                throw new ArgumentNullException(nameof(dto));

            if (objectTypes == null)
                throw new ArgumentNullException(nameof(objectTypes));

            // First: a file of another version can have other fields,
            // and then all other errors would only confuse.
            ValidateVersion(dto);

            GridData grid = MapGrid(dto.Grid);
            List<RoomInfo> roomInfos = MapItems(dto.Rooms, "rooms", CreateRoomInfo);
            List<MapObject> objects = MapItems(dto.Objects, "objects", item => CreateMapObject(item, objectTypes));
            List<CharacterData> characters = MapItems(dto.Characters, "characters", CreateCharacter);
            List<Clue> clues = MapItems(dto.Clues, "clues", ClueRegistry.Create);
            Solution solution = MapSolution(dto.Solution);

            try
            {
                return new LevelData(
                    grid,
                    characters,
                    objects,
                    roomInfos,
                    clues,
                    solution,
                    dto.Difficulty);
            }
            catch (ArgumentException exception)
            {
                // The parts above are already correct, so only the difficulty can be wrong here:
                // the file can say "None", or a number that is not in the enum.
                throw new LevelFormatException($"difficulty: {exception.Message}", exception);
            }
        }

        // The other way: LevelData -> LevelDto. LevelJson then makes the text from it.
        // Now only tests use it: the level editor changes the LevelDto itself and does not need it.
        // Later the level generator will need it: it makes a LevelData and has to write a file.
        // It does not check the level: that is the job of LevelValidator.
        // The type catalog is not needed: a MapObject already knows its type.
        public LevelDto ToDto(LevelData level)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            return new LevelDto
            {
                // Always the newest version, also when the level was read from an old file.
                Version = SupportedVersion,
                Difficulty = level.Difficulty,
                Grid = CreateGridRows(level.Grid),
                Rooms = level.RoomInfos.Select(CreateRoomDto).ToList(),
                Objects = level.Objects.Select(CreateObjectDto).ToList(),
                Characters = level.Characters.Select(CreateCharacterDto).ToList(),
                Clues = level.Clues.Select(ClueRegistry.ToDto).ToList(),
                Solution = CreateSolutionDtos(level.Solution)
            };
        }

        // ---------- LevelDto -> LevelData ----------

        private static void ValidateVersion(LevelDto dto)
        {
            if (dto.Version != SupportedVersion)
                throw new LevelFormatException($"Unsupported level format version: {dto.Version}. Expected version {SupportedVersion}.");
        }

        // The rows are turned over only here and in CreateGridRows (the other way).
        // In the file the top row (North) is the first one, so the file looks like the map.
        // In the domain y = 0 is the bottom row (South).
        private static GridData MapGrid(int[][] source)
        {
            if (source == null || source.Length == 0)
                throw new LevelFormatException("Grid cannot be null or empty.");

            if (source[0] == null || source[0].Length == 0)
                throw new LevelFormatException("Grid rows cannot be null or empty.");

            int height = source.Length;
            int width = source[0].Length;

            // All rows must have the same length, or the map has holes.
            // "Is the grid square" is a game rule, so LevelValidator checks it.
            for (int row = 0; row < height; row++)
            {
                if (source[row] == null || source[row].Length != width)
                    throw new LevelFormatException($"grid[{row}] has an invalid length. Expected {width} cells, like in the first row.");
            }

            GridCell[,] cells = new GridCell[width, height];

            for (int y = 0; y < height; y++)
            {
                int row = height - 1 - y;

                for (int x = 0; x < width; x++)
                {
                    int roomId = source[row][x];

                    if (roomId < 0)
                        throw new LevelFormatException($"grid[{row}][{x}]: room id cannot be negative, but it is {roomId}.");

                    cells[x, y] = new GridCell(roomId);
                }
            }

            return new GridData(cells);
        }

        // Maps every item of one list, and adds the place to the errors: "rooms[1]: ...".
        // The domain constructors throw ArgumentException for bad values (id 0, an empty
        // name key, an object without cells). In our code that would be a bug, but here the
        // values come from the file, so it becomes LevelFormatException.
        // So the checks are not written twice: the domain already has them.
        private static List<TResult> MapItems<TDto, TResult>(
            IReadOnlyList<TDto> source,
            string listName,
            Func<TDto, TResult> mapItem)
            where TDto : class
        {
            List<TResult> result = new List<TResult>(source.Count);

            for (int i = 0; i < source.Count; i++)
            {
                string place = $"{listName}[{i}]";

                // Required.Always checks the fields of a DTO, but not the items of a list:
                // "rooms": [null] is read without an error.
                if (source[i] == null)
                    throw new LevelFormatException($"{place} cannot be null.");

                try
                {
                    result.Add(mapItem(source[i]));
                }
                // Our own errors (an unknown clue type...) come here too: they say what is wrong,
                // but only this method knows the place.
                catch (Exception exception) when (exception is ArgumentException || exception is LevelFormatException)
                {
                    throw new LevelFormatException($"{place}: {exception.Message}", exception);
                }
            }

            return result;
        }

        private static RoomInfo CreateRoomInfo(RoomDto dto)
        {
            return new RoomInfo(dto.Id, dto.NameKey, dto.Floor);
        }

        private static MapObject CreateMapObject(
            ObjectDto dto,
            IReadOnlyDictionary<string, MapObjectType> objectTypes)
        {
            if (!objectTypes.TryGetValue(dto.Type, out MapObjectType type))
                throw new LevelFormatException($"Unknown object type '{dto.Type}' for object {dto.Id}.");

            List<GridPosition> positions = new List<GridPosition>(dto.Cells.Length);

            for (int i = 0; i < dto.Cells.Length; i++)
                positions.Add(MapCell(dto.Cells[i], $"Object {dto.Id}, cell {i}"));

            return new MapObject(dto.Id, type, positions, dto.Look);
        }

        private static CharacterData CreateCharacter(CharacterDto dto)
        {
            return new CharacterData(dto.Id, dto.NameKey, dto.BiographyKey, dto.Role, dto.Portrait);
        }

        // Many items become one Solution, so MapItems does not fit here.
        private static Solution MapSolution(IReadOnlyList<SolutionCellDto> source)
        {
            Dictionary<int, GridPosition> positions = new Dictionary<int, GridPosition>();

            for (int i = 0; i < source.Count; i++)
            {
                SolutionCellDto dto = source[i];

                if (dto == null)
                    throw new LevelFormatException($"solution[{i}] cannot be null.");

                GridPosition position = MapCell(dto.Cell, $"Solution for character {dto.CharacterId}");

                // LevelValidator can not find this mistake: a Solution keeps one cell
                // for each character, so the second cell would be lost here.
                if (!positions.TryAdd(dto.CharacterId, position))
                    throw new LevelFormatException($"Character {dto.CharacterId} appears more than once in the solution.");
            }

            return new Solution(positions);
        }

        // [x, y] -> GridPosition. Nothing is turned over here: cells in the file
        // already use the coordinates of the domain. "place" is only for the error text.
        private static GridPosition MapCell(int[] cell, string place)
        {
            if (cell == null || cell.Length != 2)
                throw new LevelFormatException($"{place}: expected exactly two coordinates [x, y].");

            return new GridPosition(cell[0], cell[1]);
        }

        // ---------- LevelData -> LevelDto ----------

        // MapGrid in the other direction: the top row (the biggest y) becomes the first row.
        private static int[][] CreateGridRows(GridData grid)
        {
            int[][] rows = new int[grid.Height][];

            for (int row = 0; row < grid.Height; row++)
            {
                int y = grid.Height - 1 - row;
                rows[row] = new int[grid.Width];

                for (int x = 0; x < grid.Width; x++)
                    rows[row][x] = grid.GetCell(new GridPosition(x, y)).RoomId;
            }

            return rows;
        }

        private static RoomDto CreateRoomDto(RoomInfo roomInfo)
        {
            return new RoomDto { Id = roomInfo.RoomId, NameKey = roomInfo.NameKey, Floor = roomInfo.FloorId };
        }

        // MapObject does not promise any order of its cells, so we sort them.
        // Then the same level always gives the same file, and git shows only real changes.
        private static ObjectDto CreateObjectDto(MapObject mapObject)
        {
            return new ObjectDto
            {
                Id = mapObject.Id,
                Type = mapObject.Type.Id,
                Cells = mapObject.Positions
                    .OrderBy(position => position.X)
                    .ThenBy(position => position.Y)
                    .Select(CreateCell)
                    .ToArray(),
                Look = mapObject.LookId
            };
        }

        private static CharacterDto CreateCharacterDto(CharacterData character)
        {
            return new CharacterDto
            {
                Id = character.Id,
                Role = character.Role,
                NameKey = character.NameKey,
                BiographyKey = character.BiographyKey,
                Portrait = character.PortraitId
            };
        }

        // CharacterIds are already sorted, so here the order is always the same too.
        private static List<SolutionCellDto> CreateSolutionDtos(Solution solution)
        {
            List<SolutionCellDto> result = new List<SolutionCellDto>(solution.CharacterIds.Count);

            foreach (int characterId in solution.CharacterIds)
            {
                solution.TryGetPosition(characterId, out GridPosition position);
                result.Add(new SolutionCellDto { CharacterId = characterId, Cell = CreateCell(position) });
            }

            return result;
        }

        private static int[] CreateCell(GridPosition position)
        {
            return new[] { position.X, position.Y };
        }
    }
}
