using System.Collections.Generic;
using Crimedoku.Infrastructure.Levels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The list of rooms of a level: one button for each room. The author chooses a room here
    /// and then paints it on the map. The chosen button has a white frame.
    /// </summary>
    public sealed class RoomPalette : VisualElement
    {
        private const float FrameWidth = 2f;

        private readonly Dictionary<int, Button> _buttons = new Dictionary<int, Button>();

        // LevelMap.NoRoom = nothing is chosen, because the level has no rooms.
        public int SelectedRoomId { get; private set; } = LevelMap.NoRoom;

        public RoomPalette()
        {
            style.flexDirection = FlexDirection.Row;

            // Many rooms do not fit in one line.
            style.flexWrap = Wrap.Wrap;

            // The map below can shrink, the buttons can not.
            style.flexShrink = 0;
        }

        // The chosen room stays chosen if the new list has it too: after Undo the author
        // continues with the same room. If not, the first room is chosen.
        // null = no level is open.
        public void Show(IReadOnlyList<RoomDto> rooms)
        {
            Clear();
            _buttons.Clear();

            if (rooms == null)
            {
                Select(LevelMap.NoRoom);
                return;
            }

            int firstRoomId = LevelMap.NoRoom;

            for (int i = 0; i < rooms.Count; i++)
            {
                RoomDto room = rooms[i];

                // The level can have mistakes: no room, a wrong id, or the same id twice.
                // LevelMap can not paint such a room, or the button is already here.
                if (room == null || room.Id <= LevelMap.NoRoom || _buttons.ContainsKey(room.Id))
                    continue;

                if (firstRoomId == LevelMap.NoRoom)
                    firstRoomId = room.Id;

                Button button = CreateButton(room);
                _buttons.Add(room.Id, button);
                Add(button);
            }

            if (_buttons.Count == 0)
                Add(new Label("The level has no rooms to paint."));

            Select(_buttons.ContainsKey(SelectedRoomId) ? SelectedRoomId : firstRoomId);
        }

        // An id that is not in the list chooses nothing.
        public void Select(int roomId)
        {
            SelectedRoomId = _buttons.ContainsKey(roomId) ? roomId : LevelMap.NoRoom;

            foreach (KeyValuePair<int, Button> pair in _buttons)
                SetFrame(pair.Value, pair.Key == SelectedRoomId ? Color.white : Color.clear);
        }

        private Button CreateButton(RoomDto room)
        {
            int roomId = room.Id;

            Button button = new Button(() => Select(roomId)) { text = $"{roomId}  {room.NameKey}" };

            button.style.color = Color.white;
            button.style.backgroundColor = RoomColors.Get(roomId);

            // Every button has a frame, but only the chosen one is visible.
            // If we added it only there, the buttons would move on every click.
            button.style.borderTopWidth = FrameWidth;
            button.style.borderBottomWidth = FrameWidth;
            button.style.borderLeftWidth = FrameWidth;
            button.style.borderRightWidth = FrameWidth;

            return button;
        }

        private static void SetFrame(Button button, Color color)
        {
            button.style.borderTopColor = color;
            button.style.borderBottomColor = color;
            button.style.borderLeftColor = color;
            button.style.borderRightColor = color;
        }
    }
}
