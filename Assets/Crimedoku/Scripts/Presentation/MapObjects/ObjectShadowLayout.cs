using System;
using UnityEngine;

namespace Crimedoku.Presentation.MapObjects
{
    /// <summary>
    /// Where the soft shadow of an object lies on the floor, in the units of the object
    /// (the point (0, 0) is the center of the object picture).
    /// The light in the pictures comes from the top-left, so the shadow is moved a little
    /// to the right and down: we see only a thin dark edge on the right of the object and
    /// under it, the rest of the shadow is behind the object. This edge makes an object
    /// stand on the floor instead of lying on it like a sticker.
    /// The shadow starts from the real drawn part of the picture, not from its whole square:
    /// a one-cell armchair is smaller than its cell, and its shadow must be too.
    /// </summary>
    public static class ObjectShadowLayout
    {
        /// <summary>
        /// The drawn part of a picture: the rectangle around its mesh.
        /// Unity makes the mesh tight around the pixels that are not transparent,
        /// so the empty margin of the picture is not in it.
        /// </summary>
        public static Rect GetContentRect(Sprite sprite)
        {
            if (sprite == null)
                throw new ArgumentNullException(nameof(sprite));

            Vector2[] vertices = sprite.vertices;

            if (vertices.Length == 0)
                return new Rect(sprite.bounds.min, sprite.bounds.size);

            Vector2 min = vertices[0];
            Vector2 max = vertices[0];

            foreach (Vector2 vertex in vertices)
            {
                min = Vector2.Min(min, vertex);
                max = Vector2.Max(max, vertex);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// The rectangle of the shadow.
        /// offset: how far the shadow is moved from the object (right and down).
        /// spread: how much bigger than the object it is on every side.
        /// topCut: the part of the object height without shadow, from 0 to less than 1.
        /// The top of a tall object (a wardrobe) is high above the floor, and a shadow
        /// next to it would look like a dark frame, not like a shadow.
        /// </summary>
        public static Rect Calculate(Rect content, Vector2 offset, float spread, float topCut)
        {
            if (content.width <= 0f || content.height <= 0f)
                throw new ArgumentException("The object must have a size.", nameof(content));

            if (spread < 0f)
                throw new ArgumentOutOfRangeException(nameof(spread), "The spread can not be negative.");

            if (topCut < 0f || topCut >= 1f)
                throw new ArgumentOutOfRangeException(nameof(topCut), "The top cut must be from 0 to less than 1.");

            return Rect.MinMaxRect(
                content.xMin - spread + offset.x,
                content.yMin - spread + offset.y,
                content.xMax + spread + offset.x,
                content.yMax - content.height * topCut + offset.y);
        }
    }
}
