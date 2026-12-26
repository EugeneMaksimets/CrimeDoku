using System.Collections.Generic;
using Crimedoku.Presentation.Characters;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.TestUtils
{
    /// <summary>
    /// A portrait catalog for tests: every id gets its own small sprite.
    /// The catalog is made in the test, so the tests do not break when an artist
    /// changes the portraits of a season.
    /// Everything it makes goes to "created": the test destroys it in TearDown.
    /// </summary>
    public static class TestPortraits
    {
        public static PortraitCatalog CreateCatalog(ICollection<Object> created, IEnumerable<string> ids)
        {
            PortraitCatalog catalog = ScriptableObject.CreateInstance<PortraitCatalog>();
            catalog.name = "TestPortraits";
            created.Add(catalog);

            List<string> idList = new List<string>(ids);

            // The fields are private, so we fill them like the Inspector does.
            SerializedObject serializedCatalog = new SerializedObject(catalog);
            SerializedProperty list = serializedCatalog.FindProperty("_entries");
            list.arraySize = idList.Count;

            for (int i = 0; i < idList.Count; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_id").stringValue = idList[i];
                entry.FindPropertyRelative("_sprite").objectReferenceValue = CreateSprite(created);
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        public static PortraitCatalog CreateCatalog(ICollection<Object> created, params string[] ids)
        {
            return CreateCatalog(created, (IEnumerable<string>)ids);
        }

        private static Sprite CreateSprite(ICollection<Object> created)
        {
            Texture2D texture = new Texture2D(4, 4);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);

            created.Add(sprite);
            created.Add(texture);
            return sprite;
        }
    }
}
