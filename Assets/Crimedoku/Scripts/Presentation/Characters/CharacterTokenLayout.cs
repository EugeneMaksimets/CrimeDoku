using System;
using Crimedoku.Domain.Grid;
using UnityEngine;

namespace Crimedoku.Presentation.Characters
{
    /// <summary>
    /// Where a character token stands and how big it is. A token is a round portrait
    /// in a gold ring that stands in the middle of the cell of the character.
    /// It does not use Unity objects, only numbers, so we can test it without a scene.
    /// </summary>
    public static class CharacterTokenLayout
    {
        // Cells are centered on whole numbers: cell (2, 3) goes from 1.5 to 2.5 and
        // from 2.5 to 3.5. So the middle of a cell is its coordinates.
        public static Vector2 CalculateCenter(GridPosition cell)
        {
            return new Vector2(cell.X, cell.Y);
        }

        // The scale of the whole token, so that the ring is "diameter" cells wide.
        // ringWidth: the width of the ring picture at scale 1, in units.
        // Smaller than one cell, so the floor and the object under the person stay visible
        // around the token, and two tokens in neighbour cells do not touch.
        public static float CalculateTokenScale(float diameter, float ringWidth)
        {
            if (diameter <= 0f || diameter > 1f)
                throw new ArgumentOutOfRangeException(nameof(diameter), diameter, "Diameter must be more than 0 and not more than 1 cell.");

            if (ringWidth <= 0f)
                throw new ArgumentOutOfRangeException(nameof(ringWidth), ringWidth, "The ring picture must have a size.");

            return diameter / ringWidth;
        }

        // The scale of the portrait inside the token, so that it covers the whole ring.
        // The shorter side is used: a picture that is not square still covers the circle,
        // the extra part is cut by the round mask. So a portrait with another size or
        // Pixels Per Unit still fills the token.
        public static float CalculatePortraitScale(float ringWidth, Vector2 portraitSize)
        {
            if (ringWidth <= 0f)
                throw new ArgumentOutOfRangeException(nameof(ringWidth), ringWidth, "The ring picture must have a size.");

            float shortSide = Mathf.Min(portraitSize.x, portraitSize.y);

            if (shortSide <= 0f)
                throw new ArgumentOutOfRangeException(nameof(portraitSize), portraitSize, "The portrait must have a size.");

            return ringWidth / shortSide;
        }
    }
}
