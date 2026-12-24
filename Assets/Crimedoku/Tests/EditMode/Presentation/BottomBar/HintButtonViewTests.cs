using System;
using System.Collections.Generic;
using Crimedoku.Presentation.BottomBar;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.BottomBar
{
    /// <summary>
    /// Tests for HintButtonView: the press comes out as Clicked.
    /// The button is made like in the scene: an Image, a Button and the view on one object.
    /// </summary>
    [TestFixture]
    public class HintButtonViewTests
    {
        private readonly List<Object> _created = new List<Object>();

        private Button _button;
        private HintButtonView _view;
        private int _clickedCount;

        [SetUp]
        public void SetUp()
        {
            _view = CreateView(withButton: true, out _button);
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

        [Test]
        public void Init_ThenPress_SendsClicked()
        {
            // Arrange
            _view.Init();

            // Act
            Press();

            // Assert
            Assert.AreEqual(1, _clickedCount);
        }

        // The bootstrapper calls Init once, but a second call must not give two hints for one press.
        [Test]
        public void Init_Twice_OnePressSendsClickedOnce()
        {
            // Arrange
            _view.Init();
            _view.Init();

            // Act
            Press();

            // Assert
            Assert.AreEqual(1, _clickedCount);
        }

        [Test]
        public void Press_WithoutInit_DoesNotSendClicked()
        {
            // Act
            Press();

            // Assert
            Assert.AreEqual(0, _clickedCount);
        }

        [Test]
        public void Press_NobodyListens_DoesNotThrow()
        {
            // Arrange
            HintButtonView view = CreateView(withButton: true, out Button button);
            view.Init();

            // Act & Assert
            Assert.DoesNotThrow(() => button.OnPointerClick(new PointerEventData(null)));
        }

        // The button is never grey: grey would tell the player that everybody stands right.
        [Test]
        public void Init_InteractableButton_StaysInteractable()
        {
            // Act
            _view.Init();

            // Assert
            Assert.IsTrue(_button.interactable);
        }

        // ---------- Mistakes ----------

        [Test]
        public void Init_ButtonNotAssigned_ThrowsInvalidOperationException()
        {
            // Arrange
            HintButtonView view = CreateView(withButton: false, out _);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => view.Init());
        }

        // ---------- Helpers ----------

        // Like a finger on the screen: Button checks itself whether it is interactable.
        // onClick.Invoke() would call the listeners even on a grey button.
        private void Press()
        {
            _button.OnPointerClick(new PointerEventData(null));
        }

        // The field is private, so we fill it like the Inspector does.
        private HintButtonView CreateView(bool withButton, out Button button)
        {
            GameObject buttonObject = new GameObject("HintButton", typeof(RectTransform));
            _created.Add(buttonObject);

            Image image = buttonObject.AddComponent<Image>();
            button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;

            HintButtonView view = buttonObject.AddComponent<HintButtonView>();

            if (withButton)
            {
                SerializedObject serializedView = new SerializedObject(view);
                serializedView.FindProperty("_button").objectReferenceValue = button;
                serializedView.ApplyModifiedPropertiesWithoutUndo();
            }

            return view;
        }
    }
}
