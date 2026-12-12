using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Tests.Domain.TestUtils
{
    /// <summary>
    /// A clue for tests: "the character stood exactly on this cell".
    /// No real clue says this, it is too strong for a puzzle. LevelBuilder gives it
    /// as the default clue to a suspect that has a cell in the solution, because it is:
    /// - true for the solution (rule 19 stays quiet);
    /// - leaves exactly one cell for its owner, so the level has a starting
    ///   character (rule 18 stays quiet);
    /// - not about rooms, objects or other characters, so no other clue rule sees it.
    /// Like real clues: Unknown when the owner is not placed, final answers otherwise.
    /// </summary>
    internal sealed class FakeAtCellClue : Clue
    {
        public GridPosition Cell { get; }

        public FakeAtCellClue(int characterId, string textKey, GridPosition cell)
            : base(characterId, textKey)
        {
            Cell = cell;
        }

        // Like a real clue: the data is the cell, the text key does not matter.
        protected override bool HasSameData(Clue other)
        {
            return Cell == ((FakeAtCellClue)other).Cell;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            if (!positions.TryGetPosition(CharacterId, out GridPosition position))
                return ClueStatus.Unknown;

            return position == Cell ? ClueStatus.Satisfied : ClueStatus.Violated;
        }
    }
}
