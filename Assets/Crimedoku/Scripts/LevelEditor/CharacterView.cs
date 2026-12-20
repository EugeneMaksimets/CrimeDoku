using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Level;
using Crimedoku.Infrastructure.Levels;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The panel of the chosen character: the role, the names and all its clues.
    /// </summary>
    public sealed class CharacterView : VisualElement
    {
        private readonly int _characterId;
        private readonly Label _possibleCells;

        public CharacterView(LevelDto level, CharacterDto character, ILevelChanger changer)
        {
            _characterId = character.Id;

            Add(EditorControls.CreateHeader($"Character {character.Id}"));
            Add(EditorControls.CreateHelp(
                "Click the map to set the correct cell of this character. Click the same cell again to clear it. "
                + "A cross: somebody is already in this row or column, or nobody can stand on the object."));

            Add(EditorControls.CreatePopup(
                "Role",
                new[] { CharacterRole.Suspect, CharacterRole.Victim },
                character.Role,
                role => role.ToString(),
                role => changer.Change(() => character.Role = role)));

            Add(EditorControls.CreateText(
                "Name key",
                character.NameKey,
                nameKey => changer.ChangeText(() => character.NameKey = nameKey)));

            Add(EditorControls.CreateText(
                "Biography key",
                character.BiographyKey,
                biographyKey => changer.ChangeText(() => character.BiographyKey = biographyKey)));

            Add(new Button(() => changer.Change(() => LevelCharacters.Remove(level, character.Id)))
            {
                text = "Delete the character and its clues"
            });

            _possibleCells = EditorControls.CreateHelp(string.Empty);
            AddClues(level, character, changer);
        }

        // The number changes after every change of the map, so it is not made in the constructor.
        public void ShowPossibleCells(LevelCheck check)
        {
            int? count = check.CountPossibleCells(_characterId);

            if (!count.HasValue)
                _possibleCells.text = string.Empty;
            else if (count == 1)
                _possibleCells.text = "These clues leave 1 cell (yellow frame on the map): the player can start here.";
            else
                _possibleCells.text = $"These clues alone leave {count} cells (yellow frames on the map).";
        }

        // All clues in simple words, one under another, so the author reads them like the player.
        private void AddPlayerText(LevelDto level, IReadOnlyList<int> indexes)
        {
            if (indexes.Count == 0)
                return;

            string text = string.Join("\n", indexes.Select(index => $"\u2022 {ClueSentences.Describe(level, level.Clues[index])}"));

            Label label = EditorControls.CreateHelp($"As the player reads them:\n{text}");
            label.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
            label.style.marginBottom = 6;
            label.style.opacity = 1f;
            Add(label);
        }

        private void AddClues(LevelDto level, CharacterDto character, ILevelChanger changer)
        {
            // The index is the number of the clue in the errors of LevelValidator.
            List<int> indexes = Enumerable.Range(0, level.Clues.Count)
                .Where(index => level.Clues[index]?.CharacterId == character.Id)
                .ToList();

            bool isVictim = character.Role == CharacterRole.Victim;

            // The victim can have clues only by mistake. Then we show them, so they can be deleted.
            if (isVictim && indexes.Count == 0)
            {
                Add(EditorControls.CreateHelp("The victim has no clues: it was alone with the killer."));
                return;
            }

            Add(EditorControls.CreateHeader(
                $"Clues: {indexes.Count} (from {LevelValidator.MinCluesPerSuspect} to {LevelValidator.MaxCluesPerSuspect})"));
            Add(_possibleCells);
            AddPlayerText(level, indexes);

            foreach (int index in indexes)
                Add(new ClueView(level, index, changer));

            Button addButton = new Button(() => changer.Change(() => LevelClues.Add(level, character.Id)))
            {
                text = "Add a clue"
            };

            addButton.SetEnabled(!isVictim && indexes.Count < LevelValidator.MaxCluesPerSuspect);
            Add(addButton);
        }
    }
}
