using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Presentation.Hand;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.Hand
{
    [TestFixture]
    public class HandCardsTests
    {
        // 1 is the victim, 2 and 3 are suspects. The ids are not in order on purpose:
        // the hand must keep the order of the level, not sort by id.
        private static readonly CharacterData[] Characters =
        {
            new CharacterData(1, "name.lady", "bio", CharacterRole.Victim, "lady"),
            new CharacterData(3, "name.cook", "bio", CharacterRole.Suspect, "cook"),
            new CharacterData(2, "name.butler", "bio", CharacterRole.Suspect, "butler"),
        };

        [Test]
        public void Calculate_AnyCharacters_OneCardForEveryoneInLevelOrder()
        {
            // Act
            IReadOnlyList<HandCardLook> looks = HandCards.Calculate(Characters, new Positions(), null);

            // Assert
            Assert.AreEqual(3, looks.Count);
            Assert.AreEqual(1, looks[0].CharacterId);
            Assert.AreEqual(3, looks[1].CharacterId);
            Assert.AreEqual(2, looks[2].CharacterId);
        }

        [Test]
        public void Calculate_AnyCharacters_OnlyVictimHasVictimMark()
        {
            // Act
            IReadOnlyList<HandCardLook> looks = HandCards.Calculate(Characters, new Positions(), null);

            // Assert
            Assert.IsTrue(looks[0].IsVictim);
            Assert.IsFalse(looks[1].IsVictim);
            Assert.IsFalse(looks[2].IsVictim);
        }

        [Test]
        public void Calculate_NobodyOnMap_NoCardIsOnMap()
        {
            // Act
            IReadOnlyList<HandCardLook> looks = HandCards.Calculate(Characters, new Positions(), null);

            // Assert
            foreach (HandCardLook look in looks)
                Assert.IsFalse(look.IsOnMap, $"Character {look.CharacterId}");
        }

        // The card of a character on the map stays in its place: only its look changes.
        [Test]
        public void Calculate_OneOnMap_ItsCardIsOnMapAndStaysInPlace()
        {
            // Arrange
            Positions positions = new Positions { [3] = new GridPosition(1, 1) };

            // Act
            IReadOnlyList<HandCardLook> looks = HandCards.Calculate(Characters, positions, null);

            // Assert
            Assert.AreEqual(3, looks.Count);
            Assert.AreEqual(3, looks[1].CharacterId);
            Assert.IsTrue(looks[1].IsOnMap);
            Assert.IsFalse(looks[0].IsOnMap);
            Assert.IsFalse(looks[2].IsOnMap);
        }

        [Test]
        public void Calculate_NobodySelected_NoCardIsSelected()
        {
            // Act
            IReadOnlyList<HandCardLook> looks = HandCards.Calculate(Characters, new Positions(), null);

            // Assert
            foreach (HandCardLook look in looks)
                Assert.IsFalse(look.IsSelected, $"Character {look.CharacterId}");
        }

        [Test]
        public void Calculate_OneSelected_OnlyItsCardIsSelected()
        {
            // Act
            IReadOnlyList<HandCardLook> looks = HandCards.Calculate(Characters, new Positions(), 2);

            // Assert
            Assert.IsFalse(looks[0].IsSelected);
            Assert.IsFalse(looks[1].IsSelected);
            Assert.IsTrue(looks[2].IsSelected);
        }

        // The states come together: a victim on the map can be selected too.
        [Test]
        public void Calculate_SelectedVictimOnMap_AllThreeStates()
        {
            // Arrange
            Positions positions = new Positions { [1] = new GridPosition(0, 0) };

            // Act
            HandCardLook look = HandCards.Calculate(Characters, positions, 1)[0];

            // Assert
            Assert.IsTrue(look.IsVictim);
            Assert.IsTrue(look.IsOnMap);
            Assert.IsTrue(look.IsSelected);
        }

        // An id of nobody in the level: no card is selected, nothing breaks.
        [Test]
        public void Calculate_SelectedIdNotInLevel_NoCardIsSelected()
        {
            // Act
            IReadOnlyList<HandCardLook> looks = HandCards.Calculate(Characters, new Positions(), 99);

            // Assert
            foreach (HandCardLook look in looks)
                Assert.IsFalse(look.IsSelected, $"Character {look.CharacterId}");
        }

        [Test]
        public void Calculate_NoCharacters_NoCards()
        {
            CollectionAssert.IsEmpty(HandCards.Calculate(Array.Empty<CharacterData>(), new Positions(), null));
        }

        [Test]
        public void Calculate_NullCharacters_Throws()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => HandCards.Calculate(null, new Positions(), null));
            Assert.AreEqual("characters", exception.ParamName);
        }

        [Test]
        public void Calculate_NullPositions_Throws()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => HandCards.Calculate(Characters, null, null));
            Assert.AreEqual("positions", exception.ParamName);
        }

        // Only the positions that the test needs, without a whole level.
        private sealed class Positions : Dictionary<int, GridPosition>, ICharacterPositions
        {
            public bool TryGetPosition(int characterId, out GridPosition position)
            {
                return TryGetValue(characterId, out position);
            }
        }
    }
}
