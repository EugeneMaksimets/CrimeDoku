using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Room;

namespace Crimedoku.Tests.Domain.TestUtils
{
    /// <summary>
    /// Helper for tests: makes a level in one short line instead of 20 lines of arrays.
    /// Example:
    ///     new LevelBuilder(5, 5).WithRoom(1, (0, 0), (0, 1)).Build();
    /// It only "paints" room ids into the grid. LevelData then creates the rooms
    /// from the grid, exactly like in the real game.
    /// Characters: if a test does not call WithCharacters, the level gets a correct set
    /// (as many characters as the grid width, one victim). So a test about rooms
    /// does not get errors about characters.
    /// Room names: if a test does not call WithRoomInfos, every room of the grid gets
    /// a name ("room.1", "room.2"...). So a test about rooms does not get errors about names.
    /// Solution: if a test does not call WithSolution, the solution is empty.
    /// Unlike characters and names, a correct solution can not be made automatically:
    /// many test levels are broken on purpose and have no correct solution at all.
    /// LevelValidator checks the solution only when the map has no blocking errors,
    /// so tests with such errors do not get errors about the solution.
    /// Clues: every suspect that has no clue from the test gets one default clue.
    /// If the suspect has a cell in the solution, it is a FakeAtCellClue "stood exactly
    /// on this cell": true for the solution (rule 19) and it leaves one cell, so the level
    /// has a starting character (rule 18). Otherwise it is a FakeClue that is always
    /// Satisfied. So a test about rooms does not get errors from rules 17, 18 and 19.
    /// If the test gave clues to every suspect, the first suspect with a cell in the
    /// solution gets one more FakeAtCellClue, so rule 18 still has a starting character.
    /// Both fake clues name no room, object or other character,
    /// so no other clue rule sees them. Default clues come after the test's clues,
    /// so the indexes of the test's clues do not change.
    /// The victim never gets a default clue (it can not own clues).
    /// Use WithoutDefaultClues to test the clue count rules themselves.
    /// Difficulty: if a test does not call WithDifficulty, the level is Easy.
    /// </summary>
    internal sealed class LevelBuilder
    {
        // Starts empty: every cell has no room (default GridCell). Objects are in _objects.
        private readonly GridCell[,] _cells;

        // Which cells a With... method has set. The background room does not change
        // these cells, even cells without a room.
        private readonly bool[,] _isSetByTest;

        // Id of the background room (see WithBackgroundRoom).
        // NoRoom means: no background room was set, so Build() does not fill anything.
        private int _backgroundRoomId = GridCell.NoRoom;

        // null means: WithCharacters was not called, Build() makes the default set.
        private CharacterData[] _characters;

        // null means: WithRoomInfos was not called, Build() gives every room a name.
        // An empty array means: the test wants a level without any room names.
        private RoomInfo[] _roomInfos;

        // Cell of each character in the solution, filled by WithSolution.
        // Empty = an empty solution (see the summary of the class).
        private readonly Dictionary<int, GridPosition> _solution = new Dictionary<int, GridPosition>();

        // Objects in the order of WithObject and WithBlockedCell calls.
        // Empty list = a level without objects.
        private readonly List<MapObject> _objects = new List<MapObject>();

        // false after WithoutDefaultClues: Build() then adds no default clues.
        private bool _addDefaultClues = true;

        // Clues in the order of WithClue calls. Empty list = a level without clues.
        private readonly List<Clue> _clues = new List<Clue>();

        // Easy by default: almost no test cares about the difficulty,
        // but LevelData does not accept None.
        private LevelDifficulty _difficulty = LevelDifficulty.Easy;

        // Ids for the tables from WithBlockedCell start from 1000,
        // so they never repeat the ids that a test gives in WithObject.
        private int _nextBlockedObjectId = 1000;

        public LevelBuilder(int width, int height)
        {
            _cells = new GridCell[width, height];
            _isSetByTest = new bool[width, height];
        }

        // Returns "this", so calls can be chained: .WithRoom(...).WithRoom(...).Build()
        public LevelBuilder WithRoom(int roomId, params (int x, int y)[] positions)
        {
            foreach ((int x, int y) in positions)
            {
                _cells[x, y] = new GridCell(roomId);
                _isSetByTest[x, y] = true;
            }

            return this;
        }

        // A room that takes every cell that no With... method has set.
        // Use it so a test level follows the rule "every cell must have a room",
        // and the test checks only its own case.
        // Cells are filled in Build(), not here, so the order of With... calls does not matter.
        public LevelBuilder WithBackgroundRoom(int roomId)
        {
            _backgroundRoomId = roomId;
            return this;
        }

        // Makes Blocked cells in the given room: puts a table on each cell.
        // Use GridCell.NoRoom to make a Blocked cell that has no room.
        // One table per cell, not one big table: the cells of one call can be far
        // from each other or in different rooms, and one object on them would break
        // the rules "an object is connected" and "an object is in one room".
        public LevelBuilder WithBlockedCell(int roomId, params (int x, int y)[] positions)
        {
            foreach ((int x, int y) in positions)
            {
                _cells[x, y] = new GridCell(roomId);
                _isSetByTest[x, y] = true;
                _objects.Add(new MapObject(
                    _nextBlockedObjectId++,
                    TestObjectTypes.Table,
                    new[] { new GridPosition(x, y) }));
            }

            return this;
        }

        // Puts an object (sofa, table...) on the given cells.
        // It does not change room ids: call WithRoom or WithBackgroundRoom for the rooms.
        public LevelBuilder WithObject(int id, MapObjectType type, params (int x, int y)[] positions)
        {
            return WithObject(id, type, null, positions);
        }

        // An object with a chosen look (MapObject.LookId), for tests of the pictures.
        public LevelBuilder WithObject(int id, MapObjectType type, string lookId, params (int x, int y)[] positions)
        {
            GridPosition[] objectPositions = new GridPosition[positions.Length];
            for (int i = 0; i < positions.Length; i++)
                objectPositions[i] = new GridPosition(positions[i].x, positions[i].y);

            _objects.Add(new MapObject(id, type, objectPositions, lookId));
            return this;
        }

        public LevelBuilder WithCharacters(params CharacterData[] characters)
        {
            _characters = characters;
            return this;
        }

        // Sets the room names. Calling it with no arguments, WithRoomInfos(),
        // gives an empty array (not null): a level where no room has a name.
        // Use it to test the validator rule "every room has a name".
        public LevelBuilder WithRoomInfos(params RoomInfo[] roomInfos)
        {
            _roomInfos = roomInfos;
            return this;
        }

        // Sets the solution: each entry is "character id, x, y".
        // Example: WithSolution((1, 0, 0), (2, 1, 2), (3, 2, 1)).
        // Like WithCharacters, a new call replaces the old solution, it does not add to it.
        // A repeated character id throws: Solution can not keep two cells for one character,
        // so such a test is a mistake in the test itself.
        public LevelBuilder WithSolution(params (int characterId, int x, int y)[] entries)
        {
            _solution.Clear();

            foreach ((int characterId, int x, int y) in entries)
                _solution.Add(characterId, new GridPosition(x, y));

            return this;
        }

        // Adds one clue, like WithObject adds one object (it does not replace the old ones),
        // so a test can write .WithClue(a).WithClue(b).
        public LevelBuilder WithClue(Clue clue)
        {
            _clues.Add(clue);
            return this;
        }

        // Turns off the default clues (see the summary of the class).
        // Then the level has only the clues of WithClue calls, maybe none at all.
        public LevelBuilder WithoutDefaultClues()
        {
            _addDefaultClues = false;
            return this;
        }

        public LevelBuilder WithDifficulty(LevelDifficulty difficulty)
        {
            _difficulty = difficulty;
            return this;
        }

        public LevelData Build()
        {
            if (_backgroundRoomId != GridCell.NoRoom)
            {
                for (int x = 0; x < _cells.GetLength(0); x++)
                {
                    for (int y = 0; y < _cells.GetLength(1); y++)
                    {
                        if (!_isSetByTest[x, y])
                            _cells[x, y] = new GridCell(_backgroundRoomId);
                    }
                }
            }

            CharacterData[] characters = _characters ?? TestCharacters.CreateCast(_cells.GetLength(0));

            // After the background room is painted: it needs a name too.
            RoomInfo[] roomInfos = _roomInfos ?? CreateDefaultRoomInfos();

            List<Clue> clues = _addDefaultClues ? AddDefaultClues(characters) : _clues;

            return new LevelData(
                new GridData(_cells),
                characters,
                _objects,
                roomInfos,
                clues,
                new Solution(_solution),
                _difficulty);
        }

        // The test's clues, then one default clue for every suspect
        // that has no clue yet (see the summary of the class).
        // A new list: Build() can be called twice, and _clues must not grow.
        private List<Clue> AddDefaultClues(CharacterData[] characters)
        {
            List<Clue> clues = new List<Clue>(_clues);

            // Ids that already have a clue. The victim's ids are here from the start:
            // in a broken level a suspect can have the victim's id (DuplicateCharacterId),
            // and a default clue would then give a second, confusing error (VictimHasClue).
            HashSet<int> skippedIds = new HashSet<int>(_clues.Select(clue => clue.CharacterId));
            foreach (CharacterData character in characters)
            {
                if (character.Role == CharacterRole.Victim)
                    skippedIds.Add(character.Id);
            }

            foreach (CharacterData character in characters)
            {
                // Add returns false for an id that is already in the set,
                // so two suspects with one id (a broken level) get one clue, not two.
                if (character.Role != CharacterRole.Suspect || !skippedIds.Add(character.Id))
                    continue;

                // With a cell in the solution: "stood exactly here". It is true for
                // the solution and leaves one cell, so rules 18 and 19 stay quiet.
                // Without a cell (an empty or broken solution): an always-true FakeClue,
                // because there is no cell to name.
                if (_solution.TryGetValue(character.Id, out GridPosition cell))
                    clues.Add(new FakeAtCellClue(character.Id, cell));
                else
                    clues.Add(new FakeClue(character.Id, "clue.default"));
            }

            AddStartingClueIfNeeded(characters, clues);
            return clues;
        }

        // Rule 18: a level needs a starting character (its clues leave exactly one cell).
        // Tests often give clues to every suspect ("in the kitchen", "next to the sofa"),
        // and such clues leave many cells. Then the first suspect with a cell in the
        // solution gets one more clue, FakeAtCellClue, and becomes the starting character.
        // It comes after all other clues, so the test's clue indexes do not change.
        // A suspect that already has the maximum of clues is skipped (rule 29).
        // With an empty solution no cell is known, and nothing is added.
        private void AddStartingClueIfNeeded(CharacterData[] characters, List<Clue> clues)
        {
            // A default FakeAtCellClue already makes a starting character.
            if (clues.Any(clue => clue is FakeAtCellClue))
                return;

            HashSet<int> victimIds = new HashSet<int>(characters
                .Where(character => character.Role == CharacterRole.Victim)
                .Select(character => character.Id));

            foreach (CharacterData character in characters)
            {
                if (character.Role != CharacterRole.Suspect || victimIds.Contains(character.Id))
                    continue;

                if (!_solution.TryGetValue(character.Id, out GridPosition cell))
                    continue;

                int clueCount = clues.Count(clue => clue.CharacterId == character.Id);
                if (clueCount >= LevelValidator.MaxCluesPerSuspect)
                    continue;

                clues.Add(new FakeAtCellClue(character.Id, cell));
                return;
            }
        }

        // One name for every room id in the grid: "room.1", "room.2"...
        // NoRoom is skipped: "no room" has no name, and RoomInfo does not accept id 0.
        // Sorted by id, so the list is always the same (like LevelData.Rooms).
        private RoomInfo[] CreateDefaultRoomInfos()
        {
            HashSet<int> roomIds = new HashSet<int>();

            foreach (GridCell cell in _cells)
            {
                if (cell.HasRoom)
                    roomIds.Add(cell.RoomId);
            }

            return roomIds
                .OrderBy(roomId => roomId)
                .Select(roomId => new RoomInfo(roomId, "room." + roomId))
                .ToArray();
        }
    }
}
