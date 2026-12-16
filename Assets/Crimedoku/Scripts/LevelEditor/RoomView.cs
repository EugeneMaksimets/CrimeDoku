using Crimedoku.Infrastructure.Levels;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The panel of the chosen room: its name and the button to delete it.
    /// </summary>
    public sealed class RoomView : VisualElement
    {
        public RoomView(LevelDto level, RoomDto room, ILevelChanger changer)
        {
            Add(EditorControls.CreateHeader($"Room {room.Id}"));
            Add(EditorControls.CreateHelp("Press and drag on the map to paint this room."));

            Add(EditorControls.CreateText(
                "Name key",
                room.NameKey,
                nameKey => changer.ChangeText(() => room.NameKey = nameKey)));

            Add(new Button(() => changer.Change(() => LevelRooms.Remove(level, room.Id)))
            {
                text = "Delete the room and its clues"
            });
        }
    }
}
