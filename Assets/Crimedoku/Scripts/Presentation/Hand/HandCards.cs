using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Presentation.Hand
{
    /// <summary>
    /// Decides how every card of the hand looks: one card for every character of the level,
    /// in the order of the level, and never removed. A character on the map keeps its card
    /// (pale), so the player always finds a person in the same place of the hand.
    /// It does not use Unity objects, only data, so we can test it without a scene.
    /// </summary>
    public static class HandCards
    {
        // selectedId: the selected character, or null if nobody is selected.
        public static IReadOnlyList<HandCardLook> Calculate(
            IReadOnlyList<CharacterData> characters,
            ICharacterPositions positions,
            int? selectedId)
        {
            if (characters == null)
                throw new ArgumentNullException(nameof(characters));

            if (positions == null)
                throw new ArgumentNullException(nameof(positions));

            List<HandCardLook> looks = new List<HandCardLook>(characters.Count);

            foreach (CharacterData character in characters)
            {
                looks.Add(new HandCardLook(
                    character.Id,
                    character.Role == CharacterRole.Victim,
                    positions.TryGetPosition(character.Id, out GridPosition _),
                    character.Id == selectedId));
            }

            return looks;
        }
    }
}
