namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// A clue that names a type of object, for example "sat on the sofa"
    /// or "stood next to the stove".
    /// LevelValidator checks that the map has at least one object of this type,
    /// without knowing the exact class of the clue.
    /// It also checks that a clue about standing ON an object names a type
    /// a character can stand on.
    /// </summary>
    public interface IObjectTypeClue
    {
        // The Id of the object type (MapObjectType.Id), for example "sofa".
        string ObjectTypeId { get; }

        // Is the clue about standing (or sitting) ON the object, not next to it?
        // "Did not sit on the sofa" is true here too: the question is what the clue
        // talks about, not where the character is.
        // If true, the type must be one a character can stand on: "sat on the table" makes
        // no sense, but "stood next to the table" is fine (ClueOnBlockedObject).
        // It is a property here, not a list of classes in LevelValidator: a new clue
        // does not compile without an answer, so nobody can forget this rule.
        bool IsAboutStandingOn { get; }
    }
}
