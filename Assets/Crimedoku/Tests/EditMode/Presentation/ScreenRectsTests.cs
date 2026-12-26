using System;
using Crimedoku.Presentation;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation
{
    /// <summary>
    /// Tests for ScreenRects. The element is not under a canvas: then its world corners
    /// come only from its own position and size, and the test does not depend on
    /// the size of the Game view. Under an Overlay canvas the same corners are screen pixels.
    /// </summary>
    [TestFixture]
    public class ScreenRectsTests
    {
        private GameObject _element;

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode.
            if (_element != null)
                Object.DestroyImmediate(_element);
        }

        [Test]
        public void GetTop_Element_ReturnsTopEdge()
        {
            // Arrange: the center is at y = 200, the height is 60, so the top is 200 + 30.
            _element = new GameObject("Element", typeof(RectTransform));
            RectTransform rectTransform = (RectTransform)_element.transform;
            rectTransform.sizeDelta = new Vector2(100f, 60f);
            rectTransform.position = new Vector3(50f, 200f, 0f);

            // Act
            float top = ScreenRects.GetTop(rectTransform);

            // Assert
            Assert.AreEqual(230f, top, 0.001f);
        }

        [Test]
        public void GetTop_Null_Throws()
        {
            // Act + Assert
            Assert.Throws<ArgumentNullException>(() => ScreenRects.GetTop(null));
        }
    }
}
