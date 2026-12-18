using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Presentation.Floors;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The choice of the floor of a room in the editor. The author chooses only from
    /// the floor catalog of the level's season, so a level can not get a floor of another era.
    /// </summary>
    public static class RoomFloors
    {
        // The choice "no floor of its own": the room gets the default floor of the season.
        // An empty string, not null: a popup can not show null. A file can not have
        // an empty floor (LevelMapper throws), so this choice never means a real floor.
        public const string DefaultChoice = "";

        // The default choice first, then the floors in the order of the catalog.
        // No catalog (the level is in no season) = only the default choice.
        public static IReadOnlyList<string> GetChoices(FloorCatalog catalog)
        {
            List<string> choices = new List<string> { DefaultChoice };

            if (catalog != null)
                choices.AddRange(catalog.FloorIds);

            return choices;
        }

        public static string GetChoice(RoomDto room)
        {
            if (room == null)
                throw new ArgumentNullException(nameof(room));

            return room.Floor ?? DefaultChoice;
        }

        // The default choice writes null, so the file gets no "floor" field at all
        // (LevelJson does not write null fields).
        public static void SetChoice(RoomDto room, string choice)
        {
            if (room == null)
                throw new ArgumentNullException(nameof(room));

            room.Floor = string.IsNullOrEmpty(choice) ? null : choice;
        }

        // The text in the popup. A floor that is not in the catalog is a mistake
        // (a floor of another season, or a typo in the file), so the author must see it.
        public static string GetText(string choice, FloorCatalog catalog)
        {
            if (string.IsNullOrEmpty(choice))
                return catalog != null ? $"Default ({catalog.DefaultFloorId})" : "Default";

            if (catalog == null || !catalog.FloorIds.Contains(choice))
                return $"{choice} (not in this season)";

            return choice;
        }
    }
}
