namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// A clue that names a type of object, for example "sat on the sofa"
    /// or "stood next to the stove".
    /// LevelValidator checks that the map has at least one object of this type,
    /// without knowing the exact class of the clue.
    /// </summary>
    public interface IObjectTypeClue
    {
        // The Id of the object type (MapObjectType.Id), for example "sofa".
        string ObjectTypeId { get; }
    }
}
