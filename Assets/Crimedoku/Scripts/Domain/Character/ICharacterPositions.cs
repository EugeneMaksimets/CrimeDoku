using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Character
{
    /// <summary>
    /// Answers one question: "where does this character stand?"
    /// Several places in the game have their own placement of characters:
    /// Solution (the level designer's answer), PlacementState (the player's moves)
    /// and later the solver. Code that only needs to read positions, like clues,
    /// takes this interface, so the same code works with all of them.
    /// </summary>
    public interface ICharacterPositions
    {
        // Returns false if the character is not on the grid. For Solution it means
        // "not in the solution", for PlacementState it means "in the hand".
        // A reader like a clue does not need to know which one it is.
        // It never throws, even for an unknown id.
        bool TryGetPosition(int characterId, out GridPosition position);
    }
}
