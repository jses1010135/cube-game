using CubeRhythm.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace CubeRhythm.Tests
{
    public class UiFontTests
    {
        [Test]
        public void AT_A93_UiFont_HasChineseGlyphs()
        {
            Font font = UiFont.Get();
            Assert.IsNotNull(font, "missing Resources/" + UiFont.ResourcePath);
            foreach (char c in "方塊節奏開始設定返回")
            {
                Assert.IsTrue(font.HasCharacter(c), "missing glyph: " + c);
            }
        }
    }
}
