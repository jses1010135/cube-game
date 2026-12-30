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
                var outline = new GameObject("Outline").AddComponent<SpriteRenderer>();
                var fill = new GameObject("Fill").AddComponent<SpriteRenderer>();
                outline.transform.SetParent(root.transform, false);
                fill.transform.SetParent(root.transform, false);
                view.Configure(outline, fill, null, null, null);

                view.Apply(new BossRuntime { Id = 1, TelegraphColor = LightColor.Green, Motion = motion }, 50f, 1f);

                Assert.AreEqual(showsColor ? Palette.Green : Palette.NeutralStroke, outline.color);
                Assert.AreEqual(showsColor ? Palette.Green : Palette.EnemyFill, fill.color);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
