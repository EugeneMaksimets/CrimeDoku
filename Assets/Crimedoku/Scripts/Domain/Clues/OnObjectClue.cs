using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character was on an object of type T", for example "sat on the sofa".
    /// Any object of this type counts, in any room, and any cell of it
    /// (a sofa can take two cells). The player sees only the type on the map,
    /// not which sofa it is, so a clue about one exact sofa would hide information.
    /// </summary>
    public sealed class OnObjectClue : Clue, IObjectTypeClue
    {
        // The Id of the object type, for example "sofa" (MapObjectType.Id).
        // A string, not the MapObjectType object: MapObjectType has no Equals, so "=="
        // on two objects only asks "is it the same object in memory?". A level loaded
        // from a file or made by the generator can have its own "sofa" object,
        // and then "==" would say "not a sofa". Comparing the Ids does not have this problem.
        // A string is also simple data, easy to save in a level file (like RoomId in InRoomClue).
        public string ObjectTypeId { get; }

        // "Sat on the sofa": the type must be one a character can stand on.
        public bool IsAboutStandingOn => true;

        // We do not check that the map has objects of this type, or that a character
        // can stand on this type: a clue does not know the level.
        // LevelValidator reports such mistakes of the level designer.
        public OnObjectClue(int characterId, string objectTypeId) : base(characterId)
        {
            if (string.IsNullOrWhiteSpace(objectTypeId))
                throw new ArgumentException("Object type id cannot be empty", nameof(objectTypeId));

            ObjectTypeId = objectTypeId;
        }

        // Ordinal ==, like the type check in EvaluateCore: "sofa" and "Sofa" are different types.
        protected override bool HasSameData(Clue other)
        {
            return ObjectTypeId == ((OnObjectClue)other).ObjectTypeId;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            // Not on the grid yet (in the hand, or not in the solution): we can not say.
            if (!positions.TryGetPosition(CharacterId, out GridPosition characterPosition))
                return ClueStatus.Unknown;

            // Only a Solution can have a cell outside the grid (a mistake of the level designer).
            // TryGetObjectAt would not throw there - it just finds no object - so this check
            // is not needed for safety. We keep it to say clearly "outside the grid there is
            // no object", the same way InRoomClue does. LevelValidator reports the cell itself.
            if (!level.Grid.IsInside(characterPosition))
                return ClueStatus.Violated;

            // We ask only about the character's own cell, not about all objects of the map.
            // No object on the cell: the character is not on any object.
            if (!level.TryGetObjectAt(characterPosition, out MapObject mapObject))
                return ClueStatus.Violated;

            // Compare the Ids, not the type objects (see ObjectTypeId).
            // Every Violated here is sure: the cell of this character is already known,
            // and characters placed later can not change what object is on it.
            if (mapObject.Type.Id != ObjectTypeId)
                return ClueStatus.Violated;

            return ClueStatus.Satisfied;
        }
    }
}
