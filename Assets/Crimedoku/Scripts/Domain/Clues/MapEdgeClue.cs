using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character was at the edge of the map": in any outer row or column.
    /// Corners count too: a corner is on two edges at once.
    /// It does not say which edge: for one exact side use MapSideClue.
    /// The answer depends only on the cell of this character, so it is final.
    /// </summary>
    public sealed class MapEdgeClue : Clue
    {
        // No own data: the character and the text key are enough.
        public MapEdgeClue(int characterId, string textKey) : base(characterId, textKey)
        {
        }

        // No own data: the same class and the same owner already mean the same clue.
        protected override bool HasSameData(Clue other)
        {
            return true;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            // Not on the grid yet (in the hand, or not in the solution): we can not say.
            if (!positions.TryGetPosition(CharacterId, out GridPosition characterPosition))
                return ClueStatus.Unknown;

            // Only a broken Solution can have a cell outside the grid. Broken data never
            // makes a clue true, and IsOnSide throws outside the grid, so this check is first.
            // There is no "cell has no room" check on purpose: this clue is about
            // coordinates, not rooms.
            if (!level.Grid.IsInside(characterPosition))
                return ClueStatus.Violated;

            // On any side is enough.
            foreach (Direction side in Directions.All)
            {
                if (level.Grid.IsOnSide(characterPosition, side))
                    return ClueStatus.Satisfied;
            }

            return ClueStatus.Violated;
        }
    }
}
