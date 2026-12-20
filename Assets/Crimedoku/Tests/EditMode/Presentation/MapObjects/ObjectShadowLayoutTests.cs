using System;
using Crimedoku.Presentation.MapObjects;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.MapObjects
{
    [TestFixture]
    public class ObjectShadowLayoutTests
    {
        // Float numbers are not exact, so we compare them with a small allowed difference.
        private const float Tolerance = 0.0001f;

        // An armchair: 0.6 wide and 0.8 high, in the middle of its cell.
        private static readonly Rect Armchair = Rect.MinMaxRect(-0.3f, -0.4f, 0.3f, 0.4f);

        [Test]
        public void Calculate_NoOffsetNoSpreadNoCut_SameAsObject()
        {
            // Act
            Rect shadow = ObjectShadowLayout.Calculate(Armchair, Vector2.zero, 0f, 0f);

            // Assert
            AssertRect(Armchair, shadow);
        }

        // The light comes from the top-left: the shadow goes to the right and down.
        [Test]
        public void Calculate_Offset_MovesWholeShadow()
        {
            // Act
            Rect shadow = ObjectShadowLayout.Calculate(Armchair, new Vector2(0.05f, -0.04f), 0f, 0f);

            // Assert
            AssertRect(Rect.MinMaxRect(-0.25f, -0.44f, 0.35f, 0.36f), shadow);
        }

        // The top is not spread: it is only cut, so a shadow never shows above the object.
        [Test]
        public void Calculate_Spread_BiggerOnLeftRightAndBottom()
        {
            // Act
            Rect shadow = ObjectShadowLayout.Calculate(Armchair, Vector2.zero, 0.03f, 0f);

            // Assert
            AssertRect(Rect.MinMaxRect(-0.33f, -0.43f, 0.33f, 0.4f), shadow);
        }

        // 40% of 0.8 = 0.32 is cut from the top.
        [Test]
        public void Calculate_TopCut_LowersTopOnly()
        {
            // Act
            Rect shadow = ObjectShadowLayout.Calculate(Armchair, Vector2.zero, 0f, 0.4f);

            // Assert
            AssertRect(Rect.MinMaxRect(-0.3f, -0.4f, 0.3f, 0.08f), shadow);
        }

        [TestCase(-0.01f, 0f)]
        [TestCase(0f, -0.1f)]
        [TestCase(0f, 1f)]
        public void Calculate_WrongSpreadOrCut_Throws(float spread, float topCut)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => ObjectShadowLayout.Calculate(Armchair, Vector2.zero, spread, topCut));
        }

        [Test]
        public void Calculate_EmptyObject_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => ObjectShadowLayout.Calculate(new Rect(0f, 0f, 0f, 1f), Vector2.zero, 0f, 0f));
        }

        // A one-cell picture of 64 x 64 pixels (64 pixels per unit) with only the middle
        // 32 x 32 pixels drawn: the drawn part is 0.5 x 0.5 around the center.
        // Not smaller: Unity makes no tight mesh for a very small picture.
        [Test]
        public void GetContentRect_TransparentMargin_IsNotInRect()
        {
            // Arrange
            const int Size = 64;
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[Size * Size];

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                    pixels[y * Size + x] = x >= 16 && x < 48 && y >= 16 && y < 48 ? Color.white : Color.clear;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size, 0, SpriteMeshType.Tight);

            try
            {
                // Act
                Rect content = ObjectShadowLayout.GetContentRect(sprite);

                // Assert
                // The tight mesh can be a little bigger than the pixels, never smaller.
                Assert.LessOrEqual(content.xMin, -0.25f + Tolerance);
                Assert.GreaterOrEqual(content.xMax, 0.25f - Tolerance);
                Assert.Less(content.width, 1f, "The transparent margin is in the rect.");
                Assert.Less(content.height, 1f, "The transparent margin is in the rect.");
            }
            finally
            {
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void GetContentRect_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ObjectShadowLayout.GetContentRect(null));
        }

        private static void AssertRect(Rect expected, Rect actual)
        {
            Assert.AreEqual(expected.xMin, actual.xMin, Tolerance, "xMin");
            Assert.AreEqual(expected.yMin, actual.yMin, Tolerance, "yMin");
            Assert.AreEqual(expected.xMax, actual.xMax, Tolerance, "xMax");
            Assert.AreEqual(expected.yMax, actual.yMax, Tolerance, "yMax");
        }
    }
}
