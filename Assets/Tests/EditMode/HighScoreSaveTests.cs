using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;

namespace CubeRhythm.Tests
{
    /// <summary>DEC-66。還沒死亡就離開時，最高分也要留下來。</summary>
    public class HighScoreSaveTests
    {
        [Test]
        public void AT_A102_Playing_SavesRecordEveryThreeSeconds()
        {
            var sim = SimFactory.NewSim(out _, out MemoryHighScoreRepository repo);
            for (int i = 0; i < GameBalance.HighScoreSaveIntervalSteps - 1; i++) sim.Step();
            Assert.Greater(sim.Score.Total, 0);
            Assert.AreEqual(0, repo.Stored);

            sim.Step();
            Assert.AreEqual(sim.Score.Total, repo.Stored);
            Assert.AreEqual(1, repo.SaveCalls);

            for (int i = 0; i < GameBalance.HighScoreSaveIntervalSteps; i++) sim.Step();
            Assert.AreEqual(sim.Score.Total, repo.Stored);
            Assert.AreEqual(2, repo.SaveCalls);
        }

        [Test]
        public void AT_A103_Pause_SavesOnceAndNeverLowersRecord()
        {
            var sim = SimFactory.NewSim(out _, out MemoryHighScoreRepository repo);
            sim.Score.AddDistance(10);
            sim.Pause();
            sim.Pause();
            Assert.AreEqual(10, repo.Stored);
            Assert.AreEqual(1, repo.SaveCalls);

            repo.Stored = 50;
            sim.Resume();
            sim.Pause();
            sim.ReturnToMenu();
            Assert.AreEqual(50, repo.Stored);
        }

        [Test]
        public void AT_A104_SaveHighScore_WorksWhilePlayingButNotInMenu()
        {
            var sim = SimFactory.NewSim(out _, out MemoryHighScoreRepository repo);
            sim.Score.AddDistance(7);
            sim.SaveHighScore();
            Assert.AreEqual(7, repo.Stored);
            Assert.AreEqual(GamePhase.Playing, sim.Phase);

            sim.ReturnToMenu();
            int calls = repo.SaveCalls;
            sim.SaveHighScore();
            Assert.AreEqual(calls, repo.SaveCalls);
        }
    }
}
