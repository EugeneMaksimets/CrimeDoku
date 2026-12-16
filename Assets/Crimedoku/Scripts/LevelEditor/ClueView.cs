using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Infrastructure.Levels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// One clue: its type and only the fields that this type uses.
    /// The fields come from ClueRegistry, so a new kind of clue appears here by itself.
    /// </summary>
    public sealed class ClueView : VisualElement
    {
        // "in a corner of any room": the field is optional, and it is empty.
        private const int NoId = 0;

        public ClueView(LevelDto level, int index, ILevelChanger changer)
        {
            ClueDto clue = level.Clues[index];

            style.marginBottom = 6;
            style.paddingLeft = 6;
            style.borderLeftWidth = 2;
            style.borderLeftColor = Color.gray;

            Add(EditorControls.CreatePopup(
                $"Clue {index}",
                ClueRegistry.TypeNames,
                clue.Type,
                type => type,
                type => changer.Change(() => LevelClues.SetType(level, clue, type))));

            if (ClueRegistry.CanHaveField(clue.Type, ClueRegistry.RoomId))
                AddRoom(level, clue, changer);

            if (ClueRegistry.CanHaveField(clue.Type, ClueRegistry.ObjectType))
                AddObjectType(level, clue, changer);

            if (ClueRegistry.CanHaveField(clue.Type, ClueRegistry.OtherCharacterId))
                AddOtherCharacter(level, clue, changer);

            if (ClueRegistry.CanHaveField(clue.Type, ClueRegistry.Direction))
                AddDirection(clue, changer);

            Add(new Button(() => changer.Change(() => level.Clues.Remove(clue))) { text = "Delete the clue" });
        }

        private void AddRoom(LevelDto level, ClueDto clue, ILevelChanger changer)
        {
            var rooms = level.Rooms.Where(room => room != null).Select(room => room.Id);

            if (!ClueRegistry.NeedsField(clue.Type, ClueRegistry.RoomId))
                rooms = rooms.Prepend(NoId);

            Add(EditorControls.CreatePopup(
                "Room",
                rooms,
                clue.RoomId ?? NoId,
                id => id == NoId ? "any" : LevelNames.OfRoom(level, id),
                id => changer.Change(() => clue.RoomId = id == NoId ? (int?)null : id)));
        }

        // Only types that are on the map: a clue about another type is a mistake.
        private void AddObjectType(LevelDto level, ClueDto clue, ILevelChanger changer)
        {
            Add(EditorControls.CreatePopup(
                "Object",
                level.Objects.Where(item => !string.IsNullOrEmpty(item?.Type)).Select(item => item.Type),
                clue.ObjectType ?? string.Empty,
                type => type.Length > 0 ? type : "(no objects on the map)",
                type => changer.Change(() => clue.ObjectType = type)));
        }

        // Not the victim and not the character itself: such clues are mistakes.
        private void AddOtherCharacter(LevelDto level, ClueDto clue, ILevelChanger changer)
        {
            Add(EditorControls.CreatePopup(
                "Other character",
                level.Characters
                    .Where(item => item != null && item.Role == CharacterRole.Suspect && item.Id != clue.CharacterId)
                    .Select(item => item.Id),
                clue.OtherCharacterId ?? NoId,
                id => LevelNames.OfCharacter(level, id),
                id => changer.Change(() => clue.OtherCharacterId = id)));
        }

        private void AddDirection(ClueDto clue, ILevelChanger changer)
        {
            Add(EditorControls.CreatePopup(
                "Direction",
                Directions.All,
                clue.Direction ?? Direction.North,
                direction => direction.ToString(),
                direction => changer.Change(() => clue.Direction = direction)));
        }
    }
}
