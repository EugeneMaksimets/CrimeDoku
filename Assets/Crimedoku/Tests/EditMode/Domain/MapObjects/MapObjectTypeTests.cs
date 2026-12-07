using System;
using Crimedoku.Domain.MapObjects;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.MapObjects
{
    [TestFixture]
    public class MapObjectTypeTests
    {
        [TestCase("sofa", true)]
        [TestCase("table", false)]
        public void Constructor_ValidData_StoresIdAndCanStandOn(string id, bool canStandOn)
        {
            // Arrange
            MapObjectType type = new MapObjectType(id, canStandOn);

            // Act & Assert
            Assert.AreEqual(id, type.Id);
            Assert.AreEqual(canStandOn, type.CanStandOn);
        }

        // null, empty and only spaces: none of them is a real id.
        [TestCase(null, true)]
        [TestCase("", false)]
        [TestCase(" ", false)]
        public void Constructor_IdIsNullOrWhiteSpace_ThrowsArgumentException(string id, bool canStandOn)
        {
            // Arrange & Act & Assert
            Assert.Throws<ArgumentException> (
                () => new MapObjectType(id, canStandOn));
        }
    }
}
