using System.Collections.Generic;
using CubeRhythm.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace CubeRhythm.Tests
{
    /// <summary>DEC-65。虛擬鍵位置的預設、限制與存檔。</summary>
    public class PadLayoutTests
    {
        private static readonly Vector2 Canvas = new Vector2(960f, 540f);
        private readonly Dictionary<string, float> _backup = new Dictionary<string, float>();

        [SetUp]
        public void BackUpPrefs()
        {
            _backup.Clear();
            foreach (PadKey key in PadLayoutSettings.Keys)
            {
                foreach (string name in new[] { PadLayoutSettings.PrefsKeyX(key), PadLayoutSettings.PrefsKeyY(key) })
                {
                    if (PlayerPrefs.HasKey(name)) _backup[name] = PlayerPrefs.GetFloat(name);
                }
            }

            PadLayoutSettings.ResetToDefault();
        }

        [TearDown]
        public void RestorePrefs()
        {
            PadLayoutSettings.ResetToDefault();
            foreach (KeyValuePair<string, float> pair in _backup) PlayerPrefs.SetFloat(pair.Key, pair.Value);
            PlayerPrefs.Save();
        }

        private static Vector2[] Centers(Vector2 canvas, Rect area)
        {
            var centers = new Vector2[3];
            foreach (PadKey key in PadLayoutSettings.Keys) centers[(int)key] = PadLayoutSettings.CenterOf(key, canvas, area);
            return centers;
        }

        private static void AssertPoint(float x, float y, Vector2 actual)
        {
            Assert.AreEqual(x, actual.x, 0.01f);
            Assert.AreEqual(y, actual.y, 0.01f);
        }

        [Test]
        public void AT_A99_DefaultPositionsMatchLayout()
        {
            Vector2[] c = Centers(Canvas, PadLayoutSettings.Area(Canvas, 0f, 0f, 0f));
            AssertPoint(66f, 250f, c[0]);
            AssertPoint(790f, 118f, c[1]);
            AssertPoint(894f, 118f, c[2]);

            c = Centers(Canvas, PadLayoutSettings.Area(Canvas, 10f, 20f, 15f));
            AssertPoint(76f, 250f, c[0]);
            AssertPoint(770f, 118f, c[1]);
            AssertPoint(874f, 118f, c[2]);

            // DEC-72。紅綠鍵頂部對齊換高鍵底部。
            float bottom = c[0].y - PadLayoutSettings.SizeOf(PadKey.SwitchHeight).y * 0.5f;
            Assert.AreEqual(bottom, c[1].y + PadLayoutSettings.SizeOf(PadKey.Red).y * 0.5f, 0.01f);
            Assert.AreEqual(bottom, c[2].y + PadLayoutSettings.SizeOf(PadKey.Green).y * 0.5f, 0.01f);
        }

        [Test]
        public void AT_A100_KeysStayInAreaAndDetectOverlap()
        {
            Rect area = PadLayoutSettings.Area(Canvas, 10f, 20f, 15f);
            AssertPoint(56f, 57f, PadLayoutSettings.ClampCenter(PadKey.Red, new Vector2(-500f, -500f), area));
            // 上緣停在 HUD 頂欄下面：540 − 56 − 42。
            AssertPoint(894f, 442f, PadLayoutSettings.ClampCenter(PadKey.Red, new Vector2(5000f, 5000f), area));

            Vector2[] c = Centers(Canvas, area);
            foreach (PadKey key in PadLayoutSettings.Keys) Assert.IsFalse(PadLayoutSettings.OverlapsOthers(key, c));
            c[(int)PadKey.Red] = c[(int)PadKey.Green] + new Vector2(-50f, 0f);
            Assert.IsTrue(PadLayoutSettings.OverlapsOthers(PadKey.Red, c));
            Assert.IsFalse(PadLayoutSettings.OverlapsOthers(PadKey.SwitchHeight, c));
        }

        [Test]
        public void AT_A101_SavedPositionsPersistScaleAndReset()
        {
            Rect area = PadLayoutSettings.Area(Canvas, 0f, 0f, 0f);
            Vector2[] saved = { new Vector2(480f, 270f), new Vector2(100f, 100f), new Vector2(240f, 100f) };
            PadLayoutSettings.Save(saved, Canvas);
            Vector2[] c = Centers(Canvas, area);
            for (int i = 0; i < 3; i++) AssertPoint(saved[i].x, saved[i].y, c[i]);

            // 換成較寬的畫布，仍在相同比例的位置。
            var wide = new Vector2(1200f, 540f);
            AssertPoint(600f, 270f, PadLayoutSettings.CenterOf(PadKey.SwitchHeight, wide, PadLayoutSettings.Area(wide, 0f, 0f, 0f)));

            PadLayoutSettings.ResetToDefault();
            AssertPoint(66f, 250f, PadLayoutSettings.CenterOf(PadKey.SwitchHeight, Canvas, area));
        }
    }
}
