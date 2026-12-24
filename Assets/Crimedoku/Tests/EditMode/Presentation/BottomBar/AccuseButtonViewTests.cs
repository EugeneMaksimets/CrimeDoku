using System;
using System.Collections.Generic;
using Crimedoku.Presentation.BottomBar;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.BottomBar
{
    /// <summary>
    /// Tests for AccuseButtonView: what the player sees (the text, grey or not)
    /// and that the press comes out as Clicked.
    /// The button is made like in the scene: the plate (Image + Button + the view),
    /// the text and the handcuffs are its children.
    /// </summary>
    [TestFixture]
    public class AccuseButtonViewTests
    {
        // Not white, so a test sees if the color is lost after "grey and back".
        private static readonly Color LabelSceneColor = new Color(0.95f, 0.85f, 0.64f, 1f);
        private static readonly Color HandcuffsSceneColor = new Color(1f, 0.9f, 0.8f, 1f);

        private readonly List<Object> _created = new List<Object>();

        private Button _button;
        private AccuseButtonView _view;
        private int _clickedCount;

        [SetUp]
        public void SetUp()
        {
            _view = CreateView(withButton: true, withLabel: true, withHandcuffs: true, out _button);
            _clickedCount = 0;
            _view.Clicked += () => _clickedCount++;
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode.
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- Text and availability ----------

        [Test]
        public void ShowSuspect_Name_ShowsAccuseWithName()
        {
            // Act
            _view.ShowSuspect("Anna");

            // Assert
            Assert.AreEqual("Accuse Anna", _view.LabelText);
        }

        [Test]
        public void ShowSuspect_AfterUnavailable_MakesButtonAvailable()
        {
            // Arrange
            _view.SetUnavailable();

            // Act
            _view.ShowSuspect("Anna");

            // Assert
            Assert.IsTrue(_view.IsAvailable);
        }

        // A new suspect after a move: the old name must not stay.
        [Test]
        public void ShowSuspect_SecondName_ReplacesFirst()
        {
            // Arrange
            _view.ShowSuspect("Anna");

            // Act
            _view.ShowSuspect("Boris");

            // Assert
            Assert.AreEqual("Accuse Boris", _view.LabelText);
        }

        [Test]
        public void SetUnavailable_MakesButtonGrey()
        {
            // Act
            _view.SetUnavailable();

            // Assert
            Assert.IsFalse(_view.IsAvailable);
        }

        // The old name is removed: that character is not the suspect any more.
        [Test]
        public void SetUnavailable_AfterSuspect_ShowsNobodyToAccuse()
        {
            // Arrange
            _view.ShowSuspect("Anna");

            // Act
            _view.SetUnavailable();

            // Assert
            Assert.AreEqual("Nobody to accuse", _view.LabelText);
        }

        // ---------- Dimming ----------

        // The button greys only the plate, so the view must dim the text and the handcuffs.
        [Test]
        public void SetUnavailable_DimsLabelAndHandcuffs()
        {
            // Act
            _view.SetUnavailable();

            // Assert
            Assert.AreNotEqual(LabelSceneColor, _view.LabelColor);
            Assert.AreNotEqual(HandcuffsSceneColor, _view.HandcuffsColor);
        }

        // The dimmed color is the scene color with the button's Disabled Color,
        // so the plate, the text and the handcuffs are tuned in one place.
        [Test]
        public void SetUnavailable_UsesDisabledColorOfButton()
        {
            // Arrange
            ColorBlock colors = _button.colors;
            Color tint = colors.disabledColor * colors.colorMultiplier;

            // Act
            _view.SetUnavailable();

            // Assert
            Assert.AreEqual(LabelSceneColor * tint, _view.LabelColor);
            Assert.AreEqual(HandcuffsSceneColor * tint, _view.HandcuffsColor);
        }

        [Test]
        public void ShowSuspect_AfterUnavailable_GivesBackSceneColors()
        {
            // Arrange
            _view.SetUnavailable();

            // Act
            _view.ShowSuspect("Anna");

            // Assert
            Assert.AreEqual(LabelSceneColor, _view.LabelColor);
            Assert.AreEqual(HandcuffsSceneColor, _view.HandcuffsColor);
        }

        // Two greys in a row (two moves without a suspect) must not make it darker and darker.
        [Test]
        public void SetUnavailable_Twice_DimsOnlyOnce()
        {
            // Arrange
            _view.SetUnavailable();
            Color onceDimmed = _view.LabelColor;

            // Act
            _view.SetUnavailable();

            // Assert
            Assert.AreEqual(onceDimmed, _view.LabelColor);
        }

        // ---------- Press ----------

        [Test]
        public void Press_WithSuspect_SendsClicked()
        {
            // Arrange
            _view.Init();
            _view.ShowSuspect("Anna");

            // Act
            Press();

            // Assert
            Assert.AreEqual(1, _clickedCount);
        }

        // The bootstrapper calls Init once, but a second call must not accuse twice for one press.
        [Test]
        public void Init_Twice_OnePressSendsClickedOnce()
        {
            // Arrange
            _view.Init();
            _view.Init();
            _view.ShowSuspect("Anna");

            // Act
            Press();

            // Assert
            Assert.AreEqual(1, _clickedCount);
        }

        // Nobody to accuse: the grey button is pressed, but nothing must happen.
        [Test]
        public void Press_Unavailable_DoesNotSendClicked()
        {
            // Arrange
            _view.Init();
            _view.SetUnavailable();

            // Act
            Press();

            // Assert
            Assert.AreEqual(0, _clickedCount);
        }

        [Test]
        public void Press_WithoutInit_DoesNotSendClicked()
        {
            // Arrange
            _view.ShowSuspect("Anna");

            // Act
            Press();

            // Assert
            Assert.AreEqual(0, _clickedCount);
        }

        // ---------- Mistakes ----------

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void ShowSuspect_EmptyName_ThrowsArgumentException(string name)
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => _view.ShowSuspect(name));
        }

        [TestCase(false, true, true)]
        [TestCase(true, false, true)]
        [TestCase(true, true, false)]
        public void Init_FieldNotAssigned_ThrowsInvalidOperationException(
            bool withButton, bool withLabel, bool withHandcuffs)
        {
            // Arrange
            AccuseButtonView view = CreateView(withButton, withLabel, withHandcuffs, out _);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => view.Init());
        }

        [Test]
        public void ShowSuspect_LabelNotAssigned_ThrowsInvalidOperationException()
        {
            // Arrange
            AccuseButtonView view = CreateView(withButton: true, withLabel: false, withHandcuffs: true, out _);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => view.ShowSuspect("Anna"));
        }

        [Test]
        public void SetUnavailable_HandcuffsNotAssigned_ThrowsInvalidOperationException()
        {
            // Arrange
            AccuseButtonView view = CreateView(withButton: true, withLabel: true, withHandcuffs: false, out _);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => view.SetUnavailable());
        }

        // ---------- Helpers ----------

        // Like a finger on the screen: Button checks itself whether it is interactable.
        // onClick.Invoke() would call the listeners even on a grey button.
        private void Press()
        {
            _button.OnPointerClick(new PointerEventData(null));
        }

        // The fields are private, so we fill them like the Inspector does.
        private AccuseButtonView CreateView(bool withButton, bool withLabel, bool withHandcuffs, out Button button)
        {
            GameObject buttonObject = new GameObject("AccuseButton", typeof(RectTransform));
            _created.Add(buttonObject);

            Image plate = buttonObject.AddComponent<Image>();
            button = buttonObject.AddComponent<Button>();
            button.targetGraphic = plate;

            // Children are destroyed together with buttonObject.
            GameObject labelObject = new GameObject("AccuseText", typeof(RectTransform));
            labelObject.transform.SetParent(buttonObject.transform, false);
            TMP_Text label = labelObject.AddComponent<TextMeshProUGUI>();
            label.color = LabelSceneColor;

            GameObject handcuffsObject = new GameObject("Handcuffs", typeof(RectTransform));
            handcuffsObject.transform.SetParent(buttonObject.transform, false);
            Image handcuffs = handcuffsObject.AddComponent<Image>();
            handcuffs.color = HandcuffsSceneColor;

            AccuseButtonView view = buttonObject.AddComponent<AccuseButtonView>();

            SerializedObject serializedView = new SerializedObject(view);

            if (withButton)
                serializedView.FindProperty("_button").objectReferenceValue = button;

            if (withLabel)
                serializedView.FindProperty("_label").objectReferenceValue = label;

            if (withHandcuffs)
                serializedView.FindProperty("_handcuffs").objectReferenceValue = handcuffs;

            serializedView.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }
    }
}
