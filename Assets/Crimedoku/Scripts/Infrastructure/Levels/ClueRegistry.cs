using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Clues;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// The only place that knows which "type" in the JSON file is which Clue class,
    /// for both ways: file -> clue (Create) and clue -> file (ToDto).
    /// A new kind of clue needs one new line in the table below, and nothing else here
    /// changes. If the line is forgotten, a test in ClueRegistryTests fails.
    /// </summary>
    public static class ClueRegistry
    {
        // The names of the optional fields, as they are written in the file.
        // Public for NeedsField and CanHaveField.
        public const string RoomId = "roomId";
        public const string ObjectType = "objectType";
        public const string OtherCharacterId = "otherCharacterId";
        public const string Direction = "direction";

        // One line = one kind of clue: its name in the file, how to read it (ClueDto -> Clue),
        // how to write it (Clue -> ClueDto), and which fields it uses.
        // Type and CharacterId are the same for all kinds, so ToDto writes them, not the table.
        // The name = the class name without "Clue", the first letter is small.
        // Do not rename them: the level files use these names.
        // ".Value" is safe here: Create checks the needed fields first.
        private static readonly ClueKind[] Kinds =
        {
            // Rooms
            Kind("inRoom", dto => new InRoomClue(dto.CharacterId, dto.RoomId.Value),
                (clue, dto) => dto.RoomId = clue.RoomId).Needs(RoomId),
            Kind("notInRoom", dto => new NotInRoomClue(dto.CharacterId, dto.RoomId.Value),
                (clue, dto) => dto.RoomId = clue.RoomId).Needs(RoomId),
            Kind("aloneInRoom", dto => new AloneInRoomClue(dto.CharacterId)),
            Kind("notAloneInRoom", dto => new NotAloneInRoomClue(dto.CharacterId)),

            // Without a room it is "in a corner of his room", so the field can be missing.
            Kind("roomCorner", dto => new RoomCornerClue(dto.CharacterId, dto.RoomId),
                (clue, dto) => dto.RoomId = clue.RoomId).CanHave(RoomId),
            Kind("notRoomCorner", dto => new NotRoomCornerClue(dto.CharacterId, dto.RoomId),
                (clue, dto) => dto.RoomId = clue.RoomId).CanHave(RoomId),

            // Objects
            Kind("onObject", dto => new OnObjectClue(dto.CharacterId, dto.ObjectType),
                (clue, dto) => dto.ObjectType = clue.ObjectTypeId).Needs(ObjectType),
            Kind("notOnObject", dto => new NotOnObjectClue(dto.CharacterId, dto.ObjectType),
                (clue, dto) => dto.ObjectType = clue.ObjectTypeId).Needs(ObjectType),
            Kind("nextToObject", dto => new NextToObjectClue(dto.CharacterId, dto.ObjectType),
                (clue, dto) => dto.ObjectType = clue.ObjectTypeId).Needs(ObjectType),
            Kind("notNextToObject", dto => new NotNextToObjectClue(dto.CharacterId, dto.ObjectType),
                (clue, dto) => dto.ObjectType = clue.ObjectTypeId).Needs(ObjectType),

            // Other characters
            Kind("sameRoomAs", dto => new SameRoomAsClue(dto.CharacterId, dto.OtherCharacterId.Value),
                (clue, dto) => dto.OtherCharacterId = clue.OtherCharacterId).Needs(OtherCharacterId),
            Kind("notSameRoomAs", dto => new NotSameRoomAsClue(dto.CharacterId, dto.OtherCharacterId.Value),
                (clue, dto) => dto.OtherCharacterId = clue.OtherCharacterId).Needs(OtherCharacterId),
            Kind("directionFromCharacter",
                dto => new DirectionFromCharacterClue(dto.CharacterId, dto.OtherCharacterId.Value, dto.Direction.Value),
                (clue, dto) =>
                {
                    dto.OtherCharacterId = clue.OtherCharacterId;
                    dto.Direction = clue.Direction;
                }).Needs(OtherCharacterId, Direction),

            // The place on the map
            Kind("mapSide", dto => new MapSideClue(dto.CharacterId, dto.Direction.Value),
                (clue, dto) => dto.Direction = clue.Side).Needs(Direction),
            Kind("mapCorner", dto => new MapCornerClue(dto.CharacterId)),
            Kind("mapEdge", dto => new MapEdgeClue(dto.CharacterId))
        };

        // The same table, for a fast search: by the name to read a file, by the class to write it.
        // They must stay below Kinds: C# fills static fields from top to bottom.
        private static readonly Dictionary<string, ClueKind> KindByName = Kinds.ToDictionary(kind => kind.Name);
        private static readonly Dictionary<Type, ClueKind> KindByClass = Kinds.ToDictionary(kind => kind.ClueClass);

        // All names that can be in the field "type".
        public static IReadOnlyCollection<string> TypeNames => KindByName.Keys;

        // For the level editor: which fields to show for this kind of clue.
        // An unknown type has no fields: the file can have a mistake, and the editor
        // must still open it.
        public static bool NeedsField(string typeName, string field)
        {
            return typeName != null
                && KindByName.TryGetValue(typeName, out ClueKind kind)
                && kind.NeededFields.Contains(field);
        }

        // Needed or optional.
        public static bool CanHaveField(string typeName, string field)
        {
            return NeedsField(typeName, field)
                || (typeName != null
                    && KindByName.TryGetValue(typeName, out ClueKind kind)
                    && kind.OptionalFields.Contains(field));
        }

        // Bad values (room id 0, a clue about the character and itself...) are checked by the
        // constructors of the clues: they throw ArgumentException, and LevelMapper adds the place.
        public static Clue Create(ClueDto dto)
        {
            if (dto == null)
                throw new ArgumentNullException(nameof(dto));

            if (!KindByName.TryGetValue(dto.Type, out ClueKind kind))
                throw new LevelFormatException($"Unknown clue type '{dto.Type}'.");

            CheckFields(dto, kind);

            return kind.Create(dto);
        }

        // The other way: a Clue becomes the data for the file.
        // A class that is not in the table is a bug in the code, not a mistake in the file,
        // so it is ArgumentException, not LevelFormatException.
        public static ClueDto ToDto(Clue clue)
        {
            if (clue == null)
                throw new ArgumentNullException(nameof(clue));

            if (!KindByClass.TryGetValue(clue.GetType(), out ClueKind kind))
                throw new ArgumentException($"{clue.GetType().Name} is not in ClueRegistry.", nameof(clue));

            ClueDto dto = new ClueDto { Type = kind.Name, CharacterId = clue.CharacterId };
            kind.Write(clue, dto);

            return dto;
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

        // Makes one line of the table. TClue is found by the compiler from "create",
        // so in "write" the clue already has its real class and no cast is needed.
        // A clue without its own data (AloneInRoomClue) does not need "write".
        private static ClueKind Kind<TClue>(
            string name,
            Func<ClueDto, TClue> create,
            Action<TClue, ClueDto> write = null)
            where TClue : Clue
        {
            return new ClueKind(
                name,
                typeof(TClue),
                create,
                (clue, dto) => write?.Invoke((TClue)clue, dto));
        }

        // One line of the table. Needs and CanHave return the same object,
        // so they can be written at the end of the line.
        private sealed class ClueKind
        {
            public string Name { get; }
            public Type ClueClass { get; }
            public Func<ClueDto, Clue> Create { get; }
            public Action<Clue, ClueDto> Write { get; }
            public string[] NeededFields { get; private set; } = Array.Empty<string>();
            public string[] OptionalFields { get; private set; } = Array.Empty<string>();

            public ClueKind(string name, Type clueClass, Func<ClueDto, Clue> create, Action<Clue, ClueDto> write)
            {
                Name = name;
                ClueClass = clueClass;
                Create = create;
                Write = write;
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
