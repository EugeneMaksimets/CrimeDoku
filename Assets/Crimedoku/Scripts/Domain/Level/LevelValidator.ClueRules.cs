using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.MapObjects;

namespace Crimedoku.Domain.Level
{
    // Part of LevelValidator. Clue rules: the data of the clues and how many clues each character owns.
    // They do not read the solution, so they run even with blocking errors.
    // The order of all rules is in Validate (LevelValidator.cs).
    public sealed partial class LevelValidator
    {
        // Rule 30: a clue can not name the victim as the other character
        // ("in one room with the victim"). The player must find the victim's room alone.
        // One error per bad clue, with its index in level.Clues.
        // An other character that is not in the level is skipped: it is a different problem.
        // "The victim has a clue" (the owner is the victim) is rule 17, not this one.
        private static void ValidateCluesDoNotPointAtVictim(LevelData level, List<LevelValidationError> errors)
        {
            // "for", not "foreach": we need the index for the error.
            for (int i = 0; i < level.Clues.Count; i++)
            {
                // Only clues with another character can point at the victim.
                if (level.Clues[i] is not IOtherCharacterClue otherCharacterClue)
                    continue;

                int otherId = otherCharacterClue.OtherCharacterId;
                foreach (CharacterData character in level.Characters)
                {
                    if (character.Id == otherId && character.Role == CharacterRole.Victim)
                    {
                        errors.Add(LevelValidationError.ClueAboutVictim(i));
                        break;
                    }
                }
            }
        }

        // Every character a clue names must be in the level: the owner of the clue
        // and, for clues like "in one room with Boris", the other character too.
        // A typo in the level file or a character removed by the generator can break this.
        // One error per missing id, so a clue with two unknown ids gives two errors
        // with the same ClueIndex.
        private static void ValidateClueCharactersExist(LevelData level, List<LevelValidationError> errors)
        {
            // All ids once, so each check below is fast.
            HashSet<int> characterIds = new HashSet<int>(level.Characters.Select(character => character.Id));

            for (int i = 0; i < level.Clues.Count; i++)
            {
                // Every clue has an owner, so this check is for all clue types.
                int characterId = level.Clues[i].CharacterId;
                if (!characterIds.Contains(characterId))
                    errors.Add(LevelValidationError.ClueUnknownCharacter(i, characterId));

                // Only some clues name one more character.
                if (level.Clues[i] is not IOtherCharacterClue otherCharacterClue)
                    continue;

                int otherCharacterId = otherCharacterClue.OtherCharacterId;
                if (!characterIds.Contains(otherCharacterId))
                    errors.Add(LevelValidationError.ClueUnknownCharacter(i, otherCharacterId));
            }
        }

        // A room named by a clue ("was in the kitchen") must be on the map.
        // We look at level.Rooms (made from the grid), not at RoomInfos: a name without
        // cells is a different error (RoomInfoWithoutRoom), and the player can not stand there.
        private static void ValidateClueRoomExists(LevelData level, List<LevelValidationError> errors)
        {
            // All room ids once, so each check below is fast.
            HashSet<int> roomIds = new HashSet<int>(level.Rooms.Select(room => room.RoomId));

            for (int i = 0; i < level.Clues.Count; i++)
            {
                // Only clues that name a room.
                if (level.Clues[i] is not IRoomClue roomClue)
                    continue;

                // No room named ("in a corner of his room"): nothing to check.
                if (roomClue.RoomId is not int roomId)
                    continue;

                if (!roomIds.Contains(roomId))
                    errors.Add(LevelValidationError.ClueUnknownRoom(i, roomId));
            }
        }

        // An object type named by a clue ("sat on the sofa", "next to the stove")
        // must be on the map: at least one object of this type.
        // Otherwise the clue is always false, and the level has no correct answer.
        // We compare type Ids, not MapObjectType objects, the same way the clues do.
        private static void ValidateClueObjectTypeExists(LevelData level, List<LevelValidationError> errors)
        {
            // All type Ids of the map once, so each check below is fast.
            HashSet<string> objectTypeIds = new HashSet<string>(level.Objects.Select(mapObject => mapObject.Type.Id));

            for (int i = 0; i < level.Clues.Count; i++)
            {
                // Only clues that name an object type.
                if (level.Clues[i] is not IObjectTypeClue objectTypeClue)
                    continue;

                if (!objectTypeIds.Contains(objectTypeClue.ObjectTypeId))
                    errors.Add(LevelValidationError.ClueUnknownObjectType(i));
            }
        }

        // "Sat on the table" can never be true: nobody can stand on a table.
        // "Did not sit on the table" is always true, so it is useless too (decision 2026-12-12).
        // "Stood next to the table" is fine, so this rule is only for OnObjectClue
        // and NotOnObjectClue.
        // Here we check the exact classes, not IObjectTypeClue: the rule is about
        // the meaning "stands ON the object", not about "the clue has an object type".
        private static void ValidateOnObjectCluesCanStandOn(LevelData level, List<LevelValidationError> errors)
        {
            for (int i = 0; i < level.Clues.Count; i++)
            {
                // Both classes are IObjectTypeClue, so the cast below is safe.
                if (level.Clues[i] is not (OnObjectClue or NotOnObjectClue))
                    continue;

                string objectTypeId = ((IObjectTypeClue)level.Clues[i]).ObjectTypeId;

                // CanStandOn belongs to the type, so the first object of this type is enough.
                MapObject mapObject = level.Objects.FirstOrDefault(
                    obj => obj.Type.Id == objectTypeId);

                // No object of this type on the map: ClueUnknownObjectType already
                // reports it. One problem, one error.
                if (mapObject == null)
                    continue;

                if (!mapObject.Type.CanStandOn)
                    errors.Add(LevelValidationError.ClueOnBlockedObject(i));
            }
        }

        // Rule 17 (first part): the victim owns no clue.
        // The victim has no clue card: "was alone with the killer" is a fixed UI text,
        // and the victim's room is checked by its own rule (decision 2026-12-10).
        // "A clue NAMES the victim as the other character" is rule 30, not this one.
        // A clue rule, not a solution rule: it does not read the solution, so it runs
        // even with blocking errors. Not a blocking error itself.
        // It runs before rule 19, so a false clue of the victim gives only this error.
        // An owner that is not in the level is not a victim, so it is skipped by itself
        // (ClueUnknownCharacter reports it).
        private static void ValidateVictimHasNoClues(LevelData level, List<LevelValidationError> errors)
        {
            // A set, not one id: with no victim or with two victims (WrongVictimCount,
            // a broken level) the rule still checks every victim and does not throw.
            HashSet<int> victimIds = new HashSet<int>(
                level.Characters
                    .Where(character => character.Role == CharacterRole.Victim)
                    .Select(character => character.Id));

            // "for", not "foreach": we need the index for the error.
            for (int clueIndex = 0; clueIndex < level.Clues.Count; clueIndex++)
            {
                if (victimIds.Contains(level.Clues[clueIndex].CharacterId))
                    errors.Add(LevelValidationError.VictimHasClue(clueIndex));
            }
        }

        // Rule 17 (second part) and rule 29: every suspect owns from MinCluesPerSuspect
        // to MaxCluesPerSuspect clues. One error per suspect, not per extra clue:
        // four clues of Anna are one problem.
        // The victim is not checked here: it must own no clues (ValidateVictimHasNoClues).
        // A clue rule, not a solution rule: it does not read the solution, so it runs
        // even with blocking errors.
        private static void ValidateEverySuspectHasOneToThreeClues(LevelData level, List<LevelValidationError> errors)
        {
            // How many clues each character owns: one pass over the clues,
            // then each suspect is one fast lookup. A character with no clues is not
            // in the dictionary, TryGetValue then gives 0.
            Dictionary<int, int> countCluesById = new Dictionary<int, int>();
            foreach (Clue clue in level.Clues)
            {
                countCluesById.TryGetValue(clue.CharacterId, out int count);
                countCluesById[clue.CharacterId] = ++count;
            }

            // Ids used by two or more characters (the same trick as in ValidateCharacterIdsAreUnique).
            // A clue keeps only an id, so with a repeated id we can not say whose clue it is,
            // and "how many clues has character 1" has no answer.
            HashSet<int> seenIds = new HashSet<int>();
            HashSet<int> repeatedIds = new HashSet<int>();
            foreach (CharacterData character in level.Characters)
            {
                if (!seenIds.Add(character.Id))
                    repeatedIds.Add(character.Id);
            }

            foreach (CharacterData character in level.Characters)
            {
                if (character.Role != CharacterRole.Suspect)
                    continue;

                // Already reported as DuplicateCharacterId: one problem, one error.
                if (repeatedIds.Contains(character.Id))
                    continue;

                countCluesById.TryGetValue(character.Id, out int clueCount);

                if (clueCount < MinCluesPerSuspect || clueCount > MaxCluesPerSuspect)
                    errors.Add(LevelValidationError.SuspectClueCountOutOfRange(character.Id, clueCount));
            }
        }

        // Rule 31: one character has no two clues that say the same thing.
        // A repeat gives a strange card ("was in the kitchen, in the kitchen") and takes
        // one of the 3 places on the card for nothing.
        // One error for each repeat (the later clue), like DuplicateCharacterName:
        // the designer sees which clue to delete. Three equal clues give two errors.
        // Two loops (n * n) are fine: a level has at most 33 clues (11 suspects * 3).
        // A clue rule: it does not read the solution, so it runs even with blocking errors.
        // A repeated clue still counts in rule 17 (it is still on the card),
        // and rules 18 and 19 skip it: if it is false, the first clue is already reported.
        private static void ValidateCluesAreNotRepeated(LevelData level, List<LevelValidationError> errors)
        {
            for (int i = 1; i < level.Clues.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    if (level.Clues[i].IsSameAs(level.Clues[j]))
                    {
                        errors.Add(LevelValidationError.DuplicateClue(i));

                        // One error per clue, even if it repeats two earlier clues.
                        break;
                    }
                }
            }
        }
    }
}
