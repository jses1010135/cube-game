using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace CubeRhythm.Tests
{
    public class SlashMotionTests
    {
        private static void Fade(LightSignalController light)
        {
            for (int i = 0; i < GameBalance.LightSimFrames; i++)
            {
                light.DecayOneStep();
            }
        }

        [Test]
        public void AT_A128_Slash_RotatesThreeMotions()
        {
            var light = new LightSignalController();
            foreach (SlashMotion expected in new[] { SlashMotion.Down, SlashMotion.Up, SlashMotion.Side, SlashMotion.Down })
            {
                Assert.IsTrue(light.TryActivateLight(LightColor.Red));
                Assert.IsFalse(light.TryActivateLight(LightColor.Green), "燈亮時多按不算");
                Assert.AreEqual(expected, light.Motion);
                Fade(light);
            }

            light.Reset();
            light.TryActivateLight(LightColor.Green);
            Assert.AreEqual(SlashMotion.Down, light.Motion);
        }

        [Test]
        public void AT_A129_Slash_AnimationFollowsTheLight()
        {
            var light = new LightSignalController();
            light.TryActivateLight(LightColor.Red);
            for (int remaining = 15; remaining > 0; remaining--)
            {
                Assert.AreEqual(remaining, light.FramesRemaining);
                Assert.AreEqual((15 - remaining) / 3, light.AnimationFrame);
                light.DecayOneStep();
            }

            Assert.AreEqual(LightColor.None, light.Color);
        }

        [Test]
        public void AT_A130_Teleport_RestartsAtTheLatestPosition()
        {
            var root = new GameObject("Controller");
            PlayerMotor motor = PlayerFactory.New(out PlayerFactory.Renderers views);
            try
            {
                PlayfieldLayout layout = SimFactory.Layout();
                var controller = root.AddComponent<GameSessionController>();
                controller.Configure(layout, null, motor, null, null, null);
                controller.StartNew();
                Assert.IsFalse(views.Flash.enabled, "開局不播");

                controller.SwitchHeight();
                Assert.AreEqual(layout.highY, motor.transform.position.y);
                Assert.AreEqual(layout.lowY, views.Ghost.transform.position.y);
                Assert.AreEqual(layout.highY, views.Flash.transform.position.y);
                motor.Animate(0.06f);
                Assert.AreEqual("flash_1", views.Flash.sprite.name);

                controller.SwitchHeight();
                Assert.AreEqual(layout.lowY, motor.transform.position.y);
                Assert.AreEqual(layout.highY, views.Ghost.transform.position.y);
                Assert.AreEqual("flash_0", views.Flash.sprite.name);
                Assert.AreEqual("ghost_0", views.Ghost.sprite.name);

                motor.Animate(0.16f);
                Assert.IsFalse(views.Flash.enabled);
                Assert.IsFalse(views.Ghost.enabled);

                controller.SwitchHeight();
                controller.StartNew();
                Assert.IsFalse(views.Flash.enabled, "重來不播");
                Assert.IsFalse(views.Ghost.enabled);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(motor.gameObject);
            }
        }
    }
}
