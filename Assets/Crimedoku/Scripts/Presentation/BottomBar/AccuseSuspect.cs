using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Checking;
using Crimedoku.Domain.Level;
using Crimedoku.Presentation.Hand;

namespace Crimedoku.Presentation.BottomBar
{
    /// <summary>
    /// Says whose name the "Accuse" button shows now.
    /// PuzzleResolver finds the killer's id, here it becomes a name for the button.
    /// It does NOT check if the player is right: that is SolutionChecker's job
    /// after the button is pressed.
    /// It lives outside LevelSceneBootstrapper, so it can be tested without a scene.
    /// </summary>
    public static class AccuseSuspect
    {
        // "Try" pattern: returns true and the name only if PuzzleResolver finds one killer.
        public static bool TryGetName(LevelData level, ICharacterPositions positions, out string name)
        {
            name = null;

            if (!PuzzleResolver.TryGetKiller(level, positions, out int killerId))
                return false;

            // PuzzleResolver takes ids only from this level, so a missing one is a bug.
            if (!level.TryGetCharacter(killerId, out CharacterData killer))
                throw new InvalidOperationException($"Character {killerId} is not in the level.");

            // The same name as on the hand card, so the button and the hand always agree.
            name = CharacterNames.ToTemporaryText(killer.NameKey);
            return true;
        }
    }
}
