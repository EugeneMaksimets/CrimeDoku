using System;
using System.Collections.Generic;
using Crimedoku.Domain.MapObjects;
using UnityEngine;

namespace Crimedoku.Infrastructure.MapObjects
{
    /// <summary>
    /// All types of objects that can be on a map: sofa, table, rug...
    /// The list is filled by hand in the Inspector. One catalog is used for all levels:
    /// a level file has only the id ("sofa"), and the catalog knows if a character
    /// can stand on it. So the same sofa can not be different in two levels.
    /// Do not rename an id after the release: the level files and the clues use it.
    /// </summary>
    [CreateAssetMenu(
        fileName = "ObjectTypeCatalog",
        menuName = "Crimedoku/Object Type Catalog")]
    public sealed class ObjectTypeCatalog : ScriptableObject
    {
        // One line of the list in the Inspector.
        // Unity can not show MapObjectType there: it has no setters and no [Serializable],
        // and the domain must not know about Unity. So we keep simple data here
        // and make a MapObjectType from it in CreateTypes.
        [Serializable]
        private sealed class Entry
        {
            [SerializeField]
            private string _id;

            [SerializeField]
            private bool _canStandOn;

            public string Id => _id;
            public bool CanStandOn => _canStandOn;
        }

        [SerializeField]
        private List<Entry> _entries = new List<Entry>();

        // Type id -> the type, as LevelLoader needs it.
        // It makes a new dictionary every time and does not keep it in a field: after a change
        // in the Inspector a saved dictionary would be old. Call it once, when the game starts.
        // An empty or a repeated id is a mistake in the asset, so it is an exception:
        // the game can not guess which of two "sofa" entries is the correct one.
        public IReadOnlyDictionary<string, MapObjectType> CreateTypes()
        {
            Dictionary<string, MapObjectType> types =
                new Dictionary<string, MapObjectType>();

            for (int i = 0; i < _entries.Count; i++)
            {
                // The number is the same as in the Inspector ("Element 5"), so the entry is easy to find.
                if (string.IsNullOrWhiteSpace(_entries[i].Id))
                    throw new InvalidOperationException($"Object type ID cannot be empty: element {i}.");

                if (types.ContainsKey(_entries[i].Id))
                    throw new InvalidOperationException($"Duplicate object type ID: '{_entries[i].Id}'.");

                types.Add(
                    _entries[i].Id,
                    new MapObjectType(_entries[i].Id, _entries[i].CanStandOn));
            }

            return types;
        }
    }
}
