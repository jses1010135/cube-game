using System.IO;
using System.Text.RegularExpressions;
using CubeRhythm.Contracts;
using CubeRhythm.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace CubeRhythm.Tests
{
    public class UiFontTests
    {
        /// <summary>直接查字型檔。Font.HasCharacter 會把系統的備用字型也算進去，網頁版沒有備用字型。</summary>
        [Test]
        public void AT_A93_UiFont_HasEveryCharacterTheInterfaceUses()
        {
            Font font = UiFont.Get();
            Assert.IsNotNull(font, "missing Resources/" + UiFont.ResourcePath);
            FontEngine.InitializeFontEngine();
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(font, 24));

            // 介面文字都是程式裡的字串，直接掃原始碼，新增文字時不必改測試。
            int checkedCount = 0;
            string scripts = Path.Combine(UnityEngine.Application.dataPath, "Scripts");
            foreach (string file in Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories))
            {
                string source = Regex.Replace(File.ReadAllText(file), @"//.*", string.Empty);
                foreach (Match literal in Regex.Matches(source, @"""((?:[^""\\]|\\.)*)"""))
                {
                    foreach (char c in literal.Groups[1].Value)
                    {
                        Assert.IsTrue(FontEngine.TryGetGlyphIndex(c, out uint _), "missing glyph: " + c + " in " + Path.GetFileName(file));
                        checkedCount++;
                    }
                }
            }

            Assert.Greater(checkedCount, 500);
        }

        [Test]
        public void AT_A93_UiFont_IsImportedWithoutSmoothing()
        {
            var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(UiFont.Get()));
            Assert.AreEqual(FontRenderingMode.HintedRaster, importer.fontRenderingMode);
        }

        [Test]
        public void AT_A93_Tutorial_LinesFitTheBanner()
        {
            Font font = UiFont.Get();
            foreach (bool touch in new[] { true, false })
            {
                foreach (bool web in new[] { true, false })
                {
                    AssertFits(font, TutorialView.Tip(touch, web));
                }

                foreach (TutorialStep step in System.Enum.GetValues(typeof(TutorialStep)))
                {
                    AssertFits(font, TutorialView.Message(step, true, touch));
                    AssertFits(font, TutorialView.Message(step, false, touch));
                }
            }
        }

        private static void AssertFits(Font font, string line)
        {
            font.RequestCharactersInTexture(line, 24);
            float width = 0f;
            foreach (char c in line)
            {
                font.GetCharacterInfo(c, out CharacterInfo info, 24);
                width += info.advance;
            }

            Assert.Greater(width, 0f);
            Assert.LessOrEqual(width, TutorialView.TextWidth, line);
        }
    }
}
