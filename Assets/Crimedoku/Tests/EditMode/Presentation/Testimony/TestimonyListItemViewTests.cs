using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Presentation.Characters;
using Crimedoku.Presentation.Testimony;
using Crimedoku.Tests.Domain.TestUtils;
using Crimedoku.Tests.Presentation.TestUtils;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.Testimony
{
    /// <summary>
    /// Tests for TestimonyListItemView: one row of the list of testimonies.
    /// The row is made in the test with the same children as the prefab.
    /// The sentence is given to the row, so here it can be any text:
    /// the text itself is tested in TestimonyTextTests.
    /// </summary>
    [TestFixture]
    public class TestimonyListItemViewTests
    {
        private const int VictimId = 1;
        private const int AnnaId = 2;
        private const string Sentence = "Was in the kitchen.";

        private static readonly string[] FieldNames =
        {
            "_portrait", "_victimMark", "_highlight", "_name", "_testimony"
        };

        private readonly List<Object> _created = new List<Object>();

        private TestimonyListItemView _item;
        private CharacterData _victim;
        private CharacterData _anna;
        private PortraitCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _victim = TestCharacters.CreateVictim(VictimId, "name.victor");
            _anna = TestCharacters.Create(AnnaId, "name.anna");
            _catalog = TestPortraits.CreateCatalog(_created, _victim.PortraitId, _anna.PortraitId);
            _item = CreateItem();
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The children go with the row.
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- What the row shows ----------

        // The level keeps only the key of the name: the row shows the same name as the card.
        [Test]
        public void Show_Suspect_ShowsNameSentenceAndPortrait()
        {
            // Act
            _item.Show(_anna, Sentence, _catalog.GetPortrait(_anna));

            // Assert
            Assert.AreEqual(AnnaId, _item.CharacterId);
            Assert.AreEqual("Anna", _item.NameText);
            Assert.AreEqual(Sentence, _item.BodyText);
            Assert.AreSame(_catalog.GetPortrait(_anna), _item.Portrait);
            Assert.IsFalse(_item.IsVictimShown, "Only the victim has the blood.");
        }

        [Test]
        public void Show_Victim_ShowsVictimMark()
        {
            // Act
            _item.Show(_victim, Sentence, _catalog.GetPortrait(_victim));

            // Assert
            Assert.IsTrue(_item.IsVictimShown);
        }

        // The blood must not stay from the victim when the row gets another character.
        [Test]
        public void Show_SuspectAfterVictim_HidesVictimMark()
        {
            // Arrange
            _item.Show(_victim, Sentence, _catalog.GetPortrait(_victim));

            // Act
            _item.Show(_anna, Sentence, _catalog.GetPortrait(_anna));

            // Assert
            Assert.IsFalse(_item.IsVictimShown);
        }

        // ---------- The gold frame ----------

        // Only Open of the list decides which row has the frame, so a new row has none.
        [Test]
        public void Show_HighlightedRow_RemovesHighlight()
        {
            // Arrange
            _item.Show(_anna, Sentence, _catalog.GetPortrait(_anna));
            _item.SetHighlighted(true);

            // Act
            _item.Show(_anna, Sentence, _catalog.GetPortrait(_anna));

            // Assert
            Assert.IsFalse(_item.IsHighlighted);
        }

        [Test]
        public void SetHighlighted_True_ShowsHighlight()
        {
            // Arrange
            _item.Show(_anna, Sentence, _catalog.GetPortrait(_anna));

            // Act
            _item.SetHighlighted(true);

            // Assert
            Assert.IsTrue(_item.IsHighlighted);
        }

        [Test]
        public void SetHighlighted_False_HidesHighlight()
        {
            // Arrange
            _item.Show(_anna, Sentence, _catalog.GetPortrait(_anna));
            _item.SetHighlighted(true);

            // Act
            _item.SetHighlighted(false);

            // Assert
            Assert.IsFalse(_item.IsHighlighted);
        }

        // ---------- Mistakes ----------

        [Test]
        public void Show_NullCharacter_Throws()
        {
            // Act + Assert
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => _item.Show(null, Sentence, _catalog.GetPortrait(_anna)));
            Assert.AreEqual("character", exception.ParamName);
        }

        [Test]
        public void Show_NullTestimony_Throws()
        {
            // Act + Assert
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => _item.Show(_anna, null, _catalog.GetPortrait(_anna)));
            Assert.AreEqual("testimony", exception.ParamName);
        }

        [Test]
        public void Show_NullPortrait_Throws()
        {
            // Act + Assert
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => _item.Show(_anna, Sentence, null));
            Assert.AreEqual("portrait", exception.ParamName);
        }

        // A broken prefab must give a clear message, not a NullReferenceException in the middle.
        [TestCaseSource(nameof(FieldNames))]
        public void Show_FieldNotAssigned_Throws(string fieldName)
        {
            // Arrange
            TestimonyListItemView item = CreateItem();
            SerializedObject serializedItem = new SerializedObject(item);
            serializedItem.FindProperty(fieldName).objectReferenceValue = null;
            serializedItem.ApplyModifiedPropertiesWithoutUndo();

            // Act + Assert
            Assert.Throws<InvalidOperationException>(() => item.Show(_anna, Sentence, _catalog.GetPortrait(_anna)));
        }

        // ---------- Helpers ----------

        // The fields are private, so we fill them like the Inspector does.
        private TestimonyListItemView CreateItem()
        {
            GameObject row = new GameObject("TestimonyListItem", typeof(RectTransform));
            _created.Add(row);

            Image portrait = CreateChild("Portrait", row.transform).AddComponent<Image>();
            GameObject victimMark = CreateChild("VictimMark", row.transform);
            GameObject highlight = CreateChild("Highlight", row.transform);
            TMP_Text characterName = CreateChild("Name", row.transform).AddComponent<TextMeshProUGUI>();
            TMP_Text testimony = CreateChild("Text", row.transform).AddComponent<TextMeshProUGUI>();

            TestimonyListItemView item = row.AddComponent<TestimonyListItemView>();

            SerializedObject serializedItem = new SerializedObject(item);
            serializedItem.FindProperty("_portrait").objectReferenceValue = portrait;
            serializedItem.FindProperty("_victimMark").objectReferenceValue = victimMark;
            serializedItem.FindProperty("_highlight").objectReferenceValue = highlight;
            serializedItem.FindProperty("_name").objectReferenceValue = characterName;
            serializedItem.FindProperty("_testimony").objectReferenceValue = testimony;
            serializedItem.ApplyModifiedPropertiesWithoutUndo();

            return item;
        }

        // Children are destroyed together with the row.
        private static GameObject CreateChild(string name, Transform parent)
        {
            GameObject child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child;
        }
    }
}
