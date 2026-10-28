using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;

namespace CubeRhythm.Tests
{
    public class LightAndHeightTests
    {
        [Test]
        public void AT_A10_ActivateWhenNone_Succeeds()
        {
            var l = new LightSignalController();
            l.Reset();
            Assert.IsTrue(l.TryActivateLight(LightColor.Red));
            Assert.AreEqual(LightColor.Red, l.Color);
            Assert.AreEqual(GameBalance.LightSimFrames, l.FramesRemaining);
        }

        [Test]
        public void AT_A11_DecaysToNoneAfterExactlyLightSimFrames()
        {
            var l = new LightSignalController();
            l.Reset();
            l.TryActivateLight(LightColor.Red);
            for (int i = 0; i < GameBalance.LightSimFrames - 1; i++) l.DecayOneStep();
            Assert.AreEqual(LightColor.Red, l.Color);
            Assert.AreEqual(1, l.FramesRemaining);
            l.DecayOneStep();
            Assert.AreEqual(LightColor.None, l.Color);
            Assert.AreEqual(0, l.FramesRemaining);
        }

        [Test]
        public void AT_A12_ActivateWhileLit_RejectedWithoutChange()
        {
            var l = new LightSignalController();
            l.Reset();
            l.TryActivateLight(LightColor.Red);
            Assert.IsFalse(l.TryActivateLight(LightColor.Green));
            Assert.AreEqual(LightColor.Red, l.Color);
            Assert.AreEqual(GameBalance.LightSimFrames, l.FramesRemaining);
        }

        [Test]
        public void AT_A13_ActivateNone_Rejected()
        {
            var l = new LightSignalController();
            l.Reset();
            Assert.IsFalse(l.TryActivateLight(LightColor.None));
            Assert.AreEqual(LightColor.None, l.Color);
            Assert.AreEqual(0, l.FramesRemaining);
        }

        [Test]
        public void AT_A14_AfterDecay_CanActivateAgain()
        {
            var l = new LightSignalController();
            l.Reset();
            l.TryActivateLight(LightColor.Red);
            for (int i = 0; i < GameBalance.LightSimFrames; i++) l.DecayOneStep();
            Assert.IsTrue(l.TryActivateLight(LightColor.Green));
            Assert.AreEqual(LightColor.Green, l.Color);
            Assert.AreEqual(GameBalance.LightSimFrames, l.FramesRemaining);
        }

        [Test]
        public void AT_A15_Reset_ClearsLight()
        {
            var l = new LightSignalController();
            l.TryActivateLight(LightColor.Green);
            l.Reset();
            Assert.AreEqual(LightColor.None, l.Color);
            Assert.AreEqual(0, l.FramesRemaining);
        }

        [Test]
        public void AT_A16_SwitchHeight_Toggles()
        {
            var h = new HeightSwitchController();
            h.Reset();
            Assert.AreEqual(Lane.Low, h.Lane);
            h.SwitchHeight();
            Assert.AreEqual(Lane.High, h.Lane);
            h.SwitchHeight();
            Assert.AreEqual(Lane.Low, h.Lane);
        }

        [Test]
        public void AT_A17_HeightAndLight_AreIndependent()
        {
            var sim = SimFactory.NewSim(out _, out _);
            sim.SwitchHeight();
            Assert.IsTrue(sim.TryActivateLight(LightColor.Green));
            Assert.AreEqual(Lane.High, sim.Height.Lane);
            Assert.AreEqual(LightColor.Green, sim.Light.Color);
        }
    }
}
