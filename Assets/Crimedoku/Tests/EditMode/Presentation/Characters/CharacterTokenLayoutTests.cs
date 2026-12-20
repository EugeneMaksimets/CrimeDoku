using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Presentation.Characters;
using NUnit.Framework;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Characters
{
    /// <summary>
    /// Tests for CharacterTokenLayout: where a token stands and how big it is.
    /// </summary>
    [TestFixture]
    public class CharacterTokenLayoutTests
    {
        private const float Tolerance = 0.0001f;

        // The corner cell and a cell far from it: x and y are not swapped.
        [TestCase(0, 0)]
        [TestCase(4, 2)]
        [TestCase(11, 11)]
        public void CalculateCenter_Cell_IsMiddleOfCell(int x, int y)
        {
            // Act
            Vector2 center = CharacterTokenLayout.CalculateCenter(new GridPosition(x, y));

            // Assert
            Assert.AreEqual(x, center.x, Tolerance);
            Assert.AreEqual(y, center.y, Tolerance);
        }

        // A ring picture 2 units wide must become 0.8 cell wide.
        [Test]
        public void CalculateTokenScale_RingTwoUnits_RingIsDiameterWide()
        {
            // Act
            float scale = CharacterTokenLayout.CalculateTokenScale(0.8f, 2f);

            // Assert
            Assert.AreEqual(0.8f, 2f * scale, Tolerance);
        }

        // A whole cell is the biggest token that still fits in the cell.
        [Test]
        public void CalculateTokenScale_OneCell_IsAllowed()
        {
            Assert.AreEqual(1f, CharacterTokenLayout.CalculateTokenScale(1f, 1f), Tolerance);
        }

        [TestCase(0f)]
        [TestCase(-0.5f)]
        [TestCase(1.01f)]
        public void CalculateTokenScale_WrongDiameter_Throws(float diameter)
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => CharacterTokenLayout.CalculateTokenScale(diameter, 1f));

            Assert.AreEqual("diameter", exception.ParamName);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void CalculateTokenScale_RingWithoutSize_Throws(float ringWidth)
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => CharacterTokenLayout.CalculateTokenScale(0.8f, ringWidth));

            Assert.AreEqual("ringWidth", exception.ParamName);
        }

        // A portrait of 0.5 unit inside a ring of 1 unit: twice as big.
        [Test]
        public void CalculatePortraitScale_SquarePortrait_CoversRing()
        {
            // Act
            float scale = CharacterTokenLayout.CalculatePortraitScale(1f, new Vector2(0.5f, 0.5f));

            // Assert
            Assert.AreEqual(2f, scale, Tolerance);
        }

        // Not square: the short side becomes as wide as the ring, so the circle has no
        // empty edge; the long side goes out and the mask cuts it.
        [Test]
        public void CalculatePortraitScale_TallPortrait_ShortSideFitsRing()
        {
            // Act
            float scale = CharacterTokenLayout.CalculatePortraitScale(1f, new Vector2(0.5f, 2f));

            // Assert
            Assert.AreEqual(1f, 0.5f * scale, Tolerance);
        }

        [Test]
        public void CalculatePortraitScale_PortraitWithoutSize_Throws()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => CharacterTokenLayout.CalculatePortraitScale(1f, new Vector2(0f, 1f)));

            Assert.AreEqual("portraitSize", exception.ParamName);
        }

        [Test]
        public void CalculatePortraitScale_RingWithoutSize_Throws()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => CharacterTokenLayout.CalculatePortraitScale(0f, Vector2.one));

            Assert.AreEqual("ringWidth", exception.ParamName);
        }
    }
}
