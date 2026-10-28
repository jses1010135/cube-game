using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;

namespace CubeRhythm.Tests
{
    public class WorldSpeedServiceTests
    {
        [Test]
        public void AT_A01_Reset_SpeedIs6()
        {
            var s = new WorldSpeedService();
            s.Reset();
            Assert.AreEqual(6000, s.SpeedQuantum);
            Assert.IsFalse(s.IsFrozen);
            Assert.AreEqual(6f, s.CurrentSpeed);
        }

        [Test]
        public void AT_A02_AccelerateOneStep_Adds1Quantum()
        {
            var s = new WorldSpeedService();
            s.Reset();
            s.AccelerateOneStep();
            Assert.AreEqual(6001, s.SpeedQuantum);
        }

        [Test]
        public void AT_A03_7000Steps_ReachesExactly13()
        {
            var s = new WorldSpeedService();
            s.Reset();
            for (int i = 0; i < 7000; i++) s.AccelerateOneStep();
            Assert.AreEqual(13000, s.SpeedQuantum);
            Assert.AreEqual(13f, s.CurrentSpeed);
        }

        [Test]
        public void AT_A04_6999Steps_StillBelow13()
        {
            var s = new WorldSpeedService();
            s.Reset();
            for (int i = 0; i < 6999; i++) s.AccelerateOneStep();
            Assert.AreEqual(12999, s.SpeedQuantum);
            Assert.Less(s.SpeedQuantum, SimQuantum.SpeedMax);
        }

        [Test]
        public void AT_A05_AtMax_StaysAtMax()
        {
            var s = new WorldSpeedService();
            s.Reset();
            for (int i = 0; i < 7000; i++) s.AccelerateOneStep();
            s.AccelerateOneStep();
            s.AccelerateOneStep();
            Assert.AreEqual(13000, s.SpeedQuantum);
        }

        [Test]
        public void AT_A06_Freeze_HoldsValue()
        {
            var s = new WorldSpeedService();
            s.Reset();
            for (int i = 0; i < 100; i++) s.AccelerateOneStep();
            s.Freeze();
            s.AccelerateOneStep();
            s.AccelerateOneStep();
            Assert.IsTrue(s.IsFrozen);
            Assert.AreEqual(6100, s.SpeedQuantum);
            Assert.AreEqual(6100, s.FrozenSpeedQuantum);
        }

        [Test]
        public void AT_A07_Unfreeze_ContinuesFromFrozenValue()
        {
            var s = new WorldSpeedService();
            s.Reset();
            for (int i = 0; i < 100; i++) s.AccelerateOneStep();
            s.Freeze();
            s.Unfreeze();
            s.AccelerateOneStep();
            Assert.AreEqual(6101, s.SpeedQuantum);
        }
    }
}
