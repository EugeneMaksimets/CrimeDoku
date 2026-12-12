using System;
using System.Collections.Generic;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Clues
{
    /// <summary>
    /// Tests for Clue.IsSameAs (rule 31 "no repeated clues" uses it).
    /// Same = the same class, the same owner and the same data. The text key does not count.
    /// Every real clue class is here: each one writes its own HasSameData,
    /// so each one can have its own mistake.
    /// </summary>
    [TestFixture]
    public class ClueIsSameAsTests
    {
        private const string Sofa = "sofa";
        private const string Table = "table";

        // Pairs that say the same thing: the same class, owner and data,
        // but always a different text key.
        private static IEnumerable<TestCaseData> SamePairs()
        {
            yield return Pair("InRoom", new InRoomClue(2, "a", 1), new InRoomClue(2, "b", 1));
            yield return Pair("NotInRoom", new NotInRoomClue(2, "a", 1), new NotInRoomClue(2, "b", 1));
            yield return Pair("OnObject", new OnObjectClue(2, "a", Sofa), new OnObjectClue(2, "b", Sofa));
            yield return Pair("NotOnObject", new NotOnObjectClue(2, "a", Sofa), new NotOnObjectClue(2, "b", Sofa));
            yield return Pair("NextToObject", new NextToObjectClue(2, "a", Sofa), new NextToObjectClue(2, "b", Sofa));
            yield return Pair("NotNextToObject", new NotNextToObjectClue(2, "a", Sofa), new NotNextToObjectClue(2, "b", Sofa));
            yield return Pair("AloneInRoom", new AloneInRoomClue(2, "a"), new AloneInRoomClue(2, "b"));
            yield return Pair("NotAloneInRoom", new NotAloneInRoomClue(2, "a"), new NotAloneInRoomClue(2, "b"));
            yield return Pair("SameRoomAs", new SameRoomAsClue(2, "a", 3), new SameRoomAsClue(2, "b", 3));
            yield return Pair("NotSameRoomAs", new NotSameRoomAsClue(2, "a", 3), new NotSameRoomAsClue(2, "b", 3));
            yield return Pair("DirectionFromCharacter",
                new DirectionFromCharacterClue(2, "a", 3, Direction.South),
                new DirectionFromCharacterClue(2, "b", 3, Direction.South));
            yield return Pair("MapSide", new MapSideClue(2, "a", Direction.West), new MapSideClue(2, "b", Direction.West));
            yield return Pair("MapCorner", new MapCornerClue(2, "a"), new MapCornerClue(2, "b"));
            yield return Pair("MapEdge", new MapEdgeClue(2, "a"), new MapEdgeClue(2, "b"));
            yield return Pair("RoomCorner", new RoomCornerClue(2, "a"), new RoomCornerClue(2, "b"));
            yield return Pair("RoomCornerWithRoom", new RoomCornerClue(2, "a", 1), new RoomCornerClue(2, "b", 1));
            yield return Pair("NotRoomCorner", new NotRoomCornerClue(2, "a"), new NotRoomCornerClue(2, "b"));
            yield return Pair("NotRoomCornerWithRoom", new NotRoomCornerClue(2, "a", 1), new NotRoomCornerClue(2, "b", 1));
        }

        // Pairs that differ in exactly one thing: the data, or the class with the same data.
        private static IEnumerable<TestCaseData> DifferentPairs()
        {
            yield return Pair("InRoom_OtherRoom", new InRoomClue(2, "a", 1), new InRoomClue(2, "a", 2));
            yield return Pair("NotInRoom_OtherRoom", new NotInRoomClue(2, "a", 1), new NotInRoomClue(2, "a", 2));
            yield return Pair("OnObject_OtherType", new OnObjectClue(2, "a", Sofa), new OnObjectClue(2, "a", Table));
            yield return Pair("NotOnObject_OtherType", new NotOnObjectClue(2, "a", Sofa), new NotOnObjectClue(2, "a", Table));
            yield return Pair("NextToObject_OtherType", new NextToObjectClue(2, "a", Sofa), new NextToObjectClue(2, "a", Table));
            yield return Pair("NotNextToObject_OtherType", new NotNextToObjectClue(2, "a", Sofa), new NotNextToObjectClue(2, "a", Table));
            yield return Pair("SameRoomAs_OtherCharacter", new SameRoomAsClue(2, "a", 3), new SameRoomAsClue(2, "a", 4));
            yield return Pair("NotSameRoomAs_OtherCharacter", new NotSameRoomAsClue(2, "a", 3), new NotSameRoomAsClue(2, "a", 4));
            yield return Pair("DirectionFromCharacter_OtherCharacter",
                new DirectionFromCharacterClue(2, "a", 3, Direction.South),
                new DirectionFromCharacterClue(2, "a", 4, Direction.South));
            yield return Pair("DirectionFromCharacter_OtherDirection",
                new DirectionFromCharacterClue(2, "a", 3, Direction.South),
                new DirectionFromCharacterClue(2, "a", 3, Direction.North));
            yield return Pair("MapSide_OtherSide", new MapSideClue(2, "a", Direction.West), new MapSideClue(2, "a", Direction.East));
            // null ("my room") and 1 ("room 1") are different clues.
            yield return Pair("RoomCorner_NullAndRoom", new RoomCornerClue(2, "a"), new RoomCornerClue(2, "a", 1));
            yield return Pair("RoomCorner_OtherRoom", new RoomCornerClue(2, "a", 1), new RoomCornerClue(2, "a", 2));
            yield return Pair("NotRoomCorner_NullAndRoom", new NotRoomCornerClue(2, "a"), new NotRoomCornerClue(2, "a", 1));

            // The same data, but the opposite class: GetType, not only the data.
            yield return Pair("InRoom_NotInRoom", new InRoomClue(2, "a", 1), new NotInRoomClue(2, "a", 1));
            yield return Pair("OnObject_NotOnObject", new OnObjectClue(2, "a", Sofa), new NotOnObjectClue(2, "a", Sofa));
            yield return Pair("OnObject_NextToObject", new OnObjectClue(2, "a", Sofa), new NextToObjectClue(2, "a", Sofa));
            yield return Pair("SameRoomAs_NotSameRoomAs", new SameRoomAsClue(2, "a", 3), new NotSameRoomAsClue(2, "a", 3));
            yield return Pair("AloneInRoom_NotAloneInRoom", new AloneInRoomClue(2, "a"), new NotAloneInRoomClue(2, "a"));
            // Both have no own data: only the class tells them apart.
            yield return Pair("MapCorner_MapEdge", new MapCornerClue(2, "a"), new MapEdgeClue(2, "a"));
            yield return Pair("RoomCorner_NotRoomCorner", new RoomCornerClue(2, "a"), new NotRoomCornerClue(2, "a"));
        }

        [TestCaseSource(nameof(SamePairs))]
        public void IsSameAs_SameKindOwnerAndData_ReturnsTrueBothWays(Clue first, Clue second)
        {
            // Both ways: "A is the same as B" must mean "B is the same as A".
            Assert.IsTrue(first.IsSameAs(second));
            Assert.IsTrue(second.IsSameAs(first));
        }

        [TestCaseSource(nameof(DifferentPairs))]
        public void IsSameAs_DifferentDataOrKind_ReturnsFalseBothWays(Clue first, Clue second)
        {
            Assert.IsFalse(first.IsSameAs(second));
            Assert.IsFalse(second.IsSameAs(first));
        }

        [Test]
        public void IsSameAs_SameClueObject_ReturnsTrue()
        {
            // Arrange
            InRoomClue clue = new InRoomClue(2, "a", 1);

            // Act + Assert
            Assert.IsTrue(clue.IsSameAs(clue));
        }

        [Test]
        public void IsSameAs_OtherOwner_ReturnsFalse()
        {
            // Arrange
            // "Anna was in the kitchen" and "Boris was in the kitchen" are different facts.
            InRoomClue clueOf2 = new InRoomClue(2, "a", 1);
            InRoomClue clueOf3 = new InRoomClue(3, "a", 1);

            // Act + Assert
            Assert.IsFalse(clueOf2.IsSameAs(clueOf3));
        }

        [Test]
        public void IsSameAs_OtherOwnerWithoutOwnData_ReturnsFalse()
        {
            // HasSameData of MapCornerClue returns true, so the owner check must come first.
            Assert.IsFalse(new MapCornerClue(2, "a").IsSameAs(new MapCornerClue(3, "a")));
        }

        [Test]
        public void IsSameAs_Null_ThrowsArgumentNullException()
        {
            // Arrange
            InRoomClue clue = new InRoomClue(2, "a", 1);

            // Act
            var exception = Assert.Throws<ArgumentNullException>(() => clue.IsSameAs(null));

            // Assert
            Assert.AreEqual("other", exception.ParamName);
        }

        // SetName: Clue has no readable ToString, so NUnit would show unclear names.
        // "{m}" is the test method name, so the name says which test it is.
        private static TestCaseData Pair(string name, Clue first, Clue second)
        {
            return new TestCaseData(first, second).SetName("{m}(" + name + ")");
        }
    }
}
