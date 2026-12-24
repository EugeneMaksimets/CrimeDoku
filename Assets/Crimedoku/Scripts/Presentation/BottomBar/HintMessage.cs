using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Hints;
using Crimedoku.Domain.Level;
using Crimedoku.Presentation.Hand;

namespace Crimedoku.Presentation.BottomBar
{
    /// <summary>
    /// Turns a Hint from HintFinder into a text for the player.
    /// A Hint has only ids and cells; here the id becomes the name of the character.
    /// It does NOT look for the hint: that is HintFinder's job.
    /// It lives outside LevelSceneBootstrapper, so it can be tested without a scene.
    /// </summary>
    public static class HintMessage
    {
        // Formats, not "name + words": in other languages the name can stand in another
        // place of the sentence. Later these texts go to the translations.
        private const string WrongPlaceFormat = "{0} is in the wrong place. Move them to the highlighted cell.";
        private const string PlaceFromHandFormat = "Place {0} on the highlighted cell.";
        private const string AllCorrectText = "All correct";

        public static string ToTemporaryText(LevelData level, Hint hint)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (hint == null)
                throw new ArgumentNullException(nameof(hint));

            // None has no character (its id is 0), so it is answered before the name is looked for.
            if (hint.Kind == HintKind.None)
                return AllCorrectText;

            // HintFinder takes ids only from this level, so a missing one is a bug.
            if (!level.TryGetCharacter(hint.CharacterId, out CharacterData character))
                throw new InvalidOperationException($"Character {hint.CharacterId} is not in the level.");

            // The same name as on the hand card, so the hint and the hand always agree.
            string name = CharacterNames.ToTemporaryText(character.NameKey);

            // A new HintKind without a text here is a bug, so we throw and do not show an empty text.
            return hint.Kind switch
            {
                HintKind.WrongPlace => string.Format(WrongPlaceFormat, name),
                HintKind.PlaceFromHand => string.Format(PlaceFromHandFormat, name),
                _ => throw new ArgumentOutOfRangeException(nameof(hint), hint.Kind, "Unknown hint kind.")
            };
        }
    }
}
