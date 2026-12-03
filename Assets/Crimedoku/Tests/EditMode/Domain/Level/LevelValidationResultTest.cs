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
            List<LevelValidationError> errors = new List<LevelValidationError>();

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
            List<LevelValidationError> errors = new List<LevelValidationError>();
            errors.Add(LevelValidationError.RowHasNoFreeCell(0));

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
            List<LevelValidationError> errors = null;

            // Act && Assert
            Assert.Throws<ArgumentNullException>(
                () => new LevelValidationResult(errors)
            );

        }

        [Test]
        public void CreateResult_SourceCollectionModified_InternalErrorsRemainUnchanged()
        {
            // Arrange
            List<LevelValidationError> errors = new List<LevelValidationError>();
            errors.Add(LevelValidationError.RowHasNoFreeCell(0));
            LevelValidationResult result = new LevelValidationResult(errors);

            // Act
            errors.Add(LevelValidationError.RowHasNoFreeCell(1));

            // Assert
            Assert.AreEqual(1, result.Errors.Count);
        }

        [Test]
        public void CreateResult_ErrorsModified_ThrowsNotSupportedException()
        {
            // Arrange
            List<LevelValidationError> errors = new List<LevelValidationError>();
            errors.Add(LevelValidationError.RowHasNoFreeCell(0));
            LevelValidationResult result = new LevelValidationResult(errors);

            // Act
            IList<LevelValidationError> listErrors = (IList<LevelValidationError>)result.Errors;

            // Assert
            Assert.Throws<NotSupportedException>(
                () => listErrors.Add(LevelValidationError.RowHasNoFreeCell(1))
            );
        }
    }
}
