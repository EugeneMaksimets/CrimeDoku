using System;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Presentation.Floors;
using Crimedoku.Presentation.Seasons;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The panel of the chosen room: its name, its floor and the button to delete it.
    /// </summary>
    public sealed class RoomView : VisualElement
    {
        private const float PreviewSize = 64f;

        // season: the season of the level, null if the level is in no season.
        // Then the author can only leave the default floor.
        public RoomView(LevelDto level, RoomDto room, Season season, ILevelChanger changer)
        {
            Add(EditorControls.CreateHeader($"Room {room.Id}"));
            Add(EditorControls.CreateHelp("Press and drag on the map to paint this room."));

            Add(EditorControls.CreateText(
                "Name key",
                room.NameKey,
                nameKey => changer.ChangeText(() => room.NameKey = nameKey)));

            AddFloor(room, season, changer);

            Add(new Button(() => changer.Change(() => LevelRooms.Remove(level, room.Id)))
            {
                text = "Delete the room and its clues"
            });
        }

        private void AddFloor(RoomDto room, Season season, ILevelChanger changer)
        {
            FloorCatalog catalog = season != null ? season.FloorCatalog : null;

            Add(EditorControls.CreatePopup(
                "Floor",
                RoomFloors.GetChoices(catalog),
                RoomFloors.GetChoice(room),
                choice => RoomFloors.GetText(choice, catalog),
                choice => changer.Change(() => RoomFloors.SetChoice(room, choice))));

            if (catalog == null)
            {
                Add(EditorControls.CreateHelp(
                    "This level is in no season, or its season has no floor catalog, "
                    + "so there are no floors to choose."));
                return;
            }

            Add(EditorControls.CreateHelp($"Floors of the season {season.name}."));

            // GetSprite gives the default floor for the default choice and for a wrong id:
            // the same picture that the game will show.
            Sprite sprite;

            try
            {
                sprite = catalog.GetSprite(room.Floor);
            }
            // The catalog has no default floor. The panel must still work, so the author
            // can rename or delete the room; FloorCatalogTests report the broken catalog.
            catch (InvalidOperationException exception)
            {
                Add(new HelpBox(exception.Message, HelpBoxMessageType.Error));
                return;
            }

            Image preview = new Image
            {
                sprite = sprite,
                scaleMode = ScaleMode.ScaleToFit
            };

            preview.style.width = PreviewSize;
            preview.style.height = PreviewSize;
            preview.style.marginBottom = 4;
            Add(preview);

            Add(EditorControls.CreateHelp(RoomFloors.GetToneHelp(catalog.GetTone(room.Floor))));
        }
    }
}
