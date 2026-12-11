namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// A clue that names one more character, for example "in one room with Boris".
    /// LevelValidator checks such clues without knowing their exact class:
    /// a new clue type with another character only needs this interface,
    /// and the validator rules work for it at once.
    /// </summary>
    public interface IOtherCharacterClue
    {
        int OtherCharacterId { get; }
    }
}
