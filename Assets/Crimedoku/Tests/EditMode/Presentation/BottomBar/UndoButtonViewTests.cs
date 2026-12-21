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
    /// Tests for UndoButtonView: the press comes out as Clicked, and a grey button sends nothing.
    /// The button is made like in the scene: an Image, a Button and the view on one object.
    /// </summary>
    [TestFixture]
    public class UndoButtonViewTests
    {
        private readonly List<Object> _created = new List<Object>();

        private Button _button;
        private UndoButtonView _view;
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

        // The bootstrapper calls Init once, but a second call must not undo two moves for one press.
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
            UndoButtonView view = CreateView(withButton: true, out Button button);
            view.Init();

            // Act & Assert
            Assert.DoesNotThrow(() => button.OnPointerClick(new PointerEventData(null)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SetAvailable_AnyValue_SetsInteractable(bool isAvailable)
        {
            // Arrange
            _view.Init();

            // Act
            _view.SetAvailable(isAvailable);

            // Assert
            Assert.AreEqual(isAvailable, _button.interactable);
        }

        // Nothing to undo: the grey button is pressed, but nothing must happen.
        [Test]
        public void Press_Unavailable_DoesNotSendClicked()
        {
            // Arrange
            _view.Init();
            _view.SetAvailable(false);

            // Act
            Press();

            // Assert
            Assert.AreEqual(0, _clickedCount);
        }

        [Test]
        public void Press_AvailableAgain_SendsClicked()
        {
            // Arrange
            _view.Init();
            _view.SetAvailable(false);
            _view.SetAvailable(true);

            // Act
            Press();

            // Assert
            Assert.AreEqual(1, _clickedCount);
        }

        // ---------- Mistakes ----------

        [Test]
        public void Init_ButtonNotAssigned_ThrowsInvalidOperationException()
        {
            // Arrange
            UndoButtonView view = CreateView(withButton: false, out _);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => view.Init());
        }

        [Test]
        public void SetAvailable_ButtonNotAssigned_ThrowsInvalidOperationException()
        {
            // Arrange
            UndoButtonView view = CreateView(withButton: false, out _);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => view.SetAvailable(true));
        }

        // ---------- Helpers ----------

        // Like a finger on the screen: Button checks itself whether it is interactable.
        // onClick.Invoke() would call the listeners even on a grey button.
        private void Press()
        {
            _button.OnPointerClick(new PointerEventData(null));
        }

        // The field is private, so we fill it like the Inspector does.
        private UndoButtonView CreateView(bool withButton, out Button button)
        {
            GameObject buttonObject = new GameObject("UndoButton", typeof(RectTransform));
            _created.Add(buttonObject);

            Image image = buttonObject.AddComponent<Image>();
            button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;

            UndoButtonView view = buttonObject.AddComponent<UndoButtonView>();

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
