using System;
using Crimedoku.Infrastructure.Levels;
using UnityEditor;
using UnityEngine;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Adds a level file to the LevelCatalog asset, like the author would do it in the Inspector.
    /// </summary>
    public static class LevelCatalogList
    {
        // The name of the field in LevelCatalog. The list is private there,
        // because the game must not change it, so we go through SerializedObject.
        private const string LevelsField = "_levels";

        // From 1, as the player sees it. 0 = the level is not in the catalog.
        public static int FindNumber(LevelCatalog catalog, TextAsset file)
        {
            for (int i = 0; i < catalog.Levels.Count; i++)
            {
                if (catalog.Levels[i] == file)
                    return i + 1;
            }

            return 0;
        }

        // The new level is the last one. The order can be changed in the Inspector.
        public static void Add(LevelCatalog catalog, TextAsset file)
        {
            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));

            if (file == null)
                throw new ArgumentNullException(nameof(file));

            if (FindNumber(catalog, file) > 0)
                return;

            SerializedObject serializedCatalog = new SerializedObject(catalog);
            SerializedProperty levels = serializedCatalog.FindProperty(LevelsField);

            levels.arraySize++;
            levels.GetArrayElementAtIndex(levels.arraySize - 1).objectReferenceValue = file;
            serializedCatalog.ApplyModifiedProperties();

            AssetDatabase.SaveAssetIfDirty(catalog);
        }
    }
}
