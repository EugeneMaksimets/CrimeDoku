namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// The answer to "is this clue true for these positions of characters?"
    /// There are three answers, not two: while the player (or the solver) is still
    /// placing characters, often we can not say yet.
    /// Violated and Satisfied are both final: we give them only when characters
    /// placed later from the hand can not change the answer.
    /// </summary>
    public enum ClueStatus
    {
        // Unknown is first on purpose: it has value 0, the default value of any enum.
        // If someone forgets to set the status, the game gets "we do not know yet".
        // That is safe. Getting Satisfied by mistake would be a real bug.
        // Unknown also means: the answer can still change when more characters
        // are placed (for example, the characters the clue needs are still in the hand).
        Unknown,

        // The clue is false, and it will stay false: characters placed later
        // can not make it true again. Only use Violated when this is sure.
        // The solver relies on it to stop checking a wrong placement early.
        Violated,

        // The clue is true, and it will stay true while characters are only added
        // from the hand. If a placed character moves, the positions are different,
        // so the clue must be evaluated again.
        Satisfied
    }
}
