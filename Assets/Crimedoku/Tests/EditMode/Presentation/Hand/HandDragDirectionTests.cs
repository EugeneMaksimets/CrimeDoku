using Crimedoku.Presentation.Hand;
using NUnit.Framework;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Hand
{
    [TestFixture]
    public class HandDragDirectionTests
    {
        [TestCase(0f, 30f)]
        [TestCase(20f, 30f)]
        [TestCase(-20f, 30f)]
        [TestCase(29f, 30f)]
        public void IsTakingCard_MoreUpThanSideways_ReturnsTrue(float x, float y)
        {
            Assert.IsTrue(HandDragDirection.IsTakingCard(new Vector2(x, y)));
        }

        [TestCase(30f, 0f)]
        [TestCase(-30f, 0f)]
        [TestCase(30f, 20f)]
        [TestCase(-30f, 20f)]
        [TestCase(30f, 30f)] // Exactly between the two gestures.
        [TestCase(-30f, 30f)]
        [TestCase(0f, -30f)] // Down.
        [TestCase(10f, -30f)]
        [TestCase(0f, 0f)]
        public void IsTakingCard_OtherDirection_ReturnsFalse(float x, float y)
        {
            Assert.IsFalse(HandDragDirection.IsTakingCard(new Vector2(x, y)));
        }
    }
}
