using System;

namespace Crimedoku.Presentation.Hand
{
    /// <summary>
    /// The math of scrolling the hand to one card, without Unity, so it is easy to test.
    /// All sizes are in the units of the row (Content): 0 is its left edge.
    /// The answer is like ScrollRect.horizontalNormalizedPosition:
    /// 0 shows the start of the row, 1 shows its end.
    /// </summary>
    public static class HandScroll
    {
        // Where to scroll so the card is seen. A card that is already seen whole
        // keeps the row where it is: the row must not jump without a reason.
        // A hidden card comes to the middle, or as near to it as the row allows.
        public static float CalculateTarget(
            float rowWidth,
            float viewWidth,
            float cardLeft,
            float cardRight,
            float current)
        {
            if (cardRight < cardLeft)
                throw new ArgumentException("The right edge of the card is left of its left edge.", nameof(cardRight));

            // The whole row is seen: there is nothing to scroll.
            float scrollWidth = rowWidth - viewWidth;
            if (scrollWidth <= 0f)
                return current;

            float seenLeft = Clamp01(current) * scrollWidth;
            float seenRight = seenLeft + viewWidth;

            if (cardLeft >= seenLeft && cardRight <= seenRight)
                return current;

            float cardCenter = (cardLeft + cardRight) / 2f;
            float targetLeft = cardCenter - viewWidth / 2f;

            return Clamp01(targetLeft / scrollWidth);
        }

        // Slow at the start and at the end, fast in the middle (smoothstep),
        // so the row does not start and stop with a jerk.
        public static float EaseInOut(float time)
        {
            float t = Clamp01(time);
            return t * t * (3f - 2f * t);
        }

        private static float Clamp01(float value)
        {
            if (value < 0f)
                return 0f;

            if (value > 1f)
                return 1f;

            return value;
        }
    }
}
