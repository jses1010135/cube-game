using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace CubeRhythm.Tests
{
    public class HealTests
    {
        [Test]
        public void AT_A133_EverySecondKill_HealsOneUpToFull()
        {
            var life = new LifeService();
            int healed = 0;
            life.Healed += () => healed++;
            life.LoseOne();
            life.LoseOne();
            life.CountMobKills(1);
            Assert.AreEqual(1, life.Lives, "第一隻不回");
            life.CountMobKills(1);
            Assert.AreEqual(2, life.Lives);
            life.CountMobKills(2);
            Assert.AreEqual(3, life.Lives, "同一步擊殺兩隻");
            life.CountMobKills(2);
            Assert.AreEqual(3, life.Lives, "不超過 3 命");
            Assert.AreEqual(2, healed);

            // 重來會清掉累計的擊殺。
            life.CountMobKills(1);
            life.Reset();
            life.LoseOne();
            life.CountMobKills(1);
            Assert.AreEqual(2, life.Lives);

            life.LoseOne();
            life.LoseOne();
            life.CountMobKills(2);
            Assert.AreEqual(0, life.Lives, "陣亡後不復活");
        }

        [Test]
        public void AT_A140_HitRestartsHealCount()
        {
            GameSimulation sim = SimFactory.NewSim(out _, out _);
            float x = SimFactory.Layout().playerX;

            // 擊殺 → 被撞 → 擊殺：被撞後只殺了一隻，不能回血。
            Kill(sim, x);
            Bump(sim, x);
            Assert.AreEqual(2, sim.Life.Lives);
            Kill(sim, x);
            Assert.AreEqual(2, sim.Life.Lives, "撞擊前的擊殺不算");

            // 連續被撞不會回血，之後仍要殺滿兩隻。
            Bump(sim, x);
            Assert.AreEqual(1, sim.Life.Lives);
            Kill(sim, x);
            Assert.AreEqual(1, sim.Life.Lives);
            Kill(sim, x);
            Assert.AreEqual(2, sim.Life.Lives);
        }

        private static void Kill(GameSimulation sim, float x)
        {
            SimFactory.StepUntil(sim, () => sim.Light.Color == LightColor.None, 60);
            Assert.IsTrue(sim.TryActivateLight(LightColor.Red));
            Contact(sim, x);
        }

        private static void Bump(GameSimulation sim, float x)
        {
            SimFactory.StepUntil(sim, () => sim.Light.Color == LightColor.None, 60);
            Contact(sim, x);
        }

        private static void Contact(GameSimulation sim, float x)
        {
            MobState mob = SimFactory.PlaceMob(sim, sim.Height.Lane, LightColor.Red, x);
            sim.Step();
            CollectionAssert.DoesNotContain(sim.Spawner.Alive, mob, "小怪已消失");
        }

        [Test]
        public void AT_A134_MobKillsHealAndShowRing()
        {
            var root = new GameObject("Controller");
            PlayerMotor motor = PlayerFactory.New(out PlayerFactory.Renderers views);
            try
            {
                PlayfieldLayout layout = SimFactory.Layout();
                var controller = root.AddComponent<GameSessionController>();
                controller.Configure(layout, null, motor, null, null, null);
                controller.StartNew();
                GameSimulation sim = controller.Simulation;
                sim.Life.LoseOne();
                sim.TryActivateLight(LightColor.Red);

                SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, layout.playerX);
                controller.Tick(1f / 60f);
                Assert.AreEqual(2, controller.Lives);
                Assert.IsFalse(views.Heal.enabled);

                SimFactory.PlaceMob(sim, Lane.Low, LightColor.Red, layout.playerX);
                controller.Tick(1f / 60f);
                Assert.AreEqual(3, controller.Lives);
                Assert.IsTrue(views.Heal.enabled);
                Assert.AreEqual("heal_0", views.Heal.sprite.name);

                motor.Animate(0.09f);
                Assert.AreEqual("heal_1", views.Heal.sprite.name);
                motor.Animate(0.5f);
                Assert.IsFalse(views.Heal.enabled);

                motor.PlayHeal();
                controller.StartTakeoff(false);
                Assert.IsFalse(views.Heal.enabled, "重來不留光環");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(motor.gameObject);
            }
        }
    }
}
