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
            var root = new GameObject("Player");
            try
            {
                var motor = root.AddComponent<PlayerMotor>();
                SpriteRenderer blade = AddRenderer(root, "Blade");
                SpriteRenderer slash = AddRenderer(root, "Slash");
                motor.Configure(blade, slash);

                foreach (LightColor light in new[] { LightColor.Red, LightColor.Green })
                {
                    motor.Apply(new Vector2(-230f, 50f), light);
                    Assert.IsTrue(slash.enabled);
                    Assert.AreEqual(Palette.Of(light), slash.color);
                    Assert.AreEqual(Palette.Of(light), blade.color);
                }

                motor.Apply(new Vector2(-230f, -90f), LightColor.None);
                Assert.IsFalse(slash.enabled);
                Assert.AreEqual(Palette.PlayerFill, blade.color);
                Assert.AreEqual(new Vector3(-230f, -90f, 0f), root.transform.position);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static SpriteRenderer AddRenderer(GameObject root, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root.transform, false);
            return child.AddComponent<SpriteRenderer>();
        }
    }
}
