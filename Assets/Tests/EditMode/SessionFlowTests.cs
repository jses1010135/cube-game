using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace CubeRhythm.Tests
{
    public class SessionFlowTests
    {
        private static void ForceBossDefeatSetup(GameSimulation sim, LightColor color)
        {
            BossRuntime b = sim.Boss.Runtime;
            b.Lane = sim.Height.Lane;
            b.Hp = 1;
            b.Motion = BossMotion.Dash;
            b.X = sim.Layout.playerX;
            b.TelegraphColor = color;
            sim.Collision.ResetContacts();
            Assert.IsTrue(sim.TryActivateLight(color));
        }

        [Test]
        public void AT_A73_CrossingKilometer_StartsBossFreezesAndClears()
        {
            var sim = SimFactory.NewSim(out _, out _);
            int steps = SimFactory.StepUntil(sim, () => sim.Phase == GamePhase.Boss, 5000);
            Assert.Less(steps, 5000);
            Assert.AreEqual(GamePhase.Boss, sim.Phase);
            Assert.IsTrue(sim.Speed.IsFrozen);
            Assert.AreEqual(sim.Speed.SpeedQuantum, sim.Speed.FrozenSpeedQuantum);
            Assert.AreEqual(0, sim.Spawner.Alive.Count);
            Assert.AreEqual(0, sim.Score.KillScore);
            Assert.AreEqual(100, sim.Score.DistanceScore);
            Assert.IsTrue(sim.Boss.IsActive);
            Assert.AreEqual(1, sim.Boss.SpawnIndex);

            int quantum = sim.Speed.SpeedQuantum;
            sim.Step();
            Assert.AreEqual(100, sim.Score.DistanceScore);
            Assert.AreEqual(quantum, sim.Speed.SpeedQuantum);
            Assert.AreEqual(0, sim.Spawner.Alive.Count);
        }

        [Test]
        public void AT_A73b_MobsExistBeforeBoss()
        {
            var sim = SimFactory.NewSim(out _, out _);
            SimFactory.StepUntil(sim, () => sim.Spawner.Alive.Count == 2, 2000);
            Assert.AreEqual(2, sim.Spawner.Alive.Count);
            SimFactory.StepUntil(sim, () => sim.Phase == GamePhase.Boss, 5000);
            Assert.AreEqual(0, sim.Spawner.Alive.Count);
        }

        [Test]
        public void AT_A74_to_A77_QueuedBossThenSuppression()
        {
            var sim = SimFactory.NewSim(out _, out _);
            SimFactory.StepUntil(sim, () => sim.Phase == GamePhase.Boss, 5000);

            // AT-A74：戰鬥中幾何距離不增加，因此不會再跨公里、不會欠戰。
            float pixelsAtBoss = sim.Distance.DistancePixels;
            for (int i = 0; i < 60; i++) sim.Step();
            Assert.AreEqual(pixelsAtBoss, sim.Distance.DistancePixels);
            Assert.AreEqual(0, sim.QueuedBosses);
            Assert.AreEqual(1, sim.Boss.SpawnIndex);
            Assert.IsTrue(sim.Speed.IsFrozen);
            Assert.AreEqual(100, sim.Score.DistanceScore);

            // AT-A76：沒有欠戰時擊敗 → 解凍、恢復距離分、0.25 公里抑制。
            ForceBossDefeatSetup(sim, LightColor.Green);
            int killBefore = sim.Score.KillScore;
            sim.Step();
            Assert.AreEqual(killBefore + 5, sim.Score.KillScore);
            Assert.AreEqual(GamePhase.Playing, sim.Phase);
            Assert.IsFalse(sim.Speed.IsFrozen);
            Assert.IsFalse(sim.Boss.IsActive);
            Assert.IsFalse(sim.Distance.DistanceScorePaused);
            Assert.AreEqual(sim.Distance.DistancePixels + GameBalance.PixelsBeforeMobsResume, sim.Spawner.MobResumeAtPixels, 0.01f);

            int quantum = sim.Speed.SpeedQuantum;
            int distanceScore = sim.Score.DistanceScore;
            sim.Step();
            Assert.AreEqual(quantum + 1, sim.Speed.SpeedQuantum);
            SimFactory.StepUntil(sim, () => sim.Score.DistanceScore > distanceScore, 40);
            Assert.Greater(sim.Score.DistanceScore, distanceScore);

            // AT-A77：抑制距離內不生成；之後可以生成。
            float resumeAt = sim.Spawner.MobResumeAtPixels;
            while (sim.Distance.DistancePixels < resumeAt)
            {
                sim.Step();
                Assert.AreEqual(GamePhase.Playing, sim.Phase);
                if (sim.Distance.DistancePixels < resumeAt)
                {
                    Assert.AreEqual(0, sim.Spawner.Alive.Count);
                }
            }

            int spawnSteps = SimFactory.StepUntil(sim, () => sim.Spawner.Alive.Count > 0, 10);
            Assert.Less(spawnSteps, 10);
        }

        [Test]
        public void AT_A78_DeathEntersResultSavesOnceAndStopsClock()
        {
            var sim = SimFactory.NewSim(out _, out MemoryHighScoreRepository repo);
            for (int i = 0; i < 2; i++)
            {
                SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, sim.Layout.playerX);
                sim.Step();
            }

            Assert.AreEqual(1, sim.Life.Lives);
            SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, sim.Layout.playerX);

            var clock = new SimClock();
            int steps = clock.Consume(10f / 60f, () =>
            {
                sim.Step();
                return sim.Phase != GamePhase.Result;
            });

            Assert.AreEqual(1, steps);
            Assert.AreEqual(GamePhase.Result, sim.Phase);
            Assert.AreEqual(0, sim.Life.Lives);
            Assert.AreEqual(1, repo.SaveCalls);
            Assert.AreEqual(sim.Score.Total, repo.Stored);
            Assert.AreEqual(0f, sim.Step());
            Assert.AreEqual(1, repo.SaveCalls);
        }

        [Test]
        public void AT_A79_StartNew_ResetsSessionButKeepsHighScore()
        {
            var sim = SimFactory.NewSim(out _, out MemoryHighScoreRepository repo);
            repo.Stored = 50;
            for (int i = 0; i < 300; i++) sim.Step();
            SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, sim.Layout.playerX);
            sim.Step();
            Assert.AreEqual(2, sim.Life.Lives);
            Assert.Greater(sim.Score.Total, 0);

            sim.StartNew();
            Assert.AreEqual(3, sim.Life.Lives);
            Assert.AreEqual(0, sim.Score.Total);
            Assert.AreEqual(6000, sim.Speed.SpeedQuantum);
            Assert.AreEqual(0, sim.Distance.DistanceQuantum);
            Assert.AreEqual(GamePhase.Playing, sim.Phase);
            Assert.AreEqual(0, sim.Spawner.Alive.Count);
            Assert.IsFalse(sim.Boss.IsActive);
            Assert.AreEqual(LightColor.None, sim.Light.Color);
            Assert.AreEqual(Lane.Low, sim.Height.Lane);
            Assert.AreEqual(50, repo.Load());
        }

        [Test]
        public void AT_A81_PureKilometer_Is100DistancePoints()
        {
            var sim = SimFactory.NewSim(out _, out _);
            SimFactory.StepUntil(sim, () => sim.Distance.DistanceQuantum >= SimQuantum.Kilometer, 5000);
            Assert.AreEqual(100, sim.Score.DistanceScore);
        }

        [Test]
        public void AT_A82_DuringBoss_DistanceGrowsScoreDoesNot()
        {
            var sim = SimFactory.NewSim(out _, out _);
            SimFactory.StepUntil(sim, () => sim.Phase == GamePhase.Boss, 5000);
            int score = sim.Score.DistanceScore;
            float pixels = sim.Distance.DistancePixels;
            for (int i = 0; i < 60; i++) sim.Step();
            Assert.AreEqual(score, sim.Score.DistanceScore);
            Assert.AreEqual(pixels, sim.Distance.DistancePixels);
        }

        [Test]
        public void AT_A83_TwoHitsInOneStep_DiesOnce()
        {
            var sim = SimFactory.NewSim(out _, out _);
            int died = 0;
            sim.Life.Died += () => died++;
            sim.Life.LoseOne();
            Assert.AreEqual(2, sim.Life.Lives);
            SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, sim.Layout.playerX);
            SimFactory.PlaceMob(sim, Lane.Low, LightColor.Green, sim.Layout.playerX + 10f);
            sim.Step();
            Assert.AreEqual(0, sim.Life.Lives);
            Assert.AreEqual(1, died);
            Assert.AreEqual(GamePhase.Result, sim.Phase);
        }

        [Test]
        public void AT_A84_StepNeverSkipsARectangle()
        {
            PlayfieldLayout layout = SimFactory.Layout();
            float mobStep = GameBalance.SpeedMax * GameBalance.MobSpeedMultiplier;
            float bossStep = GameBalance.SpeedMax * GameBalance.BossDashMultiplier;
            Assert.Less(mobStep, layout.MobHalfWidth + layout.PlayerHalfWidth);
            Assert.Less(bossStep, layout.BossHalfWidth + layout.PlayerHalfWidth);
            Assert.AreEqual(140f, layout.highY - layout.lowY);
            Assert.Less(layout.bossSize.y, layout.highY - layout.lowY);
        }

        [Test]
        public void AT_A85_ResultIgnoresInput()
        {
            var sim = SimFactory.NewSim(out _, out _);
            for (int i = 0; i < 3; i++)
            {
                SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, sim.Layout.playerX);
                sim.Step();
            }

            Assert.AreEqual(GamePhase.Result, sim.Phase);
            Lane lane = sim.Height.Lane;
            sim.SwitchHeight();
            Assert.AreEqual(lane, sim.Height.Lane);
            Assert.IsFalse(sim.TryActivateLight(LightColor.Red));
            Assert.AreEqual(LightColor.None, sim.Light.Color);
        }

        [Test]
        public void KillScoreAddedForBlockedMob()
        {
            var sim = SimFactory.NewSim(out _, out _);
            MobState mob = SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, sim.Layout.playerX);
            sim.TryActivateLight(LightColor.Red);
            int before = sim.Score.KillScore;
            sim.Step();
            Assert.AreEqual(before + 1, sim.Score.KillScore);
            foreach (MobState alive in sim.Spawner.Alive)
            {
                Assert.AreNotEqual(mob.Id, alive.Id, "被格擋的小怪必須立刻消滅");
            }

            Assert.AreEqual(3, sim.Life.Lives);
        }

        [Test]
        public void DodgedMobBouncesAtCameraRight()
        {
            var sim = SimFactory.NewSim(out _, out _);
            MobState mob = SimFactory.PlaceMob(sim, Lane.High, LightColor.Red, sim.Layout.playerX + 60f);
            float playerX = sim.Layout.playerX;

            // 閃躲穿過後仍朝左，直到鏡頭左緣才折返。
            SimFactory.StepUntil(sim, () => mob.X < playerX - 100f, 400);
            Assert.AreEqual(MobHeading.Left, mob.Heading);

            // 左緣折返朝右，仍留場且不計分。
            int steps = SimFactory.StepUntil(
                sim,
                () => mob.Heading == MobHeading.Right && mob.X - sim.Layout.MobHalfWidth <= sim.CameraLeft + 0.01f,
                2000);
            Assert.Less(steps, 2000);
            Assert.AreEqual(sim.CameraLeft, mob.X - sim.Layout.MobHalfWidth, 0.01f);
            Assert.IsTrue(System.Linq.Enumerable.Contains(sim.Spawner.Alive, mob));
            Assert.AreEqual(0, sim.Score.KillScore);
            Assert.AreEqual(3, sim.Life.Lives);
        }

        [Test]
        public void AT_A88_PausedStepDoesNothing()
        {
            var sim = SimFactory.NewSim(out _, out _);
            for (int i = 0; i < 30; i++) sim.Step();
            MobState mob = SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, sim.Layout.playerX + 200f);

            int pauseEvents = 0;
            bool lastPaused = false;
            sim.PauseChanged += paused => { pauseEvents++; lastPaused = paused; };

            float mobX = mob.X;
            float distance = sim.Distance.DistancePixels;
            float speed = sim.Speed.CurrentSpeed;
            int total = sim.Score.Total;

            sim.Pause();
            Assert.IsTrue(sim.IsPaused);
            Assert.AreEqual(1, pauseEvents);
            Assert.IsTrue(lastPaused);

            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(0f, sim.Step());
            }

            Assert.AreEqual(mobX, mob.X);
            Assert.AreEqual(distance, sim.Distance.DistancePixels);
            Assert.AreEqual(speed, sim.Speed.CurrentSpeed);
            Assert.AreEqual(total, sim.Score.Total);
            Assert.AreEqual(GamePhase.Playing, sim.Phase);

            sim.Pause();
            Assert.AreEqual(1, pauseEvents, "重複 Pause 不重複廣播");
        }

        [Test]
        public void AT_A89_PausedIgnoresInput_ResumeRestores()
        {
            var sim = SimFactory.NewSim(out _, out _);
            sim.Pause();

            Lane lane = sim.Height.Lane;
            sim.SwitchHeight();
            Assert.AreEqual(lane, sim.Height.Lane);
            Assert.IsFalse(sim.TryActivateLight(LightColor.Red));
            Assert.AreEqual(LightColor.None, sim.Light.Color);

            sim.Resume();
            Assert.IsFalse(sim.IsPaused);
            sim.SwitchHeight();
            Assert.AreNotEqual(lane, sim.Height.Lane);
            Assert.IsTrue(sim.TryActivateLight(LightColor.Red));
            Assert.AreEqual(LightColor.Red, sim.Light.Color);
            Assert.Greater(sim.Step(), 0f);
        }

        [Test]
        public void AT_A90_PauseIgnoredInResult_StartNewClearsPause()
        {
            var sim = SimFactory.NewSim(out _, out _);
            for (int i = 0; i < 3; i++)
            {
                SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, sim.Layout.playerX);
                sim.Step();
            }

            Assert.AreEqual(GamePhase.Result, sim.Phase);
            sim.Pause();
            Assert.IsFalse(sim.IsPaused, "Result 中暫停無效");

            // 遊玩中暫停後重新開始，暫停旗標必須清除。
            sim.StartNew();
            sim.Pause();
            Assert.IsTrue(sim.IsPaused);
            bool? last = null;
            sim.PauseChanged += paused => last = paused;
            sim.StartNew();
            Assert.IsFalse(sim.IsPaused);
            Assert.AreEqual(false, last);
            Assert.Greater(sim.Step(), 0f);
        }

        [Test]
        public void AT_A91_ResumeCountdown_Shows3Then2Then1()
        {
            var sim = SimFactory.NewSim(out _, out _);
            sim.Pause();
            float distance = sim.Distance.DistancePixels;
            var shown = new System.Collections.Generic.List<int>();
            sim.ResumeCountdownChanged += seconds => shown.Add(seconds);

            sim.BeginResumeCountdown();
            Assert.AreEqual(3, sim.ResumeCountdownShown);
            Assert.IsTrue(sim.IsPaused);
            sim.BeginResumeCountdown();
            Assert.AreEqual(GameBalance.ResumeCountdownSeconds, sim.ResumeCountdownRemaining, 0.001f);

            sim.TickResumeCountdown(1f);
            Assert.AreEqual(2, sim.ResumeCountdownShown);
            Assert.AreEqual(0f, sim.Step());
            sim.TickResumeCountdown(1f);
            Assert.AreEqual(1, sim.ResumeCountdownShown);
            sim.TickResumeCountdown(1f);
            Assert.AreEqual(0, sim.ResumeCountdownShown);
            Assert.IsFalse(sim.IsPaused);
            Assert.AreEqual(distance, sim.Distance.DistancePixels);
            Assert.Greater(sim.Step(), 0f);
            CollectionAssert.AreEqual(new[] { 3, 2, 1, 0 }, shown);
        }

        [Test]
        public void AT_A92_ReturnToMenu_StopsAndKeepsHighScore()
        {
            var sim = SimFactory.NewSim(out _, out MemoryHighScoreRepository repo);
            sim.Score.AddDistance(10);
            sim.Pause();
            sim.ReturnToMenu();
            Assert.AreEqual(GamePhase.Menu, sim.Phase);
            Assert.IsFalse(sim.IsPaused);
            Assert.AreEqual(0f, sim.Step());
            sim.SwitchHeight();
            Assert.AreEqual(Lane.Low, sim.Height.Lane);
            Assert.AreEqual(10, repo.Stored);
            sim.StartNew();
            Assert.AreEqual(10, repo.Stored);
            Assert.AreEqual(GamePhase.Playing, sim.Phase);
            Assert.Greater(sim.Step(), 0f);
        }
    }
}
