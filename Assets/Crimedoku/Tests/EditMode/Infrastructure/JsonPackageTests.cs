using Newtonsoft.Json;
using NUnit.Framework;

namespace Crimedoku.Tests.Infrastructure
{
    /// <summary>
    /// Checks only that the Newtonsoft.Json package is installed and works.
    /// Delete this class when the real "there and back" tests of the level JSON are ready.
    /// </summary>
    [TestFixture]
    public class JsonPackageTests
    {
        [Test]
        public void SerializeAndDeserialize_SimpleObject_ReturnsSameValues()
        {
            // Arrange
            Sample sample = new Sample { Id = 7, Name = "kitchen" };

            // Act
            string json = JsonConvert.SerializeObject(sample);
            Sample result = JsonConvert.DeserializeObject<Sample>(json);

            // Assert
            Assert.AreEqual(7, result.Id);
            Assert.AreEqual("kitchen", result.Name);
        }

        private sealed class Sample
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }
    }
}
