namespace Crimedoku.Domain.Character
{
    /// <summary>
    /// What a character is in the story of the level.
    /// </summary>
    public enum CharacterRole
    {
        // None is first on purpose: it has value 0, and 0 is the default value of any enum.
        // So if someone forgets to set the role, we get None and can see the mistake.
        // A real character must never have this role - CharacterData does not allow it.
        None,

        // Can be the killer. The killer is the suspect who is alone with the victim.
        Suspect,

        Victim
    }
}
