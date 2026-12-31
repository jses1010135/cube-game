using CubeRhythm.Contracts;
using CubeRhythm.Presentation;
using NUnit.Framework;

namespace CubeRhythm.Tests
{
    public class SceneryTests
    {
        [Test]
        public void AT_A124_DayNight_FadesWithTheBoss()
        {
            var sky = new DayNight();
            sky.Tick(GamePhase.Boss, false, 0.25f);
            Assert.AreEqual(0.5f, sky.Value, 0.0001f);
            sky.Tick(GamePhase.Boss, false, 0.25f);
            Assert.AreEqual(1f, sky.Value, 0.0001f);
            sky.Tick(GamePhase.Playing, false, 0.4f);
            Assert.AreEqual(0.5f, sky.Value, 0.0001f);
            sky.Tick(GamePhase.Playing, false, 0.4f);
            Assert.AreEqual(0f, sky.Value, 0.0001f);
        }

        [Test]
        public void AT_A125_DayNight_HoldsOnResultAndPause_ResetsOnTakeoff()
        {
            var sky = new DayNight();
            sky.Tick(GamePhase.Boss, false, 0.25f);
            sky.Tick(GamePhase.Boss, true, 1f);
            Assert.AreEqual(0.5f, sky.Value, 0.0001f, "暫停");
            sky.Tick(GamePhase.Boss, false, 0.25f);
            sky.Tick(GamePhase.Result, false, 1f);
            Assert.AreEqual(1f, sky.Value, 0.0001f, "死亡後維持黑夜");
            sky.Tick(GamePhase.Takeoff, false, 0f);
            Assert.AreEqual(0f, sky.Value);
        }

        [TestCase(6f, 10, 96f)]
        [TestCase(9.5f, 17, 168f)]
        [TestCase(13f, 24, 240f)]
        public void AT_A126_Wind_GrowsWithSpeed(float speed, int count, float length)
        {
            Assert.AreEqual(count, SceneryView.WindCount(speed));
            Assert.AreEqual(length, SceneryView.WindLength(speed), 0.001f);
            Assert.LessOrEqual(count, SceneryView.MaxWindLines);
        }

        [TestCase(960f)]
        [TestCase(1920f)]
        public void AT_A127_Layers_NeverLeaveAGap(float period)
        {
            const float view = 1260f;
            const float left = -view * 0.5f;
            int count = SceneryView.CopyCount(view, period);
            for (float offset = 0f; offset < period * 2.5f; offset += 7.3f)
            {
                Assert.LessOrEqual(SceneryView.CopyLeft(0, -480f, offset, period, left), left);
                float last = SceneryView.CopyLeft(count - 1, -480f, offset, period, left);
                Assert.GreaterOrEqual(last + period, left + view);
                // 相鄰兩張剛好相接。
                Assert.AreEqual(period, last - SceneryView.CopyLeft(count - 2, -480f, offset, period, left), 0.01f);
            }
        }
    }
}
