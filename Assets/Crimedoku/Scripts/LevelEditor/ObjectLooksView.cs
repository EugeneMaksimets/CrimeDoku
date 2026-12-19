using System.Linq;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Presentation.MapObjects;
using Crimedoku.Presentation.Seasons;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The panel of the mode "Objects": every object of the level with its look and a small
    /// picture of it, as the game will draw it.
    /// </summary>
    public sealed class ObjectLooksView : VisualElement
    {
        private const float PreviewSize = 40f;

        // season: the season of the level, null if the level is in no season.
        public ObjectLooksView(LevelDto level, Season season, ILevelChanger changer)
        {
            Add(EditorControls.CreateHeader("Looks of the objects"));

            ObjectSpriteCatalog catalog = season != null ? season.ObjectSpriteCatalog : null;

            if (catalog == null)
            {
                Add(EditorControls.CreateHelp(
                    "This level is in no season, or its season has no object catalog, "
                    + "so there are no looks to choose."));
                return;
            }

            Add(EditorControls.CreateHelp(
                $"Looks of the season {season.name} that have a picture of the object's size."));

            foreach (ObjectDto mapObject in level.Objects.Where(item => item != null))
                Add(CreateRow(mapObject, catalog, changer));
        }

        private static VisualElement CreateRow(ObjectDto mapObject, ObjectSpriteCatalog catalog, ILevelChanger changer)
        {
            string size = ObjectLooks.TryGetArea(mapObject, out MapObjectArea area)
                ? $"{area.Width}x{area.Height}"
                : "?";

            PopupField<string> popup = EditorControls.CreatePopup(
                $"{mapObject.Id} {mapObject.Type} {size}",
                ObjectLooks.GetChoices(catalog, mapObject),
                ObjectLooks.GetChoice(mapObject),
                choice => ObjectLooks.GetText(choice, catalog, mapObject),
                choice => changer.Change(() => ObjectLooks.SetChoice(mapObject, choice)));

            popup.style.flexGrow = 1;

            // The same picture as in the game: the default look for no look, nothing for a placeholder.
            Image preview = new Image { scaleMode = ScaleMode.ScaleToFit };
            preview.style.width = PreviewSize;
            preview.style.height = PreviewSize;

            if (area.Width > 0
                && catalog.TryGetSprite(mapObject.Type, mapObject.Look, area.Width, area.Height, out Sprite sprite))
            {
                preview.sprite = sprite;
            }

            VisualElement row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.Add(preview);
            row.Add(popup);

            return row;
        }
    }
}
