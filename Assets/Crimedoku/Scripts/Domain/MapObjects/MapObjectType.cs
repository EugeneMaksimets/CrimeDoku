using System;

namespace Crimedoku.Domain.MapObjects
{
    /// <summary>
    /// A kind of object on the map: sofa, table, rug...
    /// It is not one concrete sofa - it is "what every sofa is like".
    /// All objects of the same type share these values (see MapObject).
    /// </summary>
    public sealed class MapObjectType
    {
        // For example "sofa". It is also the localization key of the name,
        // like BiographyKey of a character: the domain does not know about languages.
        public string Id { get; }

        // Can a character stand (or sit) on this object?
        // false = the cell is Blocked: a character can not stand on a table.
        // This belongs to the type, not to one object: every table is Blocked.
        public bool CanStandOn { get; }

        public MapObjectType(string id, bool canStandOn)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Object type id cannot be empty", nameof(id));

            Id = id;
            CanStandOn = canStandOn;
        }
    }
}
