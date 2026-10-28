using System.Collections.Generic;
using CubeRhythm.Application;
using NUnit.Framework;

namespace CubeRhythm.Tests
{
    public class LifeAndScoreTests
    {
        [Test]
        public void AT_A20_ThreeHits_DiesOnce()
        {
            var life = new LifeService();
            var changes = new List<int>();
            int died = 0;
            life.LivesChanged += v => changes.Add(v);
            life.Died += () => died++;
            life.Reset();
            life.LoseOne();
            life.LoseOne();
            life.LoseOne();
            CollectionAssert.AreEqual(new[] { 3, 2, 1, 0 }, changes);
            Assert.AreEqual(1, died);
            Assert.AreEqual(0, life.Lives);
        }

        [Test]
        public void AT_A21_LoseOneAtZero_NoSecondDeath()
        {
            var life = new LifeService();
            int died = 0;
            life.Died += () => died++;
            life.Reset();
            life.LoseOne();
            life.LoseOne();
            life.LoseOne();
            life.LoseOne();
            Assert.AreEqual(0, life.Lives);
            Assert.AreEqual(1, died);
        }

        [Test]
        public void AT_A22_TotalIsDistancePlusKill()
        {
            var score = new ScoreService();
            score.Reset();
            score.AddDistance(2);
            score.AddKill(1);
            Assert.AreEqual(2, score.DistanceScore);
            Assert.AreEqual(1, score.KillScore);
            Assert.AreEqual(3, score.Total);
        }

        [Test]
        public void AT_A23_NonPositivePoints_Ignored()
        {
            var score = new ScoreService();
            score.Reset();
            int events = 0;
            score.ScoreChanged += _ => events++;
            score.AddDistance(0);
            score.AddDistance(-3);
            score.AddKill(0);
            Assert.AreEqual(0, score.Total);
            Assert.AreEqual(0, events);
        }
    }
}
