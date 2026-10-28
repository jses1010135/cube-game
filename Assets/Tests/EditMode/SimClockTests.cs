using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;

namespace CubeRhythm.Tests
{
    public class SimClockTests
    {
        [Test]
        public void AT_A70_InitialSpeedIs6PixelsPerStep()
        {
            var sim = SimFactory.NewSim(out _, out _);
            Assert.AreEqual(6f, sim.Speed.CurrentSpeed);
            Assert.AreEqual(360f, sim.Speed.CurrentSpeed * 60f);
            Assert.AreEqual(0.36f, sim.Speed.CurrentSpeed * 60f / 1000f, 1e-6f);
            Assert.AreEqual(780f, GameBalance.SpeedMax * 60f);
        }

        [Test]
        public void AT_A71_TwoHalfSteps_MakeOneStep()
        {
            var clock = new SimClock();
            int steps = 0;
            steps += clock.Consume(1f / 120f, () => true);
            steps += clock.Consume(1f / 120f, () => true);
            Assert.AreEqual(1, steps);
        }

        [Test]
        public void AT_A72_StepCountsForVariousFrames()
        {
            var clock = new SimClock();
            Assert.AreEqual(2, clock.Consume(1f / 30f, () => true));

            clock = new SimClock();
            Assert.AreEqual(30, clock.Consume(0.5f, () => true));

            clock = new SimClock();
            string overrun = null;
            clock.OnOverrun = m => overrun = m;
            Assert.AreEqual(60, clock.Consume(2f, () => true));
            Assert.AreEqual(0d, clock.Accumulator);
            Assert.IsNotNull(overrun);
        }

        [Test]
        public void AT_A72b_StopsWhenStepReturnsFalse()
        {
            var clock = new SimClock();
            int calls = 0;
            int steps = clock.Consume(10f / 60f, () => { calls++; return calls < 3; });
            Assert.AreEqual(3, steps);
            Assert.AreEqual(0d, clock.Accumulator);
        }

        [Test]
        public void AT_A80_LightDecaysOncePerStep()
        {
            var sim = SimFactory.NewSim(out _, out _);
            Assert.IsTrue(sim.TryActivateLight(LightColor.Red));
            sim.Step();
            sim.Step();
            sim.Step();
            Assert.AreEqual(GameBalance.LightSimFrames - 3, sim.Light.FramesRemaining);
            Assert.AreEqual(LightColor.Red, sim.Light.Color);
            for (int i = 0; i < GameBalance.LightSimFrames - 3; i++) sim.Step();
            Assert.AreEqual(LightColor.None, sim.Light.Color);
        }
    }
}
