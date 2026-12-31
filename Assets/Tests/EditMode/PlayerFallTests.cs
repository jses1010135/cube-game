using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace CubeRhythm.Tests
{
    public class PlayerFallTests
    {
        [Test]
        public void AT_A131_Fall_HitsThenTumblesOffScreen()
        {
            PlayerMotor motor = PlayerFactory.New(out PlayerFactory.Renderers views);
            try
            {
                PlayfieldLayout layout = SimFactory.Layout();
                var light = new LightSignalController();
                light.TryActivateLight(LightColor.Red);
                // 從較高的跑道掉下去要最久。
                var from = new Vector2(layout.playerX, layout.highY);
                motor.Apply(from, light, false);

                motor.PlayFall();
                Assert.IsTrue(motor.IsFalling);
                Assert.IsFalse(views.Slash.enabled);
                Assert.IsTrue(views.Flash.enabled, "命中閃光");
                Assert.IsFalse(views.Ghost.enabled);
                motor.Animate(0.1f);
                Assert.AreEqual((Vector3)from, motor.transform.position, "命中時停住");
                Assert.AreEqual("fall_0", views.Body.sprite.name);

                motor.Animate(0.15f);
                Assert.Less(motor.transform.position.x, from.x, "往後飛");
                Assert.AreEqual("fall_1", views.Body.sprite.name);

                motor.Animate(PlayerMotor.FallSeconds - 0.26f);
                Assert.IsTrue(motor.IsFalling);
                // 圖高 144 單位，中心低於下緣 72 以上才算完全離開。
                Assert.Less(motor.transform.position.y, -270f - 72f);
                motor.Animate(0.02f);
                Assert.IsFalse(motor.IsFalling);
                Assert.IsFalse(views.Body.enabled);
            }
            finally
            {
                Object.DestroyImmediate(motor.gameObject);
            }
        }

        [Test]
        public void AT_A132_Fall_StartsOnDeathAndClearsOnRestart()
        {
            var root = new GameObject("Controller");
            PlayerMotor motor = PlayerFactory.New(out PlayerFactory.Renderers views);
            try
            {
                PlayfieldLayout layout = SimFactory.Layout();
                var controller = root.AddComponent<GameSessionController>();
                controller.Configure(layout, null, motor, null, null, null);
                controller.StartNew();
                Assert.IsFalse(controller.PlayerFalling);

                while (controller.Simulation.Life.Lives > 1)
                {
                    controller.Simulation.Life.LoseOne();
                }

                SimFactory.PlaceMob(controller.Simulation, Lane.Low, LightColor.Red, layout.playerX);
                controller.Tick(1f / 60f);
                Assert.AreEqual(GamePhase.Result, controller.Phase);
                Assert.IsTrue(controller.PlayerFalling);

                controller.StartTakeoff(false);
                Assert.IsFalse(controller.PlayerFalling);
                Assert.IsTrue(views.Body.enabled);
                Assert.AreEqual(layout.roofY, motor.transform.position.y);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(motor.gameObject);
            }
        }
    }
}
