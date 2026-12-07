using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;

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
    /// </summary>
    internal sealed class LevelBuilder
    {
        // Starts empty: every cell is Normal and has no room (default GridCell).
        private readonly GridCell[,] _cells;

        // Which cells a With... method has set. The background room does not change
        // these cells, even cells without a room.
        private readonly bool[,] _isSetByTest;

        // Id of the background room (see WithBackgroundRoom).
        // NoRoom means: no background room was set, so Build() does not fill anything.
        private int _backgroundRoomId = GridCell.NoRoom;

        // null means: WithCharacters was not called, Build() makes the default set.
        private CharacterData[] _characters;

        // Objects in the order of WithObject and WithBlockedCell calls.
        // Empty list = a level without objects.
        private readonly List<MapObject> _objects = new List<MapObject>();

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
                _cells[x, y] = new GridCell(GridCellType.Normal, roomId);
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
                _cells[x, y] = new GridCell(GridCellType.Normal, roomId);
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
            GridPosition[] objectPositions = new GridPosition[positions.Length];
            for (int i = 0; i < positions.Length; i++)
                objectPositions[i] = new GridPosition(positions[i].x, positions[i].y);

            _objects.Add(new MapObject(id, type, objectPositions));
            return this;
        }

        public LevelBuilder WithCharacters(params CharacterData[] characters)
        {
            _characters = characters;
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
                            _cells[x, y] = new GridCell(GridCellType.Normal, _backgroundRoomId);
                    }
                }
            }

            CharacterData[] characters = _characters ?? TestCharacters.CreateCast(_cells.GetLength(0));

            return new LevelData(new GridData(_cells), characters, _objects);
        }
    }
}
