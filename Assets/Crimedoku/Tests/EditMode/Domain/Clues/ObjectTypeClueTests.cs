using Crimedoku.Domain.Clues;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Clues
{
    /// <summary>
    /// Tests for IObjectTypeClue.IsAboutStandingOn in all real clues about objects.
    /// They are in one file, so it is easy to compare the four answers.
    /// What LevelValidator does with the answer is checked in LevelValidatorTest.
    /// </summary>
    [TestFixture]
    public class ObjectTypeClueTests
    {
        private const string SofaId = "sofa";

        [Test]
        public void IsAboutStandingOn_OnObjectClue_IsTrue()
        {
            AssertIsAboutStandingOn(true, new OnObjectClue(2, SofaId));
        }

        // Easy to get wrong: the character is NOT on the sofa, but the clue is still
        // about standing on it.
        [Test]
        public void IsAboutStandingOn_NotOnObjectClue_IsTrue()
        {
            AssertIsAboutStandingOn(true, new NotOnObjectClue(2, SofaId));
        }

        [Test]
        public void IsAboutStandingOn_NextToObjectClue_IsFalse()
        {
            AssertIsAboutStandingOn(false, new NextToObjectClue(2, SofaId));
        }

        [Test]
        public void IsAboutStandingOn_NotNextToObjectClue_IsFalse()
        {
            AssertIsAboutStandingOn(false, new NotNextToObjectClue(2, SofaId));
        }

        // The parameter is the interface: LevelValidator sees the clues in the same way.
        private static void AssertIsAboutStandingOn(bool expected, IObjectTypeClue clue)
        {
            Assert.AreEqual(expected, clue.IsAboutStandingOn);
        }
    }
}
