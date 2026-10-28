using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;

namespace CubeRhythm.Tests
{
    public class BossEncounterControllerTests
    {
        private const float Anchor = -50f;
        private const float PlayerX = -230f;
        private const float Frozen = 6f;

        [Test]
        public void AT_A60_HpGrowsWithSpawnIndex()
        {
            var c = new BossEncounterController();
            c.Reset();
            var rng = new SequenceRandom();
            c.SpawnNext(Anchor, rng);
            Assert.AreEqual(5, c.Runtime.MaxHp);
            Assert.AreEqual(5, c.Runtime.Hp);
            Assert.AreEqual(1, c.Runtime.SpawnIndex);
            c.Deactivate();
            c.SpawnNext(Anchor, rng);
            Assert.AreEqual(6, c.Runtime.MaxHp);
            Assert.AreEqual(2, c.Runtime.SpawnIndex);
            Assert.AreEqual(Anchor, c.Runtime.X);
            Assert.AreEqual(BossMotion.Telegraph, c.Runtime.Motion);
        }

        [Test]
        public void AT_A61_TelegraphLasts24StepsWithoutMoving()
        {
            var c = new BossEncounterController();
            c.Reset();
            var rng = new SequenceRandom();
            c.SpawnNext(Anchor, rng);
            for (int i = 1; i <= 23; i++)
            {
                c.TickMotion(Frozen, PlayerX, rng);
                Assert.AreEqual(BossMotion.Telegraph, c.Runtime.Motion, "step " + i);
                Assert.AreEqual(Anchor, c.Runtime.X);
            }

            c.TickMotion(Frozen, PlayerX, rng);
            Assert.AreEqual(BossMotion.Dash, c.Runtime.Motion);
            Assert.AreEqual(Anchor, c.Runtime.X);
        }

        [Test]
        public void AT_A62_DashMovesTwiceFrozenSpeedTowardPlayer()
        {
            var c = new BossEncounterController();
            c.Reset();
            var rng = new SequenceRandom();
            c.SpawnNext(Anchor, rng);
            for (int i = 0; i < 24; i++) c.TickMotion(Frozen, PlayerX, rng);
            c.TickMotion(Frozen, PlayerX, rng);
            Assert.AreEqual(Anchor - 12f, c.Runtime.X);
        }

        [Test]
        public void AT_A63_ReturnSpeedAndCooldownRange()
        {
            var c = new BossEncounterController();
            c.Reset();
            var rng = new SequenceRandom();
            c.SpawnNext(Anchor, rng);
            c.Runtime.Motion = BossMotion.Dash;
            c.Runtime.X = Anchor - 100f;

            rng.Values.Enqueue(0f);
            c.BeginReturn(rng);
            Assert.AreEqual(BossMotion.Return, c.Runtime.Motion);
            Assert.AreEqual(48, c.Runtime.PendingCooldownSteps);
            c.TickMotion(Frozen, PlayerX, rng);
            Assert.AreEqual(Anchor - 88f, c.Runtime.X);

            rng.Values.Enqueue(1f);
            c.BeginReturn(rng);
            Assert.AreEqual(90, c.Runtime.PendingCooldownSteps);
        }

        [Test]
        public void AT_A63c_BeginReturn_RerollsLaneKeepsAnchorX()
        {
            var c = new BossEncounterController();
            c.Reset();
            var rng = new SequenceRandom();
            c.SpawnNext(Anchor, rng);
            c.Runtime.Lane = Lane.Low;
            c.Runtime.Motion = BossMotion.Dash;
            rng.Ints.Enqueue(1);
            rng.Values.Enqueue(0f);
            c.BeginReturn(rng);
            Assert.AreEqual(Lane.High, c.Runtime.Lane);
            Assert.AreEqual(Anchor, c.Runtime.AnchorX);
            Assert.AreEqual(BossMotion.Return, c.Runtime.Motion);
        }

        [Test]
        public void AT_A63b_ReachingAnchor_EntersCooldown()
        {
            var c = new BossEncounterController();
            c.Reset();
            var rng = new SequenceRandom();
            c.SpawnNext(Anchor, rng);
            c.Runtime.Motion = BossMotion.Dash;
            c.Runtime.X = Anchor - 30f;
            rng.Values.Enqueue(0f);
            c.BeginReturn(rng);
            c.TickMotion(Frozen, PlayerX, rng); // -18
            c.TickMotion(Frozen, PlayerX, rng); // -6
            Assert.AreEqual(BossMotion.Return, c.Runtime.Motion);
            c.TickMotion(Frozen, PlayerX, rng); // snaps
            Assert.AreEqual(Anchor, c.Runtime.X);
            Assert.AreEqual(BossMotion.Cooldown, c.Runtime.Motion);
            Assert.AreEqual(48, c.Runtime.StepsRemaining);
        }

        [Test]
        public void AT_A64_CooldownEnds_NewTelegraphWithFreshColor()
        {
            var c = new BossEncounterController();
            c.Reset();
            var rng = new SequenceRandom();
            c.SpawnNext(Anchor, rng); // color Red (Int → 0)
            c.Runtime.Motion = BossMotion.Cooldown;
            c.Runtime.StepsRemaining = 48;
            for (int i = 0; i < 47; i++)
            {
                c.TickMotion(Frozen, PlayerX, rng);
                Assert.AreEqual(BossMotion.Cooldown, c.Runtime.Motion);
            }

            rng.Ints.Enqueue(1); // 下一輪抽綠
            c.TickMotion(Frozen, PlayerX, rng);
            Assert.AreEqual(BossMotion.Telegraph, c.Runtime.Motion);
            Assert.AreEqual(BossEncounterController.TelegraphSteps, c.Runtime.StepsRemaining);
            Assert.AreEqual(LightColor.Green, c.Runtime.TelegraphColor);
        }

        [Test]
        public void CooldownSteps_RoundsSecondsTimes60()
        {
            var rng = new SequenceRandom();
            rng.Values.Enqueue(0f);
            Assert.AreEqual(48, BossEncounterController.CooldownSteps(rng));
            rng.Values.Enqueue(1f);
            Assert.AreEqual(90, BossEncounterController.CooldownSteps(rng));
            rng.Values.Enqueue(0.5f);
            Assert.AreEqual(69, BossEncounterController.CooldownSteps(rng));
        }
    }
}
