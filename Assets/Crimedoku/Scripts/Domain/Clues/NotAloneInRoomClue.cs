using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character was not alone in the room", for example "talked with somebody all evening".
    /// The mirror of AloneInRoomClue: the same counting (RoomHeadcount), the opposite answers.
    /// The clue does not name a room: it is the room where the character stands.
    /// The victim counts as a person (decision 2026-12-11): with the victim is not alone.
    /// Characters are only added from the hand, nobody leaves a room:
    /// - somebody else is in the room -> Satisfied at once, even if the hand is not empty;
    /// - nobody else, but somebody is in the hand -> Unknown (they can still come);
    /// - nobody else and everybody is placed -> Violated.
    /// </summary>
    public sealed class NotAloneInRoomClue : Clue
    {
        // No own data: the character and the text key are enough.
        public NotAloneInRoomClue(int characterId, string textKey) : base(characterId, textKey)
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

            // Only a broken Solution can have these two cases (a mistake of the level designer).
            // Broken data never makes a clue true. The checks are also needed for safety:
            // GetCell throws outside the grid, and RoomHeadcount throws for room id 0.
            if (!level.Grid.IsInside(characterPosition))
                return ClueStatus.Violated;

            GridCell cell = level.Grid.GetCell(characterPosition);
            if (!cell.HasRoom)
                return ClueStatus.Violated;

            RoomHeadcount roomHeadcount = RoomHeadcount.Take(level, positions, cell.RoomId);

            // This check is first: one more person in the room is enough, and it is final.
            // Characters from the hand can only come in, nobody can leave,
            // so we do not need to wait for the hand.
            // We look for a different id, not for "Count > 1": so the code does not
            // depend on the character itself being in the list.
            foreach (int id in roomHeadcount.CharacterIds)
            {
                if (id != CharacterId)
                    return ClueStatus.Satisfied;
            }

            // Alone for now, but somebody from the hand can still come in and make the clue true.
            if (roomHeadcount.AnyoneInHand)
                return ClueStatus.Unknown;

            // Alone, and nobody is left to come: the clue is false for good.
            return ClueStatus.Violated;
        }
    }
}
