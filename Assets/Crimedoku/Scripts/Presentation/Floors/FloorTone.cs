namespace Crimedoku.Presentation.Floors
{
    /// <summary>
    /// Is a floor picture dark, light or both. It is set by hand for every floor in the floor catalog.
    /// The cell grid uses it: light lines are seen on a dark floor, dark lines on a light floor,
    /// and gold lines on a floor with both dark and light parts (the checkerboard),
    /// where a dark or a light line disappears on half of the squares.
    /// A level generator can use it too, for example to give two rooms next to each other
    /// floors of different tones, so the player sees the rooms at once.
    /// </summary>
    public enum FloorTone
    {
        Dark = 0,
        Light = 1,
        Mixed = 2
    }
}
