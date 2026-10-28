using CubeRhythm.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace CubeRhythm.Tests
{
    public class HighScoreRepositoryTests
    {
        private const string TestKey = "cube_rhythm_high_score_test";

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(TestKey);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(TestKey);
        }

        [Test]
        public void AT_A86_OnlyHigherIsWritten()
        {
            var repo = new HighScoreRepository(TestKey);
            Assert.AreEqual(0, repo.Load());
            repo.SaveIfHigher(10);
            Assert.AreEqual(10, repo.Load());
            repo.SaveIfHigher(10);
            Assert.AreEqual(10, repo.Load());
            repo.SaveIfHigher(9);
            Assert.AreEqual(10, repo.Load());
        }

        [Test]
        public void AT_A87_HigherOverwrites()
        {
            var repo = new HighScoreRepository(TestKey);
            repo.SaveIfHigher(10);
            repo.SaveIfHigher(11);
            Assert.AreEqual(11, repo.Load());
        }
    }
}
