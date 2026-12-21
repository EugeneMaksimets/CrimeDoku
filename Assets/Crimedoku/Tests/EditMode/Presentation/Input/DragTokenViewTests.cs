using System;
using System.Collections.Generic;
using Crimedoku.Presentation.Input;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.Input
{
    /// <summary>
    /// Tests for DragTokenView. Like in the scene, the object is turned off before the first drag.
    /// </summary>
    [TestFixture]
    public class DragTokenViewTests
    {
        private const float CellPixels = 300f;

        private readonly List<Object> _created = new List<Object>();

        private Canvas _canvas;
        private DragTokenView _view;
        private Image _portrait;
        private Sprite _sprite;

        [SetUp]
        public void SetUp()
        {
            GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform));
            _created.Add(canvasObject);
            _canvas = canvasObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            _view = CreateView(out _portrait);
            _view.transform.SetParent(canvasObject.transform, false);

            Texture2D texture = new Texture2D(4, 4);
            _sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            _created.Add(_sprite);
            _created.Add(texture);
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode.
            foreach (Object created in _created)
            {
                // The view is a child of the canvas and is removed together with it.
                if (created != null)
                    Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        public void Show_AnyPortrait_TurnsOnWithThisPortrait()
        {
            // Act
            _view.Show(_sprite, CellPixels);

            // Assert
            Assert.IsTrue(_view.gameObject.activeSelf);
            Assert.AreEqual(_sprite, _portrait.sprite);
        }

        // The root and not only the portrait: the ring and the mask are stretched with the root.
        [Test]
        public void Show_AnyCell_RootGetsSizeFromLayout()
        {
            // Act
            _view.Show(_sprite, CellPixels);

            // Assert
            float expected = DragTokenLayout.CalculateSize(CellPixels, _canvas.scaleFactor);
            Assert.AreEqual(new Vector2(expected, expected), ((RectTransform)_view.transform).sizeDelta);
        }

        [Test]
        public void Hide_AfterShow_TurnsOff()
        {
            // Arrange
            _view.Show(_sprite, CellPixels);

            // Act
            _view.Hide();

            // Assert
            Assert.IsFalse(_view.gameObject.activeSelf);
        }

        // Without the Canvas: in Edit Mode Unity can give the Canvas any position and scale.
        [Test]
        public void MoveTo_ScreenPoint_CenterIsInThisPoint()
        {
            // Arrange
            _view.transform.SetParent(null, false);

            // Act
            _view.MoveTo(new Vector2(120f, 340f));

            // Assert
            Assert.AreEqual(120f, _view.transform.position.x, 0.001f);
            Assert.AreEqual(340f, _view.transform.position.y, 0.001f);
        }

        [Test]
        public void Show_NullPortrait_ThrowsAndStaysOff()
        {
            // Act
            var exception = Assert.Throws<ArgumentNullException>(() => _view.Show(null, CellPixels));

            // Assert
            Assert.AreEqual("portrait", exception.ParamName);
            Assert.IsFalse(_view.gameObject.activeSelf);
        }

        [Test]
        public void Show_PortraitImageNotAssigned_ThrowsWithClearMessage()
        {
            // Arrange
            SetPortraitImage(_view, null);

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => _view.Show(_sprite, CellPixels));

            // Assert
            Assert.AreEqual("Portrait is not assigned.", exception.Message);
        }

        [Test]
        public void Show_NotInCanvas_ThrowsWithClearMessage()
        {
            // Arrange
            _view.transform.SetParent(null, false);

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => _view.Show(_sprite, CellPixels));

            // Assert
            Assert.AreEqual("DragTokenView is not in a Canvas.", exception.Message);
        }

        // ---------- Helpers ----------

        private DragTokenView CreateView(out Image portrait)
        {
            GameObject root = new GameObject("DragTokenView", typeof(RectTransform));
            _created.Add(root);

            portrait = new GameObject("Portrait", typeof(RectTransform)).AddComponent<Image>();
            portrait.transform.SetParent(root.transform, false);

            DragTokenView view = root.AddComponent<DragTokenView>();
            SetPortraitImage(view, portrait);
            root.SetActive(false);

            return view;
        }

        // The field is private, so we fill it like the Inspector does.
        private static void SetPortraitImage(DragTokenView view, Image portrait)
        {
            SerializedObject serializedView = new SerializedObject(view);
            serializedView.FindProperty("_portrait").objectReferenceValue = portrait;
            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
