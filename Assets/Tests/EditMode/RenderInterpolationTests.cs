using System.Text;
using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;

namespace CubeRhythm.Tests
{
    /// <summary>DEC-64。畫面補間不影響規則，且幀率不影響計分。</summary>
    public class RenderInterpolationTests
    {
        [Test]
        public void AT_A94_AlphaIsProgressToNextStep()
        {
            var clock = new SimClock();
            Assert.AreEqual(0f, clock.Alpha);
            clock.Consume(1f / 240f, () => true);
            Assert.AreEqual(0.25f, clock.Alpha, 1e-4f);
            clock.Consume(1f / 60f, () => true);
            Assert.AreEqual(0.25f, clock.Alpha, 1e-4f);
            clock.Consume(1f / 60f, () => false);
            Assert.AreEqual(0f, clock.Alpha);
        }

        [Test]
        public void AT_A95_MobRendersBetweenLastTwoSteps()
        {
            var sim = SimFactory.NewSim(out _, out _);
            MobState mob = SimFactory.PlaceMob(sim, Lane.High, LightColor.Red, 100f);
            Assert.AreEqual(100f, mob.RenderX(0f));

            sim.Step();
            float first = mob.X;
            Assert.Less(first, 100f);
            Assert.AreEqual(100f, mob.RenderX(0f));
            Assert.AreEqual((100f + first) * 0.5f, mob.RenderX(0.5f), 1e-3f);
            Assert.AreEqual(first, mob.RenderX(1f), 1e-3f);

            sim.Step();
            Assert.AreEqual(first, mob.RenderX(0f));
        }

        [Test]
        public void AT_A96_BossRendersBetweenStepsAndNewBossStartsAtAnchor()
        {
            var sim = SimFactory.NewSim(out _, out _);
            SimFactory.StepUntil(sim, () => sim.Boss.IsActive, 5000);
            BossRuntime boss = sim.Boss.Runtime;
            Assert.AreEqual(boss.AnchorX, boss.RenderX(0f));
            Assert.AreEqual(boss.AnchorX, boss.RenderX(1f));

            SimFactory.StepUntil(sim, () => boss.X != boss.AnchorX, 100);
            Assert.AreEqual(boss.AnchorX, boss.RenderX(0f));
            Assert.AreEqual((boss.AnchorX + boss.X) * 0.5f, boss.RenderX(0.5f), 1e-3f);
        }

        [TestCase(30f)]
        [TestCase(60f)]
        [TestCase(120f)]
        [TestCase(144f)]
        [TestCase(240f)]
        public void AT_A97_GroundScrollIsSmoothAndKeepsTotal(float fps)
        {
            const float stepPixels = 6f;
            var clock = new SimClock();
            var scroll = new ScrollInterpolator();
            float expected = stepPixels * 60f / fps;
            float total = 0f;
            int steps = 0;
            for (int frame = 0; frame < 480; frame++)
            {
                bool started = steps > 0;
                steps += clock.Consume(1f / fps, () => { scroll.AddStep(stepPixels); return true; });
                float moved = scroll.Consume(clock.Alpha);
                total += moved;
                Assert.GreaterOrEqual(moved, 0f);
                // 起始幀還沒有前一步可以補間；之後每幀位移都一樣。
                if (started)
                {
                    Assert.AreEqual(expected, moved, 0.01f, "frame " + frame);
                }
            }

            total += scroll.Consume(1f);
            Assert.AreEqual(steps * stepPixels, total, 0.05f);
        }

        [TestCase(30f)]
        [TestCase(120f)]
        [TestCase(144f)]
        [TestCase(240f)]
        public void AT_A98_FrameRateDoesNotChangeScoring(float fps)
        {
            string expected = Play(60f);
            StringAssert.Contains("Boss", expected);
            Assert.AreEqual(expected, Play(fps));
        }

        /// <summary>同一組輸入跑 6000 個模擬步，每 100 步與每次換階段記一次規則狀態。</summary>
        private static string Play(float fps)
        {
            const int totalSteps = 6000;
            var sim = SimFactory.NewSim(out SequenceRandom rng, out _);
            rng.DefaultValue01 = 0.5f;
            sim.Height.SwitchHeight();
            var clock = new SimClock();
            var log = new StringBuilder();
            GamePhase phase = sim.Phase;
            int steps = 0;
            while (steps < totalSteps)
            {
                clock.Consume(1f / fps, () =>
                {
                    // 敵人固定是綠燈、高跑道；大多數時間亮對的燈，偶爾漏接會扣命。
                    if (steps % 1500 < 1450)
                    {
                        sim.TryActivateLight(LightColor.Green);
                    }

                    sim.Step();
                    steps++;
                    if (steps % 100 == 0 || sim.Phase != phase)
                    {
                        phase = sim.Phase;
                        log.Append(steps).Append(' ').Append(sim.Phase)
                            .Append(" score=").Append(sim.Score.Total)
                            .Append(" lives=").Append(sim.Life.Lives)
                            .Append(" speed=").Append(sim.Speed.SpeedQuantum)
                            .Append(" distance=").Append(sim.Distance.DistanceQuantum)
                            .Append(" boss=").Append(sim.Boss.SpawnIndex).Append('\n');
                    }

                    return steps < totalSteps;
                });
            }

            return log.ToString();
        }
    }
}
