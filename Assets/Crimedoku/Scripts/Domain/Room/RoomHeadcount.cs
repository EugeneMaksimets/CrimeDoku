using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Room
{
    /// <summary>
    /// Who stands in one room now, and is anybody still in the hand.
    /// Many rules need this answer: the clues "alone in the room" / "not alone",
    /// later the rule of the victim's room and the search for the killer.
    /// So the counting lives here once, and the rules can not count differently.
    /// It only counts. What the numbers mean (Violated, Unknown...) is decided by
    /// the rule that calls it.
    /// The victim is counted like everybody else: the player sees the victim
    /// on the map as a person in the room.
    /// </summary>
    public sealed class RoomHeadcount
    {
        // Ids of the characters in the room, in the order of level.Characters,
        // so the result is always the same for the same positions.
        public IReadOnlyList<int> CharacterIds { get; }

        // True if at least one character is not on the map yet.
        // Rules need it to know if the answer is final: somebody from the hand
        // can still come into the room.
        public bool AnyoneInHand { get; }

        // Private: a headcount can only be made by Take, so it is always correct.
        private RoomHeadcount(List<int> characterIds, bool anyoneInHand)
        {
            // A read-only wrapper: nobody outside can cast it back to List and change it.
            CharacterIds = characterIds.AsReadOnly();
            AnyoneInHand = anyoneInHand;
        }

        // A room id that is not on the map gives an empty list, not an exception:
        // it is a mistake of the level designer, and LevelValidator reports it.
        // 0 (GridCell.NoRoom) and negative ids are a bug in the code, so they throw.
        public static RoomHeadcount Take(LevelData level, ICharacterPositions positions, int roomId)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (positions == null)
                throw new ArgumentNullException(nameof(positions));

            if (roomId <= 0)
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room id must be positive");

            List<int> characterIds = new List<int>();
            bool anyoneInHand = false;
            foreach (CharacterData character in level.Characters)
            {
                // In the hand: not in any room. We must "continue" here, because
                // characterPosition is then the default (0, 0), a real cell of the map.
                // The flag is only switched on, never back off: one character is enough.
                if (!positions.TryGetPosition(character.Id, out GridPosition characterPosition))
                {
                    anyoneInHand = true;
                    continue;
                }

                // Outside the grid: only a broken Solution can have it.
                // The character is placed (so not in the hand), but it is in no room.
                // We must check this before GetCell, because GetCell throws outside the grid.
                if (!level.Grid.IsInside(characterPosition))
                    continue;

                // A character on a Blocked cell (a table) is counted: the table is in the room.
                // A cell without a room has RoomId 0, and roomId is never 0, so it is not counted.
                if (level.Grid.GetCell(characterPosition).RoomId == roomId)
                    characterIds.Add(character.Id);
            }

            return new RoomHeadcount(characterIds, anyoneInHand);
        }
    }
}
