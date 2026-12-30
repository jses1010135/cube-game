using System;
using System.Collections.Generic;
using CubeRhythm.Application;
using CubeRhythm.Contracts;
using CubeRhythm.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace CubeRhythm.Tests
{
    public class SoundCueTests
    {
        private static GameSimulation NewSim(out List<SoundCue> cues)
        {
            var sim = SimFactory.NewSim(out _, out _);
            var heard = new List<SoundCue>();
            sim.SoundCued += heard.Add;
            cues = heard;
            return sim;
        }

        [Test]
        public void AT_A113_SlashCue_OnlyWhenLightIsAccepted()
        {
            var sim = NewSim(out List<SoundCue> cues);
            sim.TryActivateLight(LightColor.Red);
            sim.TryActivateLight(LightColor.Green);
            CollectionAssert.AreEqual(new[] { SoundCue.Slash }, cues);

            sim.Pause();
            sim.TryActivateLight(LightColor.Red);
            Assert.AreEqual(1, cues.Count);
        }

        [Test]
        public void AT_A114_MobCues_KillWhenBlocked_HurtWhenHit()
        {
            var sim = NewSim(out List<SoundCue> cues);
            SimFactory.PlaceMob(sim, Lane.High, LightColor.Red, sim.Layout.playerX);
            sim.Step();
            Assert.IsEmpty(cues, "閃躲沒有音效");

            SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, sim.Layout.playerX);
            sim.Step();
            CollectionAssert.AreEqual(new[] { SoundCue.PlayerHurt }, cues, "被撞到只有受傷音效");

            cues.Clear();

            sim.TryActivateLight(LightColor.Red);
            SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, sim.Layout.playerX);
            sim.Step();
            CollectionAssert.AreEqual(new[] { SoundCue.Slash, SoundCue.MobKillRed }, cues);

            SimFactory.StepUntil(sim, () => sim.Light.Color == LightColor.None, 60);
            cues.Clear();
            sim.TryActivateLight(LightColor.Green);
            SimFactory.PlaceMob(sim, Lane.Low, LightColor.Green, sim.Layout.playerX);
            sim.Step();
            CollectionAssert.AreEqual(new[] { SoundCue.Slash, SoundCue.MobKillGreen }, cues);
        }

        [Test]
        public void AT_A118_DeathCue_ReplacesHurtOnLastLife()
        {
            var sim = NewSim(out List<SoundCue> cues);
            for (int i = 0; i < 3; i++)
            {
                SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, sim.Layout.playerX);
                sim.Step();
            }

            Assert.AreEqual(GamePhase.Result, sim.Phase);
            CollectionAssert.AreEqual(new[] { SoundCue.PlayerHurt, SoundCue.PlayerHurt, SoundCue.PlayerDeath }, cues);
        }

        [Test]
        public void AT_A115_BossCues_DashHitDefeat()
        {
            var sim = NewSim(out List<SoundCue> cues);
            SimFactory.StepUntil(sim, () => sim.Phase == GamePhase.Boss, 5000);
            BossRuntime boss = sim.Boss.Runtime;
            boss.Lane = sim.Height.Lane;
            boss.Hp = 2;

            SimFactory.StepUntil(sim, () => boss.Motion == BossMotion.Dash, 60);
            sim.Step();
            CollectionAssert.AreEqual(new[] { SoundCue.BossDash }, cues, "一次衝刺只響一次");

            sim.TryActivateLight(boss.TelegraphColor);
            SimFactory.StepUntil(sim, () => boss.Motion == BossMotion.Return, 60);
            CollectionAssert.AreEqual(new[] { SoundCue.BossDash, SoundCue.Slash, SoundCue.BossHit }, cues);

            cues.Clear();
            SimFactory.StepUntil(sim, () => boss.Motion == BossMotion.Dash, 300);
            boss.Lane = sim.Height.Lane;
            sim.TryActivateLight(boss.TelegraphColor);
            SimFactory.StepUntil(sim, () => sim.Phase == GamePhase.Playing, 60);
            CollectionAssert.AreEqual(new[] { SoundCue.BossDash, SoundCue.Slash, SoundCue.BossDefeat }, cues);
        }

        [Test]
        public void AT_A117_HurtCue_WhenBossHitsPlayer()
        {
            var sim = NewSim(out List<SoundCue> cues);
            SimFactory.StepUntil(sim, () => sim.Phase == GamePhase.Boss, 5000);
            BossRuntime boss = sim.Boss.Runtime;
            boss.Lane = sim.Height.Lane;
            cues.Clear();
            SimFactory.StepUntil(sim, () => boss.Motion == BossMotion.Return, 120);
            CollectionAssert.AreEqual(new[] { SoundCue.BossDash, SoundCue.PlayerHurt }, cues);
        }

        [Test]
        public void AT_A116_EveryCueHasAClip_AndSoundIsOnByDefault()
        {
            foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue)))
            {
                AudioClip clip = SoundView.Load(cue);
                Assert.IsNotNull(clip, cue.ToString());
                Assert.Less(clip.length, 2.5f);
            }

            bool had = PlayerPrefs.HasKey(SoundView.PrefsKey);
            int old = PlayerPrefs.GetInt(SoundView.PrefsKey);
            try
            {
                PlayerPrefs.DeleteKey(SoundView.PrefsKey);
                Assert.IsTrue(SoundView.IsOn);
                SoundView.IsOn = false;
                Assert.IsFalse(SoundView.IsOn);
                StringAssert.Contains("關", SoundView.ButtonLabel());
            }
            finally
            {
                if (had) PlayerPrefs.SetInt(SoundView.PrefsKey, old);
                else PlayerPrefs.DeleteKey(SoundView.PrefsKey);
                PlayerPrefs.Save();
            }
        }
    }
}
