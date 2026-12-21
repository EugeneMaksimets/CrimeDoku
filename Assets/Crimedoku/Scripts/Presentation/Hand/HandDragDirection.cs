using UnityEngine;

namespace Crimedoku.Presentation.Hand
{
    /// <summary>
    /// The hand has two gestures that start in the same way, with a finger on a card:
    /// sideways scrolls the row, up takes the card to the map. Here we tell them apart.
    /// It does not use Unity objects, only numbers, so we can test it without a scene.
    /// </summary>
    public static class HandDragDirection
    {
        // delta: how far the finger has gone from the point where it was put down.
        // A diagonal scrolls: a card taken by mistake is worse than a row scrolled by mistake.
        // Down scrolls too: there is no map under the hand.
        public static bool IsTakingCard(Vector2 delta)
        {
            return delta.y > Mathf.Abs(delta.x);
        }
    }
}
