using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;

namespace CubeRhythm.Tests
{
    public class DistanceScoreServiceTests
    {
        [Test]
        public void AT_A30_Exactly200Px_OnePoint()
        {
            var d = new DistanceScoreService();
            d.Reset();
            Assert.AreEqual(1, d.AddTravel(200000));
            Assert.AreEqual(0, d.RemainderQuantum);
            Assert.AreEqual(200000, d.DistanceQuantum);
        }

        [Test]
        public void AT_A31_JustBelow_NoPoint()
        {
            var d = new DistanceScoreService();
            d.Reset();
            Assert.AreEqual(0, d.AddTravel(199999));
            Assert.AreEqual(199999, d.RemainderQuantum);
        }

        [Test]
        public void AT_A32_RemainderCarries()
        {
            var d = new DistanceScoreService();
            d.Reset();
            d.AddTravel(199999);
            Assert.AreEqual(1, d.AddTravel(1));
            Assert.AreEqual(0, d.RemainderQuantum);
        }

        [Test]
        public void AT_A33_Paused_DistanceGrowsButNoScore()
        {
            var d = new DistanceScoreService();
            d.Reset();
            d.AddTravel(50000);
            d.PauseDistanceScore();
            Assert.AreEqual(0, d.AddTravel(200000));
            Assert.AreEqual(50000, d.RemainderQuantum);
            Assert.AreEqual(50000, d.DistanceQuantum);
        }

        [Test]
        public void AT_A34_Resume_KeepsRemainder()
        {
            var d = new DistanceScoreService();
            d.Reset();
            d.AddTravel(150000);
            d.PauseDistanceScore();
            d.AddTravel(500000);
            d.ResumeDistanceScore();
            Assert.AreEqual(1, d.AddTravel(50000));
            Assert.AreEqual(0, d.RemainderQuantum);
        }

        [Test]
        public void AT_A35_OneKilometerWithoutPause_Is100Points()
        {
            var d = new DistanceScoreService();
            d.Reset();
            int points = 0;
            int kilometers = 0;
            for (int i = 0; i < 4000; i++)
            {
                points += d.AddTravel(5000);
                while (d.TryConsumeKilometer()) kilometers++;
            }

            Assert.AreEqual(SimQuantum.Kilometer, d.DistanceQuantum);
            Assert.AreEqual(100, points);
            Assert.AreEqual(1, kilometers);
            Assert.AreEqual(2 * SimQuantum.Kilometer, d.NextBossAtQuantum);
        }
    }
}
