using CubeRhythm.Application;
using CubeRhythm.Contracts;
using CubeRhythm.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace CubeRhythm.Tests
{
    public class TakeoffTests
    {
        [TestCase(false, GamePhase.Playing)]
        [TestCase(true, GamePhase.Tutorial)]
        public void AT_A120_Takeoff_LastsFortyEightSteps(bool tutorial, GamePhase next)
        {
            var sim = SimFactory.NewSim(out _, out _);
            sim.StartTakeoff(tutorial);
            for (int i = 0; i < 47; i++)
            {
                sim.Step();
            }

            Assert.AreEqual(GamePhase.Takeoff, sim.Phase);
            sim.Step();
            Assert.AreEqual(next, sim.Phase);
            Assert.AreEqual(0f, sim.Distance.DistancePixels);
            Assert.AreEqual(0, sim.Score.Total);
            Assert.AreEqual(GameBalance.SpeedInitial, sim.Speed.CurrentSpeed);
            Assert.AreEqual(0, sim.Spawner.Alive.Count);
        }

        [Test]
        public void AT_A121_Takeoff_IgnoresInput()
        {
            var sim = SimFactory.NewSim(out _, out MemoryHighScoreRepository repo);
            int sounds = 0;
            sim.SoundCued += _ => sounds++;
            sim.StartTakeoff(false);
            sim.Step();

            sim.SwitchHeight();
            Assert.IsFalse(sim.TryActivateLight(LightColor.Red));
            sim.Pause();

            Assert.AreEqual(Lane.Low, sim.Height.Lane);
            Assert.AreEqual(LightColor.None, sim.Light.Color);
            Assert.IsFalse(sim.IsPaused);
            Assert.AreEqual(0, sounds);
            Assert.AreEqual(0, repo.SaveCalls);
        }

        [Test]
        public void AT_A122_Takeoff_ScrollSpeedsUpToInitialSpeed()
        {
            var sim = SimFactory.NewSim(out _, out _);
            sim.StartTakeoff(false);
            float last = 0f;
            for (int i = 0; i < GameBalance.TakeoffSimSteps; i++)
            {
                float step = sim.Step();
                Assert.Greater(step, last);
                last = step;
            }

            Assert.AreEqual(GameBalance.SpeedInitial, last);

            // 弧線從屋頂出發，落在下面的跑道。
            PlayfieldLayout layout = SimFactory.Layout();
            Assert.AreEqual(layout.roofY, layout.TakeoffY(0f));
            Assert.AreEqual(layout.lowY, layout.TakeoffY(1f), 0.001f);
            Assert.Greater(layout.TakeoffY(0.5f), layout.roofY);
        }

        [Test]
        public void AT_A123_StartMenu_NeedsAFreshPress()
        {
            bool armed = false;
            Assert.IsFalse(StartMenuView.AcceptsStart(ref armed, true, true, false), "介面剛出現時還按著");
            Assert.IsFalse(StartMenuView.AcceptsStart(ref armed, true, false, false));
            Assert.IsFalse(StartMenuView.AcceptsStart(ref armed, false, false, false), "放開");
            Assert.IsFalse(StartMenuView.AcceptsStart(ref armed, true, true, true), "Esc 或修飾鍵");
            Assert.IsTrue(StartMenuView.AcceptsStart(ref armed, true, true, false));

            CollectionAssert.IsSubsetOf(
                new[] { KeyCode.Escape, KeyCode.LeftControl, KeyCode.LeftAlt, KeyCode.LeftCommand, KeyCode.LeftWindows },
                StartMenuView.IgnoredKeys);
            CollectionAssert.DoesNotContain(StartMenuView.IgnoredKeys, KeyCode.Space);
        }
    }
}
