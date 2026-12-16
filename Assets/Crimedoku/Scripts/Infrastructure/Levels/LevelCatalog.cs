using System.Collections.Generic;
using UnityEngine;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// All levels of the game, in the order the player sees them.
    /// The list is filled by hand in the Inspector.
    /// The file name (TextAsset.name, for example "level_001") is the id of the level.
    /// Use it to save the progress, not the index: the order of the levels can change.
    /// So do not rename the files after the release.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Crimedoku/Level Catalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [SerializeField]
        private List<TextAsset> _levels = new List<TextAsset>();

        // Only the texts of the files. LevelLoader makes a LevelData from a text,
        // so a level is read and checked only when it is needed, not all levels at once.
        public IReadOnlyList<TextAsset> Levels => _levels;
    }
}
