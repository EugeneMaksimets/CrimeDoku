using System;
using Crimedoku.Presentation.Hand;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.Hand
{
    /// <summary>
    /// Tests for HandScroll. In most tests the row is 1000 wide and the window is 200,
    /// so there are 800 to scroll: position 0 shows 0..200 of the row, position 1 shows 800..1000.
    /// </summary>
    [TestFixture]
    public class HandScrollTests
    {
        private const float RowWidth = 1000f;
        private const float ViewWidth = 200f;
        private const float Tolerance = 0.0001f;

        // ---------- CalculateTarget ----------

        [Test]
        public void CalculateTarget_CardSeenWhole_RowStays()
        {
            float target = HandScroll.CalculateTarget(RowWidth, ViewWidth, 50f, 150f, 0f);

            Assert.AreEqual(0f, target, Tolerance);
        }

        // The card 700..800 comes to the middle: the window starts at 750 - 100 = 650.
        [Test]
        public void CalculateTarget_CardRightOfWindow_CardComesToMiddle()
        {
            float target = HandScroll.CalculateTarget(RowWidth, ViewWidth, 700f, 800f, 0f);

            Assert.AreEqual(650f / 800f, target, Tolerance);
        }

        // The window shows 800..1000; the card 100..200 comes to the middle: 150 - 100 = 50.
        [Test]
        public void CalculateTarget_CardLeftOfWindow_CardComesToMiddle()
        {
            float target = HandScroll.CalculateTarget(RowWidth, ViewWidth, 100f, 200f, 1f);

            Assert.AreEqual(50f / 800f, target, Tolerance);
        }

        // Half of the card 150..250 is behind the edge: half a card is not enough to see who it is.
        [Test]
        public void CalculateTarget_CardSeenHalf_CardComesToMiddle()
        {
            float target = HandScroll.CalculateTarget(RowWidth, ViewWidth, 150f, 250f, 0f);

            Assert.AreEqual(100f / 800f, target, Tolerance);
        }

        // The last card can not come to the middle: the row stops at its end.
        [Test]
        public void CalculateTarget_LastCard_RowStopsAtItsEnd()
        {
            float target = HandScroll.CalculateTarget(RowWidth, ViewWidth, 900f, 1000f, 0f);

            Assert.AreEqual(1f, target, Tolerance);
        }

        [Test]
        public void CalculateTarget_FirstCard_RowStopsAtItsStart()
        {
            float target = HandScroll.CalculateTarget(RowWidth, ViewWidth, 0f, 100f, 1f);

            Assert.AreEqual(0f, target, Tolerance);
        }

        // A few cards fit in the window: there is nothing to scroll.
        [Test]
        public void CalculateTarget_RowShorterThanWindow_RowStays()
        {
            float target = HandScroll.CalculateTarget(150f, ViewWidth, 50f, 150f, 0.3f);

            Assert.AreEqual(0.3f, target, Tolerance);
        }

        [Test]
        public void CalculateTarget_RightEdgeLeftOfLeftEdge_Throws()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => HandScroll.CalculateTarget(RowWidth, ViewWidth, 200f, 100f, 0f));

            Assert.AreEqual("cardRight", exception.ParamName);
        }

        // ---------- EaseInOut ----------

        [TestCase(0f, 0f)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(1f, 1f)]
        [TestCase(-1f, 0f)] // Before the start: still at the start.
        [TestCase(2f, 1f)] // The last frame can be late: still at the end, not past it.
        public void EaseInOut_Time_ReturnsPartOfWay(float time, float expected)
        {
            Assert.AreEqual(expected, HandScroll.EaseInOut(time), Tolerance);
        }

        // Slow at the start, so the row does not jerk.
        [Test]
        public void EaseInOut_FirstQuarterOfTime_LessThanQuarterOfWay()
        {
            Assert.Less(HandScroll.EaseInOut(0.25f), 0.25f);
        }
    }
}
