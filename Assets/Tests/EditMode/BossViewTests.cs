using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace CubeRhythm.Tests
{
    public class BossViewTests
    {
        [TestCase(BossMotion.Telegraph, true)]
        [TestCase(BossMotion.Dash, true)]
        [TestCase(BossMotion.Return, false)]
        [TestCase(BossMotion.Cooldown, false)]
        public void AT_A107_BossView_ShowsColorOnlyBeforeAndDuringDash(BossMotion motion, bool showsColor)
        {
            var root = new GameObject("Boss");
            try
            {
                var view = root.AddComponent<BossView>();
                var body = root.AddComponent<SpriteRenderer>();
                view.Configure(body, PlayerFactory.Frames("boss", 9));

                view.Apply(new BossRuntime { Id = 1, TelegraphColor = LightColor.Green, Motion = motion }, 50f, 1f);

                // 每種外形 3 張：灰、紅、綠。預設外形是第一種。
                Assert.AreEqual(showsColor ? "boss_2" : "boss_0", body.sprite.name);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
