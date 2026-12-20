namespace Crimedoku.Tests.Infrastructure
{
    /// <summary>
    /// Level files for tests, as C# strings.
    /// </summary>
    internal static class TestLevelJson
    {
        // A small correct level. Newtonsoft also accepts single quotes,
        // and they are easier to read inside a C# string.
        //     y=2   1    1   [3]      3 is on the sofa
        //     y=1  [2]   1    1
        //     y=0   2   [1]   1
        //          x=0  x=1  x=2
        // Room 2 (the kitchen): the victim 1 and the killer 2.
        // It follows all the game rules, and the clues allow only this one solution.
        // The starting character is 3: on the sofa and in a corner of the map = one cell.
        public const string Valid = @"{
            'version': 1,
            'difficulty': 'Medium',
            'grid': [
                [1, 1, 1],
                [2, 1, 1],
                [2, 2, 1]
            ],
            'rooms': [
                { 'id': 1, 'nameKey': 'room.hall', 'floor': 'dark_brown_oak' },
                { 'id': 2, 'nameKey': 'room.kitchen' }
            ],
            'objects': [
                { 'id': 5, 'type': 'sofa', 'cells': [[2, 2], [1, 2]] }
            ],
            'characters': [
                { 'id': 1, 'role': 'Victim', 'nameKey': 'name.victor', 'biographyKey': 'bio.victor', 'portrait': 'master' },
                { 'id': 2, 'role': 'Suspect', 'nameKey': 'name.anna', 'biographyKey': 'bio.anna', 'portrait': 'maid' },
                { 'id': 3, 'role': 'Suspect', 'nameKey': 'name.boris', 'biographyKey': 'bio.boris', 'portrait': 'gardener' }
            ],
            'clues': [
                { 'type': 'inRoom', 'characterId': 2, 'roomId': 2 },
                { 'type': 'directionFromCharacter', 'characterId': 2, 'otherCharacterId': 3, 'direction': 'South' },
                { 'type': 'onObject', 'characterId': 3, 'objectType': 'sofa' },
                { 'type': 'aloneInRoom', 'characterId': 3 },
                { 'type': 'mapCorner', 'characterId': 3 },
                { 'type': 'mapSide', 'characterId': 2, 'direction': 'West' }
            ],
            'solution': [
                { 'characterId': 1, 'cell': [1, 0] },
                { 'characterId': 2, 'cell': [0, 1] },
                { 'characterId': 3, 'cell': [2, 2] }
            ]
        }";
    }
}
