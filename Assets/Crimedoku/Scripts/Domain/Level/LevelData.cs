using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Level
{
    /// <summary>
    /// A level: the grid, the rooms on it, the room names, the objects (furniture)
    /// the characters who must stand on it and the correct answer (Solution).
    /// The grid is the only source of truth. A room is simply "all cells with
    /// the same RoomId", so LevelData builds the rooms from the grid itself.
    /// Because of this, the grid and the rooms can never disagree with each other.
    /// Room names (RoomInfo) are stored separately from RoomData: RoomData is built
    /// from the grid and knows only cells, the names come from the level data.
    /// The Solution is the cell of every character, made by the level designer.
    /// It is not where the player has put the characters - that is PlacementState.
    /// The difficulty is part of the level: the author sets it, not the player.
    /// LevelData does not check game rules (for example, "N characters for an N x N grid"
    /// or "one character in each row of the solution") - that is the job of LevelValidator.
    /// </summary>
    public sealed class LevelData
    {
        // The same RoomData objects as in Rooms, but here we can find a room by id fast.
        private readonly Dictionary<int, RoomData> _roomsById;

        // The same MapObject objects as in Objects, but here we can find the object on a cell fast.
        private readonly Dictionary<GridPosition, MapObject> _objectsByPosition;

        // The same RoomInfo objects as in RoomInfos, but here we can find a name by room id fast.
        private readonly Dictionary<int, RoomInfo> _roomInfosById;

        public GridData Grid { get; }

        /// <summary>Rooms sorted by RoomId.</summary>
        public IReadOnlyList<RoomData> Rooms { get; }

        /// <summary>Characters in the same order as they were given.</summary>
        public IReadOnlyList<CharacterData> Characters { get; }

        /// <summary>Objects on the map (sofa, table...) in the same order as they were given.</summary>
        public IReadOnlyList<MapObject> Objects { get; }

        /// <summary>Room names in the same order as they were given.</summary>
        public IReadOnlyList<RoomInfo> RoomInfos { get; }

        /// <summary>Clues of all characters in the same order as they were given.</summary>
        // One list for the whole level, not a list inside each CharacterData:
        // the generator adds and removes clues here without making new characters,
        // and LevelValidator can check all clues in one place.
        // To show the clues of one character, filter by Clue.CharacterId.
        public IReadOnlyList<Clue> Clues { get; }

        /// <summary>The correct answer of the level: the cell of every character.</summary>
        public Solution Solution { get; }

        /// <summary>How hard the level is. It never changes the rules, only the help from the game.</summary>
        public LevelDifficulty Difficulty { get; }

        // A wrong number of characters, a wrong number of victims or a repeated id
        // is a mistake of the level designer, so LevelValidator reports it.
        // Bad objects (outside the grid, on top of each other...) are reported by LevelValidator too.
        // Same for room names: a room without a name or two names for one room.
        // Same for the solution: a character without a cell, two characters in one row...
        // Same for clues: a clue about an unknown character, a clue of the victim,
        // a room or an object type that is not on the map - LevelValidator will report them.
        // A null list, a null item or a null solution is a bug in the code, so we throw here.
        // The same for the difficulty: None means that somebody forgot to set it.
        public LevelData(
            GridData grid,
            IReadOnlyList<CharacterData> characters,
            IReadOnlyList<MapObject> objects,
            IReadOnlyList<RoomInfo> roomInfos,
            IReadOnlyList<Clue> clues,
            Solution solution,
            LevelDifficulty difficulty)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            if (characters == null)
                throw new ArgumentNullException(nameof(characters));

            if (characters.Any(character => character == null))
                throw new ArgumentException("Characters cannot contain null elements.", nameof(characters));

            if (objects == null)
                throw new ArgumentNullException(nameof(objects));

            if (objects.Any(mapObject => mapObject == null))
                throw new ArgumentException("Map objects cannot contain null elements.", nameof(objects));

            if (roomInfos == null)
                throw new ArgumentNullException(nameof(roomInfos));

            if (roomInfos.Any(roomInfo => roomInfo == null))
                throw new ArgumentException("Room infos cannot contain null elements.", nameof(roomInfos));

            if (clues == null)
                throw new ArgumentNullException(nameof(clues));

            if (clues.Any(clue => clue == null))
                throw new ArgumentException("Clues cannot contain null elements.", nameof(clues));

            if (solution == null)
                throw new ArgumentNullException(nameof(solution));

            if (difficulty == LevelDifficulty.None || !Enum.IsDefined(typeof(LevelDifficulty), difficulty))
                throw new ArgumentOutOfRangeException(nameof(difficulty), "Level must have a real difficulty");

            Grid = grid;

            // We copy the list, like GridData copies its cells: if the caller changes
            // their list later, our level must not change.
            Characters = Array.AsReadOnly(characters.ToArray());

            Objects = Array.AsReadOnly(objects.ToArray());
            _objectsByPosition = BuildObjectsByPosition(Objects);

            RoomData[] rooms = BuildRooms(grid);
            Rooms = Array.AsReadOnly(rooms);
            _roomsById = rooms.ToDictionary(room => room.RoomId);

            RoomInfos = Array.AsReadOnly(roomInfos.ToArray());
            _roomInfosById = BuildRoomInfosById(RoomInfos);

            // We copy the list, but not the clues in it: a Clue can not be changed
            // after it is created (like Solution below).
            Clues = Array.AsReadOnly(clues.ToArray());

            // No copy here, unlike the lists above: Solution can not be changed
            // after it is created, so nobody can change our level through it.
            Solution = solution;

            Difficulty = difficulty;
        }

        // "Try" pattern: if the room exists, returns true and puts it into "room".
        // If not, returns false and "room" is null. It never throws an exception.
        // Usage: if (level.TryGetRoom(id, out RoomData room)) { ... }
        public bool TryGetRoom(int roomId, out RoomData room)
        {
            return _roomsById.TryGetValue(roomId, out room);
        }

        // "Try" pattern, like TryGetRoom: returns false and null if the level has no victim.
        // A level without a victim or with two victims is a mistake of the level designer
        // (LevelValidator reports WrongVictimCount). We do not throw here: with two victims
        // the first one in Characters wins, so the answer is always the same.
        // Every rule that needs the victim uses this method, so the rules never disagree.
        public bool TryGetVictim(out CharacterData victim)
        {
            foreach (CharacterData character in Characters)
            {
                if (character.Role == CharacterRole.Victim)
                {
                    victim = character;
                    return true;
                }
            }

            victim = null;
            return false;
        }

        // "Try" pattern, like TryGetRoom: returns false and null if no character has this id.
        // A loop, not a dictionary: two characters with the same id are a mistake of the
        // level designer (LevelValidator reports it), and a dictionary would throw in the
        // constructor. Here the first one in Characters wins, like in TryGetVictim.
        public bool TryGetCharacter(int characterId, out CharacterData character)
        {
            foreach (CharacterData currentCharacter in Characters)
            {
                if (currentCharacter.Id == characterId)
                {
                    character = currentCharacter;
                    return true;
                }
            }

            character = null;
            return false;
        }

        // "Try" pattern, like TryGetRoom: returns false and null if no object stands on the cell.
        // It does not check the grid bounds: outside the grid there is simply no object.
        public bool TryGetObjectAt(GridPosition position, out MapObject mapObject)
        {
            return _objectsByPosition.TryGetValue(position, out mapObject);
        }

        // "Try" pattern, like TryGetRoom: returns false and null if the room has no name.
        // LevelData does not check that every room has a name - LevelValidator does.
        public bool TryGetRoomInfo(int roomId, out RoomInfo roomInfo)
        {
            return _roomInfosById.TryGetValue(roomId, out roomInfo);
        }

        // A cell is Blocked if an object stands on it and nobody can stand on this type
        // of object (a table, not a sofa). Blocked is not stored anywhere - we calculate it
        // from the objects, so it can never disagree with them (one source of truth).
        // It does not check the grid bounds: the caller checks GridData.IsInside first.
        public bool IsBlocked(GridPosition position)
        {
            return TryGetObjectAt(position, out MapObject mapObject) && !mapObject.Type.CanStandOn;
        }

        // Goes through every cell once and groups cell positions by RoomId.
        // Example: cells with RoomId 1, 1, 2 -> room 1 with two cells, room 2 with one cell.
        // It does NOT check game rules (for example, that a room is connected) -
        // that is the job of LevelValidator.
        private static RoomData[] BuildRooms(GridData grid)
        {
            Dictionary<int, List<GridPosition>> positionsByRoomId = new Dictionary<int, List<GridPosition>>();

            for (int x = 0; x < grid.Width; x++)
            {
                for (int y = 0; y < grid.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);
                    GridCell cell = grid.GetCell(position);

                    if (!cell.HasRoom)
                        continue;

                    // Take the list for this room, or create it if this is the first cell of the room.
                    if (!positionsByRoomId.TryGetValue(cell.RoomId, out List<GridPosition> positions))
                    {
                        positions = new List<GridPosition>();
                        positionsByRoomId.Add(cell.RoomId, positions);
                    }

                    positions.Add(position);
                }
            }

            // Dictionary does not keep any order, so we sort rooms by id.
            // Then Rooms is always in the same order: good for tests, UI and saves.
            return positionsByRoomId
                .OrderBy(pair => pair.Key)
                .Select(pair => new RoomData(pair.Key, pair.Value))
                .ToArray();
        }

        // Builds "cell -> object" from the list of objects.
        // Two objects on the same cell are a mistake of the level designer, LevelValidator
        // reports it. Here we do not throw: the first object in the list keeps the cell,
        // the next one is skipped on this cell. So a bad level can still be loaded and checked.
        private static Dictionary<GridPosition, MapObject> BuildObjectsByPosition(IReadOnlyList<MapObject> objects)
        {
            Dictionary<GridPosition, MapObject> objectsByPosition = new Dictionary<GridPosition, MapObject>();

            foreach (MapObject mapObject in objects)
            {
                foreach (GridPosition position in mapObject.Positions)
                {
                    // TryAdd does nothing (and does not throw) if the cell already has an object.
                    objectsByPosition.TryAdd(position, mapObject);
                }
            }

            return objectsByPosition;
        }

        // Builds "room id -> name".
        // We do not use ToDictionary here (like for rooms): it throws on a repeated key.
        // Two names for one room are a mistake of the level designer, LevelValidator
        // reports it. Here the first name wins, so a bad level can still be loaded and checked.
        // For rooms ToDictionary is safe: rooms are built from the grid, their ids never repeat.
        private static Dictionary<int, RoomInfo> BuildRoomInfosById(IReadOnlyList<RoomInfo> roomInfos)
        {
            Dictionary<int, RoomInfo> roomInfosById = new Dictionary<int, RoomInfo>();

            foreach (RoomInfo roomInfo in roomInfos)
            {
                // TryAdd does nothing (and does not throw) if this room id already has a name.
                roomInfosById.TryAdd(roomInfo.RoomId, roomInfo);
            }

            return roomInfosById;
        }
    }
}
