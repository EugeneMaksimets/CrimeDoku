using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Presentation.MapObjects;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The choice of the look of an object in the editor (which picture of a bench).
    /// The author chooses only from the looks of the level's season that have a picture
    /// of the object's size, like RoomFloors does for the floors.
    /// </summary>
    public static class ObjectLooks
    {
        // The choice "no look of its own": the game takes the first look of the type
        // that has this size. An empty string, not null: a popup can not show null.
        // A file can not have an empty look (LevelMapper throws), so it never means a real look.
        public const string DefaultChoice = "";

        // The size of the object in cells: the rectangle around its cells.
        // false = the object has no correct cell yet (a mistake in the file).
        public static bool TryGetArea(ObjectDto mapObject, out MapObjectArea area)
        {
            if (mapObject == null)
                throw new ArgumentNullException(nameof(mapObject));

            List<GridPosition> positions = (mapObject.Cells ?? Array.Empty<int[]>())
                .Where(cell => cell != null && cell.Length == 2)
                .Select(cell => new GridPosition(cell[0], cell[1]))
                .ToList();

            area = positions.Count > 0 ? MapObjectArea.Of(positions) : default;
            return positions.Count > 0;
        }

        // The default choice first, then the looks that fit the type and the size.
        // No catalog (the level is in no season) = only the default choice.
        public static IReadOnlyList<string> GetChoices(ObjectSpriteCatalog catalog, ObjectDto mapObject)
        {
            List<string> choices = new List<string> { DefaultChoice };

            if (catalog != null && TryGetArea(mapObject, out MapObjectArea area))
                choices.AddRange(catalog.GetLookIds(mapObject.Type, area.Width, area.Height));

            return choices;
        }

        public static string GetChoice(ObjectDto mapObject)
        {
            if (mapObject == null)
                throw new ArgumentNullException(nameof(mapObject));

            return mapObject.Look ?? DefaultChoice;
        }

        // The default choice writes null, so the file gets no "look" field at all.
        public static void SetChoice(ObjectDto mapObject, string choice)
        {
            if (mapObject == null)
                throw new ArgumentNullException(nameof(mapObject));

            mapObject.Look = string.IsNullOrEmpty(choice) ? null : choice;
        }

        // The text in the popup. The default choice shows which look the game will take.
        // A look that does not fit is a mistake (another season, another type, or the object
        // was made longer after the look was chosen), so the author must see it.
        public static string GetText(string choice, ObjectSpriteCatalog catalog, ObjectDto mapObject)
        {
            if (mapObject == null)
                throw new ArgumentNullException(nameof(mapObject));

            IReadOnlyList<string> fitting = GetChoices(catalog, mapObject).Skip(1).ToList();

            if (string.IsNullOrEmpty(choice))
                return fitting.Count > 0 ? $"Default ({fitting[0]})" : "Default (no picture: placeholder)";

            return fitting.Contains(choice) ? choice : $"{choice} (does not fit)";
        }
    }
}
