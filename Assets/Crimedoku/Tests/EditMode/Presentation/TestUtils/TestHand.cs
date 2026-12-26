using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Level;
using Crimedoku.Presentation.Hand;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.TestUtils
{
    /// <summary>
    /// A real hand for tests of the classes that use it: with the card prefab of the game
    /// and with a portrait for every character of the level.
    /// Call Dispose in TearDown, or the objects stay in the open scene.
    /// </summary>
    public sealed class TestHand : IDisposable
    {
        private const string CardPrefabPath = "Assets/Crimedoku/Prefabs/HandCard.prefab";

        private readonly List<Object> _created = new List<Object>();

        public HandView View { get; }

        public TestHand(LevelData level, ICharacterPositions positions)
        {
            View = CreateView();
            View.Show(level, positions, TestPortraits.CreateCatalog(_created, level.Characters.Select(character => character.PortraitId)));
        }

        public void Dispose()
        {
            // Not Destroy: it does not work outside of Play Mode. The cards are children, they go too.
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // The fields are private, so we fill them like the Inspector does.
        private HandView CreateView()
        {
            HandCardView cardPrefab = AssetDatabase.LoadAssetAtPath<HandCardView>(CardPrefabPath);
            Assert.IsTrue(cardPrefab != null, $"There is no prefab with a HandCardView at {CardPrefabPath}.");

            GameObject hand = new GameObject("Hand", typeof(RectTransform));
            _created.Add(hand);

            RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(hand.transform, false);

            ScrollRect scrollRect = hand.AddComponent<ScrollRect>();
            scrollRect.content = content;

            HandView view = hand.AddComponent<HandView>();

            SerializedObject serializedView = new SerializedObject(view);
            serializedView.FindProperty("_cardPrefab").objectReferenceValue = cardPrefab;
            serializedView.FindProperty("_content").objectReferenceValue = content;
            serializedView.FindProperty("_scrollRect").objectReferenceValue = scrollRect;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }
    }
}
