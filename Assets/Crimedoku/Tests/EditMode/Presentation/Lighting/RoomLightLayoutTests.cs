using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Level;
using Crimedoku.Presentation.Lighting;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Lighting
{
    [TestFixture]
    public class RoomLightLayoutTests
    {
        // Float numbers are not exact, so we compare them with a small allowed difference.
        private const float Tolerance = 0.0001f;

        [Test]
        public void Calculate_OneLampForEachRoom_InOrderOfRoomIds()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(5, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(2)
                .Build();

            // Act
            IReadOnlyList<RoomLight> lights = RoomLightLayout.Calculate(level.Grid);

            // Assert
            CollectionAssert.AreEqual(new[] { 2, 5 }, lights.Select(light => light.RoomId));
        }

        // A 3 x 1 room on the cells (0, 0), (1, 0), (2, 0): the lamp is on the middle cell,
        // and the far corner is 1.5 to the side and 0.5 up from it.
        [Test]
        public void Calculate_RectangleRoom_LampInCenter_ReachesFarCorner()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 1).WithBackgroundRoom(1).Build();

            // Act
            RoomLight light = RoomLightLayout.Calculate(level.Grid).Single();

            // Assert
            Assert.AreEqual(1f, light.Center.x, Tolerance);
            Assert.AreEqual(0f, light.Center.y, Tolerance);
            Assert.AreEqual(new Vector2(1.5f, 0.5f).magnitude, light.Radius, Tolerance);
        }

        // An L of three cells: (0, 0), (1, 0), (0, 1). The center of its 2 x 2 rectangle,
        // (0.5, 0.5), is a corner of the empty cell (1, 1); the average point is inside the L.
        [Test]
        public void Calculate_LShapedRoom_LampAtAveragePointOfCells()
        {
            // Arrange
            LevelData level = new LevelBuilder(2, 2)
                .WithRoom(1, (0, 0), (1, 0), (0, 1))
                .WithRoom(2, (1, 1))
                .Build();

            // Act
            RoomLight light = RoomLightLayout.Calculate(level.Grid).First(item => item.RoomId == 1);

            // Assert
            Assert.AreEqual(1f / 3f, light.Center.x, Tolerance);
            Assert.AreEqual(1f / 3f, light.Center.y, Tolerance);
        }

        // Every corner of every cell of the room is inside the light.
        [Test]
        public void Calculate_LShapedRoom_RadiusCoversEveryCellCorner()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0), (0, 1), (0, 2))
                .WithBackgroundRoom(2)
                .Build();

            // Act
            RoomLight light = RoomLightLayout.Calculate(level.Grid).First(item => item.RoomId == 1);

            // Assert
            (int x, int y)[] cells = { (0, 0), (1, 0), (2, 0), (0, 1), (0, 2) };

            foreach ((int x, int y) in cells)
            {
                foreach (Vector2 corner in GetCorners(x, y))
                    Assert.LessOrEqual(Vector2.Distance(light.Center, corner), light.Radius + Tolerance);
            }
        }

        [Test]
        public void Calculate_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => RoomLightLayout.Calculate(null));
        }

        private static IEnumerable<Vector2> GetCorners(int x, int y)
        {
            yield return new Vector2(x - 0.5f, y - 0.5f);
            yield return new Vector2(x + 0.5f, y - 0.5f);
            yield return new Vector2(x - 0.5f, y + 0.5f);
            yield return new Vector2(x + 0.5f, y + 0.5f);
        }
    }
}
