using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace CubeRhythm.Tests
{
    public class PlayerMotorTests
    {
        [Test]
        public void AT_A106_PlayerMotor_SlashFollowsLight()
        {
            PlayerMotor motor = PlayerFactory.New(out PlayerFactory.Renderers views);
            try
            {
                foreach (LightColor color in new[] { LightColor.Red, LightColor.Green })
                {
                    var light = new LightSignalController();
                    light.TryActivateLight(color);
                    motor.Apply(new Vector2(-230f, 50f), light, false);
                    Assert.IsTrue(views.Slash.enabled);
                    Assert.AreEqual("slash_" + color + "_Down_0", views.Slash.sprite.name);
                    Assert.AreEqual("swing_" + color + "_Down_0", views.Body.sprite.name);

                    // 第 1 格起換收尾姿勢；下一刀換動作。
                    for (int i = 0; i < 14; i++) light.DecayOneStep();
                    motor.Apply(new Vector2(-230f, 50f), light, false);
                    Assert.AreEqual("slash_" + color + "_Down_4", views.Slash.sprite.name);
                    Assert.AreEqual("swing_" + color + "_Down_1", views.Body.sprite.name);
                    light.DecayOneStep();
                    light.TryActivateLight(color);
                    motor.Apply(new Vector2(-230f, 50f), light, false);
                    Assert.AreEqual("slash_" + color + "_Up_0", views.Slash.sprite.name);
                }

                motor.Apply(new Vector2(-230f, -90f), new LightSignalController(), false);
                Assert.IsFalse(views.Slash.enabled);
                StringAssert.StartsWith("air", views.Body.sprite.name);
                Assert.AreEqual(new Vector3(-230f, -90f, 0f), motor.transform.position);

                motor.Apply(new Vector2(-230f, -72f), new LightSignalController(), true);
                StringAssert.StartsWith("idle", views.Body.sprite.name);
            }
            finally
            {
                Object.DestroyImmediate(motor.gameObject);
            }
        }
    }
}
