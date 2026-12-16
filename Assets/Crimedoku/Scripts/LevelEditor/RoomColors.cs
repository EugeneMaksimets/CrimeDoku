using UnityEngine;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The colours of rooms in the level editor. The map and the list of rooms both use it,
    /// so the author sees the same colour in both places.
    /// </summary>
    public static class RoomColors
    {
        // The colour depends only on the id, so a room always has the same one.
        // Steps of the golden ratio never repeat a hue, and rooms with neighbour ids
        // (1 and 2) get very different hues.
        public static Color Get(int roomId)
        {
            float hue = Mathf.Repeat(roomId * 0.618034f, 1f);

            // Dark enough for the white text.
            return Color.HSVToRGB(hue, 0.55f, 0.5f);
        }
    }
}
