using System;
using System.Linq;
using Crimedoku.Domain.Level;
using Crimedoku.Infrastructure.Levels;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The settings of the whole level: the difficulty and the size of the map.
    /// </summary>
    public sealed class LevelSettingsView : VisualElement
    {
        public LevelSettingsView(LevelDto level, ILevelChanger changer)
        {
            Add(EditorControls.CreateHeader("Level"));

            Add(EditorControls.CreatePopup(
                "Difficulty",
                new[] { LevelDifficulty.Easy, LevelDifficulty.Medium, LevelDifficulty.Hard },
                level.Difficulty,
                difficulty => difficulty.ToString(),
                difficulty => changer.Change(() => level.Difficulty = difficulty)));

            LevelMap map = new LevelMap(level);

            Add(EditorControls.CreatePopup(
                "Size",
                Enumerable.Range(
                    LevelValidator.MinGridSize,
                    LevelValidator.MaxGridSize - LevelValidator.MinGridSize + 1),
                Math.Max(map.Width, map.Height),
                size => $"{size} x {size}",
                size => changer.Change(() => LevelResizer.Resize(level, size))));
        }
    }
}
