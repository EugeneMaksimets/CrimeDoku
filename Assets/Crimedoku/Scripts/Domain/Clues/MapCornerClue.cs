using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character stood in a corner of the map" (any of the four corners).
    /// It does not say which corner: "in the north-west corner" would be two clues,
    /// MapSideClue(North) + MapSideClue(West).
    /// Not the corner of a room: that is RoomCornerClue.
    /// The answer depends only on the cell of this character, so it is final.
    /// </summary>
    public sealed class MapCornerClue : Clue
    {
        // No own data: the character and the text key are enough.
        public MapCornerClue(int characterId, string textKey) : base(characterId, textKey)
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

            // A corner is on the top or bottom row AND on the first or last column.
            bool isOnNorthOrSouth =
                level.Grid.IsOnSide(characterPosition, Direction.North)
                || level.Grid.IsOnSide(characterPosition, Direction.South);

            bool isOnWestOrEast =
                level.Grid.IsOnSide(characterPosition, Direction.West)
                || level.Grid.IsOnSide(characterPosition, Direction.East);

            return isOnNorthOrSouth && isOnWestOrEast
                ? ClueStatus.Satisfied
                : ClueStatus.Violated;
        }
    }
}
