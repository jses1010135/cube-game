using CubeRhythm.Application;
using CubeRhythm.Contracts;
using CubeRhythm.Presentation;
using NUnit.Framework;

namespace CubeRhythm.Tests
{
    public class TutorialTests
    {
        private static GameSimulation NewTutorial(out MemoryHighScoreRepository repo)
        {
            var sim = SimFactory.NewSim(out _, out repo);
            sim.StartTutorial();
            return sim;
        }

        private static void StepUntilWaiting(GameSimulation sim, TutorialStep step)
        {
            SimFactory.StepUntil(sim, () => sim.TutorialWaiting, 1000);
            Assert.IsTrue(sim.TutorialWaiting);
            Assert.AreEqual(step, sim.TutorialStep);
        }

        [Test]
        public void AT_A109_Tutorial_SpawnsOneRedAndOneGreen_ThenShowsScore()
        {
            var sim = NewTutorial(out _);
            StepUntilWaiting(sim, TutorialStep.Red);
            Assert.AreEqual(1, sim.Spawner.Alive.Count);
            Assert.AreEqual(LightColor.Red, sim.Spawner.Alive[0].Color);
            Assert.AreEqual(sim.Height.Lane, sim.Spawner.Alive[0].Lane);
            Assert.IsTrue(sim.TryActivateLight(LightColor.Red));

            StepUntilWaiting(sim, TutorialStep.SwitchHeight);
            Assert.AreEqual(1, sim.Score.KillScore);
            Assert.AreEqual(1, sim.Spawner.Alive.Count);
            Assert.AreEqual(LightColor.Green, sim.Spawner.Alive[0].Color);
            Assert.AreNotEqual(sim.Height.Lane, sim.Spawner.Alive[0].Lane);
            sim.SwitchHeight();
            Assert.AreEqual(sim.Height.Lane, sim.Spawner.Alive[0].Lane);

            StepUntilWaiting(sim, TutorialStep.Green);
            Assert.IsTrue(sim.TryActivateLight(LightColor.Green));

            StepUntilWaiting(sim, TutorialStep.Score);
            Assert.AreEqual(2, sim.Score.KillScore);
            Assert.AreEqual(0, sim.Spawner.Alive.Count);
            Assert.AreEqual(GameBalance.PlayerLives, sim.Life.Lives);
            Assert.AreEqual(0f, sim.Distance.DistancePixels);
        }

        [Test]
        public void AT_A110_Tutorial_WaitsForTheRequestedKeyOnly()
        {
            var sim = NewTutorial(out _);
            Assert.IsFalse(sim.TryActivateLight(LightColor.Red), "還沒停下來時不收");
            StepUntilWaiting(sim, TutorialStep.Red);
            float x = sim.Spawner.Alive[0].X;

            Assert.IsFalse(sim.TryActivateLight(LightColor.Green));
            Lane lane = sim.Height.Lane;
            sim.SwitchHeight();
            Assert.AreEqual(lane, sim.Height.Lane);
            for (int i = 0; i < 600; i++)
            {
                Assert.AreEqual(0f, sim.Step());
            }

            Assert.AreEqual(x, sim.Spawner.Alive[0].X);
            Assert.AreEqual(TutorialStep.Red, sim.TutorialStep);
            Assert.AreEqual(GameBalance.PlayerLives, sim.Life.Lives);
        }

        [Test]
        public void AT_A111_Tutorial_NeverSavesHighScore_AndRealGameStartsClean()
        {
            var sim = NewTutorial(out MemoryHighScoreRepository repo);
            StepUntilWaiting(sim, TutorialStep.Red);
            sim.TryActivateLight(LightColor.Red);
            StepUntilWaiting(sim, TutorialStep.SwitchHeight);
            sim.SwitchHeight();

            sim.Pause();
            Assert.IsTrue(sim.IsPaused);
            sim.Resume();
            sim.SaveHighScore();
            sim.ReturnToMenu();
            Assert.AreEqual(0, repo.SaveCalls);

            sim.StartTutorial();
            StepUntilWaiting(sim, TutorialStep.Red);
            sim.StartNew();
            Assert.AreEqual(GamePhase.Playing, sim.Phase);
            Assert.AreEqual(0, sim.Score.Total);
            Assert.AreEqual(Lane.Low, sim.Height.Lane);
            Assert.AreEqual(0, sim.Spawner.Alive.Count);
            Assert.Greater(sim.Step(), 0f);
        }

        [Test]
        public void AT_A112_Tutorial_TextDiffersPerPlatform()
        {
            string phone = TutorialView.Tip(true, false);
            string desktop = TutorialView.Tip(false, false);
            string web = TutorialView.Tip(false, true);
            CollectionAssert.AllItemsAreUnique(new[] { phone, desktop, web, TutorialView.Tip(true, true) });
            StringAssert.Contains("「換高」", TutorialView.Message(TutorialStep.SwitchHeight, true, true));
            StringAssert.Contains("空白鍵", TutorialView.Message(TutorialStep.SwitchHeight, true, false));
            StringAssert.Contains(ColorKeySettings.KeyName(PadKey.Red), TutorialView.Message(TutorialStep.Red, true, false));
        }
    }
}
