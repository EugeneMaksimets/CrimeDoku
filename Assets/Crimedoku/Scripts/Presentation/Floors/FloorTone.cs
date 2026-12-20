namespace Crimedoku.Presentation.Floors
{
    /// <summary>
    /// Is a floor picture dark or light. It is set by hand for every floor in the floor catalog.
    /// The cell grid uses it: light lines are seen on a dark floor, dark lines on a light floor.
    /// A level generator can use it too, for example to give two rooms next to each other
    /// floors of different tones, so the player sees the rooms at once.
    /// A floor with both dark and light parts (the checkerboard) gets the tone
    /// on which the grid lines are seen better.
    /// </summary>
    public enum FloorTone
    {
        Dark = 0,
        Light = 1
    }
}
