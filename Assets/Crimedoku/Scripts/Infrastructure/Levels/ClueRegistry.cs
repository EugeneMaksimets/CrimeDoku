using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Clues;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// The only place that knows which "type" in the JSON file is which Clue class.
    /// A new kind of clue needs one new line in the table below, and nothing else here
    /// changes. If the line is forgotten, a test in ClueRegistryTests fails.
    /// </summary>
    public static class ClueRegistry
    {
        // The names of the optional fields, as they are written in the file.
        private const string RoomId = "roomId";
        private const string ObjectType = "objectType";
        private const string OtherCharacterId = "otherCharacterId";
        private const string Direction = "direction";

        // The name of a type = the class name without "Clue", the first letter is small.
        // Do not rename them: the level files use these names.
        // ".Value" is safe here: Create checks the needed fields first.
        private static readonly Dictionary<string, ClueKind> Kinds = new Dictionary<string, ClueKind>
        {
            // Rooms
            { "inRoom", new ClueKind(dto => new InRoomClue(dto.CharacterId, dto.RoomId.Value)).Needs(RoomId) },
            { "notInRoom", new ClueKind(dto => new NotInRoomClue(dto.CharacterId, dto.RoomId.Value)).Needs(RoomId) },
            { "aloneInRoom", new ClueKind(dto => new AloneInRoomClue(dto.CharacterId)) },
            { "notAloneInRoom", new ClueKind(dto => new NotAloneInRoomClue(dto.CharacterId)) },

            // Without a room it is "in a corner of his room", so the field can be missing.
            { "roomCorner", new ClueKind(dto => new RoomCornerClue(dto.CharacterId, dto.RoomId)).CanHave(RoomId) },
            { "notRoomCorner", new ClueKind(dto => new NotRoomCornerClue(dto.CharacterId, dto.RoomId)).CanHave(RoomId) },

            // Objects
            { "onObject", new ClueKind(dto => new OnObjectClue(dto.CharacterId, dto.ObjectType)).Needs(ObjectType) },
            { "notOnObject", new ClueKind(dto => new NotOnObjectClue(dto.CharacterId, dto.ObjectType)).Needs(ObjectType) },
            { "nextToObject", new ClueKind(dto => new NextToObjectClue(dto.CharacterId, dto.ObjectType)).Needs(ObjectType) },
            { "notNextToObject", new ClueKind(dto => new NotNextToObjectClue(dto.CharacterId, dto.ObjectType)).Needs(ObjectType) },

            // Other characters
            { "sameRoomAs", new ClueKind(dto => new SameRoomAsClue(dto.CharacterId, dto.OtherCharacterId.Value)).Needs(OtherCharacterId) },
            { "notSameRoomAs", new ClueKind(dto => new NotSameRoomAsClue(dto.CharacterId, dto.OtherCharacterId.Value)).Needs(OtherCharacterId) },
            {
                "directionFromCharacter",
                new ClueKind(dto => new DirectionFromCharacterClue(dto.CharacterId, dto.OtherCharacterId.Value, dto.Direction.Value))
                    .Needs(OtherCharacterId, Direction)
            },

            // The place on the map
            { "mapSide", new ClueKind(dto => new MapSideClue(dto.CharacterId, dto.Direction.Value)).Needs(Direction) },
            { "mapCorner", new ClueKind(dto => new MapCornerClue(dto.CharacterId)) },
            { "mapEdge", new ClueKind(dto => new MapEdgeClue(dto.CharacterId)) }
        };

        // All names that can be in the field "type".
        public static IReadOnlyCollection<string> TypeNames => Kinds.Keys;

        // Bad values (room id 0, a clue about the character and itself...) are checked by the
        // constructors of the clues: they throw ArgumentException, and LevelMapper adds the place.
        public static Clue Create(ClueDto dto)
        {
            if (dto == null)
                throw new ArgumentNullException(nameof(dto));

            if (!Kinds.TryGetValue(dto.Type, out ClueKind kind))
                throw new LevelFormatException($"Unknown clue type '{dto.Type}'.");

            CheckFields(dto, kind);

            return kind.Create(dto);
        }

        private static void CheckFields(ClueDto dto, ClueKind kind)
        {
            List<string> given = GetGivenFields(dto);

            foreach (string field in kind.NeededFields)
            {
                if (!given.Contains(field))
                    throw new LevelFormatException($"Clue '{dto.Type}' needs the field '{field}'.");
            }

            // An extra field means that the author expects something the clue does not do.
            // "aloneInRoom" with "roomId": 2 looks like "alone in the kitchen",
            // but this clue does not know the room. Better an error than a wrong clue.
            foreach (string field in given)
            {
                if (!kind.NeededFields.Contains(field) && !kind.OptionalFields.Contains(field))
                    throw new LevelFormatException($"Clue '{dto.Type}' does not use the field '{field}'.");
            }
        }

        // The optional fields that are written in the file.
        // A new optional field in ClueDto needs a new line here.
        private static List<string> GetGivenFields(ClueDto dto)
        {
            List<string> given = new List<string>();

            if (dto.RoomId.HasValue)
                given.Add(RoomId);

            if (dto.ObjectType != null)
                given.Add(ObjectType);

            if (dto.OtherCharacterId.HasValue)
                given.Add(OtherCharacterId);

            if (dto.Direction.HasValue)
                given.Add(Direction);

            return given;
        }

        // One line of the table: how to create the clue and which fields it uses.
        // Needs and CanHave return the same object, so a line reads like a sentence.
        private sealed class ClueKind
        {
            public Func<ClueDto, Clue> Create { get; }
            public string[] NeededFields { get; private set; } = Array.Empty<string>();
            public string[] OptionalFields { get; private set; } = Array.Empty<string>();

            public ClueKind(Func<ClueDto, Clue> create)
            {
                Create = create;
            }

            public ClueKind Needs(params string[] fields)
            {
                NeededFields = fields;
                return this;
            }

            public ClueKind CanHave(params string[] fields)
            {
                OptionalFields = fields;
                return this;
            }
        }
    }
}
