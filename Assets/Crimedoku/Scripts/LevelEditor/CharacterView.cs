using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Level;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Presentation.Characters;
using Crimedoku.Presentation.Seasons;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The panel of the chosen character: the role, the names, the portrait and all its clues.
    /// </summary>
    public sealed class CharacterView : VisualElement
    {
        private const float PortraitSize = 96f;

        private readonly int _characterId;
        private readonly Label _possibleCells;

        // season: the season of the level, null if the level is in no season.
        // Then there are no portraits to choose.
        public CharacterView(LevelDto level, CharacterDto character, Season season, ILevelChanger changer)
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

            AddPortrait(level, character, season, changer);

            Add(new Button(() => changer.Change(() => LevelCharacters.Remove(level, character.Id)))
            {
                text = "Delete the character and its clues"
            });

            _possibleCells = EditorControls.CreateHelp(string.Empty);
            AddClues(level, character, changer);
        }

        private void AddPortrait(LevelDto level, CharacterDto character, Season season, ILevelChanger changer)
        {
            PortraitCatalog catalog = season != null ? season.PortraitCatalog : null;
            IReadOnlyList<string> choices = CharacterPortraits.GetChoices(catalog, character.Portrait);

            if (choices.Count == 0)
            {
                Add(EditorControls.CreateHelp(
                    "This level is in no season, or its season has no portrait catalog, "
                    + "so there are no portraits to choose."));
                return;
            }

            // A file without a portrait can not be opened (LevelJson), so there is always
            // a current value here; the popup still needs one of its choices.
            string current = character.Portrait ?? choices[0];

            Add(EditorControls.CreatePopup(
                "Portrait",
                choices,
                current,
                choice => CharacterPortraits.GetText(level, character.Id, choice, catalog),
                choice => changer.Change(() => character.Portrait = choice)));

            if (catalog == null || !catalog.TryGetSprite(character.Portrait, out Sprite sprite))
            {
                Add(new HelpBox(
                    $"The portrait '{character.Portrait}' is not in the season. Choose another one.",
                    HelpBoxMessageType.Error));
                return;
            }

            Image preview = new Image
            {
                sprite = sprite,
                scaleMode = ScaleMode.ScaleToFit
            };

            preview.style.width = PortraitSize;
            preview.style.height = PortraitSize;
            preview.style.marginBottom = 4;
            Add(preview);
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
