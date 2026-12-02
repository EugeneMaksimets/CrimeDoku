using Crimedoku.Domain.Level;
using NUnit.Framework;
using System;
using System.Collections.Generic;

namespace Crimedoku.Tests.Domain.Level
{
    [TestFixture]
    public class LevelValidationResultTest
    {
        [Test]
        public void CreateResult_NoErrors_ReturnsValid()
        {
            // Arrange
            List<string> errors = new List<string>();

            // Act
            LevelValidationResult result = new LevelValidationResult(errors);

            // Assert
            Assert.AreEqual(0, result.Errors.Count);
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void CreateResult_WithErrors_ReturnsInvalid()
        {
            // Arrange
            List<string> errors = new List<string>();
            string exption = "some exption";
            errors.Add(exption);

            // Act
            LevelValidationResult result = new LevelValidationResult(errors);

            // Assert
            Assert.AreEqual(1, result.Errors.Count);
            Assert.IsFalse(result.IsValid);
        }

        [Test]
        public void CreateResult_NullErrors_ThrowsArgumentNullException()
        {
            // Arrange
            List<string> errors = null;

            // Act && Assert
            Assert.Throws<ArgumentNullException>(
                () => new LevelValidationResult(errors)
            );

        }

        [Test]
        public void CreateResult_SourceCollectionModified_InternalErrorsRemainUnchanged()
        {
            // Arrange
            List<string> errors = new List<string>();
            errors.Add("some exception");
            LevelValidationResult result = new LevelValidationResult(errors);

            // Act
            errors.Add("second exception");

            // Assert
            Assert.AreEqual(1, result.Errors.Count);
        }

        [Test]
        public void CreateResult_ErrorsModified_ThrowsNotSupportedException()
        {
            // Arrange
            List<string> errors = new List<string>();
            errors.Add("some exception");
            LevelValidationResult result = new LevelValidationResult(errors);

            // Act
            IList<string> listErrors = (IList<string>)result.Errors;

            // Assert
            Assert.Throws<NotSupportedException>(
                () => listErrors.Add("second exception")
            );
        }
    }
}
