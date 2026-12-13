using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Checking
{
    /// <summary>
    /// Answers one question: who does the "Accuse" button offer now?
    /// The killer is the only character who is alone with the victim in a room.
    /// The player does not choose the killer: the button offers this character,
    /// and if there is nobody (or more than one), the button is not active.
    /// It does NOT check rows, columns and clues: "who do we accuse" and
    /// "is the player right" are different questions. After "Accuse" the game
    /// asks SolutionChecker.IsSolved, and a wrong accusation costs a star.
    /// It takes ICharacterPositions, so it works with PlacementState (the player),
    /// Solution (tests) and later the solver.
    /// </summary>
    public static class PuzzleResolver
    {
        // "Try" pattern, like Dictionary.TryGetValue: returns true and the killer's id
        // only if everybody is on the map and the victim's room has exactly
        // LevelValidator.VictimRoomCharacterCount people (the victim and one more).
        // A broken level (no victim, the victim on a cell without a room or outside
        // the grid) is a mistake of the level designer: LevelValidator reports it,
        // so here it gives false, not an exception. Null arguments are a bug, so they throw.
        public static bool TryGetKiller(LevelData level, ICharacterPositions positions, out int killerId)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (positions == null)
                throw new ArgumentNullException(nameof(positions));

            // Set once here, because C# needs a value on every "return false".
            // 0 is not a "no killer" id: use killerId only when the method returns true.
            killerId = default;

            if (!level.TryGetVictim(out CharacterData victim))
                return false;

            // The victim is in the hand: not everybody is on the map.
            if (!positions.TryGetPosition(victim.Id, out GridPosition victimPosition))
                return false;

            // Only a broken Solution can have it. We must check it before GetCell,
            // because GetCell throws outside the grid.
            if (!level.Grid.IsInside(victimPosition))
                return false;

            // A broken level: the victim is in no room, so it can not be
            // "alone with the killer in a room". We must check it before
            // RoomHeadcount.Take, because Take throws for NoRoom.
            GridCell victimCell = level.Grid.GetCell(victimPosition);
            if (!victimCell.HasRoom)
                return false;

            // The counting lives in RoomHeadcount, one place for all rules,
            // so the button and SolutionChecker count people in the same way.
            RoomHeadcount headcount = RoomHeadcount.Take(level, positions, victimCell.RoomId);

            // The button is active only when the hand is empty: somebody from the hand
            // can still come into the victim's room and change the answer.
            if (headcount.AnyoneInHand)
                return false;

            // The victim alone, or 3 and more: nobody is "alone with the victim".
            if (headcount.CharacterIds.Count != LevelValidator.VictimRoomCharacterCount)
                return false;

            // Exactly two people in the room: one is the victim, the other is the killer.
            foreach (int characterId in headcount.CharacterIds)
            {
                if (characterId != victim.Id)
                {
                    killerId = characterId;
                    return true;
                }
            }

            // We never get here: the room has two different ids and only one is the victim.
            // But the compiler does not know it, so we need a return.
            return false;
        }
    }
}
