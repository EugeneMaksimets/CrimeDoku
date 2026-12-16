namespace Crimedoku.Domain.Level
{
    /// <summary>
    /// How hard a level is. The author of the level sets it, not the player.
    /// The rules are the same for every difficulty. It only changes how much the game
    /// tells the player about wrong clues. Mistakes in rows, in columns and in the
    /// victim's room are always shown.
    /// </summary>
    public enum LevelDifficulty
    {
        // None is first on purpose: it has value 0, and 0 is the default value of any enum.
        // So if someone forgets to set the difficulty, we get None and can see the mistake,
        // and the level does not quietly become Easy.
        // A real level must never have this value - LevelData does not allow it.
        None,

        // Wrong clues are highlighted during the game.
        Easy,

        // Wrong clues are shown only after the player accuses somebody.
        Medium,

        // The game never shows which clues are wrong, only that something does not match.
        Hard
    }
}
