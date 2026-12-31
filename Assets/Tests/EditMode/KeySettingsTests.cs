using System.Collections.Generic;
using CubeRhythm.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Tests
{
    public class KeySettingsTests
    {
        private readonly Dictionary<string, int> _saved = new Dictionary<string, int>();

        /// <summary>測試會改到編輯器自己的設定，先收起來，結束後還原。</summary>
        [SetUp]
        public void SaveSettings()
        {
            _saved.Clear();
            foreach (string key in PrefsKeys())
            {
                if (PlayerPrefs.HasKey(key))
                {
                    _saved[key] = PlayerPrefs.GetInt(key);
                }
            }

            ColorKeySettings.ResetToDefault();
        }

        [TearDown]
        public void RestoreSettings()
        {
            ColorKeySettings.ResetToDefault();
            foreach (KeyValuePair<string, int> pair in _saved)
            {
                PlayerPrefs.SetInt(pair.Key, pair.Value);
            }

            PlayerPrefs.Save();
        }

        private static IEnumerable<string> PrefsKeys()
        {
            yield return ColorKeySettings.LegacyPrefsKey;
            foreach (PadKey action in PadLayoutSettings.Keys)
            {
                yield return ColorKeySettings.PrefsKeyOf(action);
            }
        }

        private static void AssertKeys(KeyCode switchHeight, KeyCode red, KeyCode green)
        {
            Assert.AreEqual(switchHeight, ColorKeySettings.KeyOf(PadKey.SwitchHeight));
            Assert.AreEqual(red, ColorKeySettings.KeyOf(PadKey.Red));
            Assert.AreEqual(green, ColorKeySettings.KeyOf(PadKey.Green));
        }

        [Test]
        public void AT_A135_Keys_DefaultToSpaceAD_AndKeepOldChoice()
        {
            AssertKeys(KeyCode.Space, KeyCode.A, KeyCode.D);
            PlayerPrefs.SetInt(ColorKeySettings.LegacyPrefsKey, 0);
            AssertKeys(KeyCode.Space, KeyCode.LeftArrow, KeyCode.RightArrow);
            PlayerPrefs.SetInt(ColorKeySettings.LegacyPrefsKey, 1);
            AssertKeys(KeyCode.Space, KeyCode.A, KeyCode.D);

            // 壞掉的存檔退回預設，不會變成沒有按鍵。
            PlayerPrefs.SetInt(ColorKeySettings.PrefsKeyOf(PadKey.Red), 99999);
            Assert.AreEqual(KeyCode.A, ColorKeySettings.KeyOf(PadKey.Red));
        }

        [Test]
        public void AT_A136_Keys_RebindSwapsConflictsAndRejectsReserved()
        {
            Assert.IsTrue(ColorKeySettings.TryBind(PadKey.Red, KeyCode.J));
            AssertKeys(KeyCode.Space, KeyCode.J, KeyCode.D);
            Assert.IsTrue(ColorKeySettings.TryBind(PadKey.SwitchHeight, KeyCode.D));
            AssertKeys(KeyCode.D, KeyCode.J, KeyCode.Space);
            Assert.IsTrue(ColorKeySettings.TryBind(PadKey.Red, KeyCode.J), "同一個鍵再設一次");
            AssertKeys(KeyCode.D, KeyCode.J, KeyCode.Space);
            foreach (KeyCode key in new[] { KeyCode.None, KeyCode.Escape, KeyCode.LeftControl, KeyCode.LeftCommand, KeyCode.Tab, KeyCode.F5, KeyCode.Mouse0 })
            {
                Assert.IsFalse(ColorKeySettings.TryBind(PadKey.Red, key), key.ToString());
            }

            AssertKeys(KeyCode.D, KeyCode.J, KeyCode.Space);
            Assert.AreEqual("空白鍵\n綠", ColorKeySettings.Hint(PadKey.Green));
            ColorKeySettings.ResetToDefault();
            AssertKeys(KeyCode.Space, KeyCode.A, KeyCode.D);
        }

        [Test]
        public void AT_A137_KeyEditor_WaitsForOneKey()
        {
            var go = new GameObject("Keys");
            try
            {
                var labels = new Text[3];
                for (int i = 0; i < 4; i++)
                {
                    var child = new GameObject("Text" + i);
                    child.transform.SetParent(go.transform);
                    child.AddComponent<Text>();
                    if (i < 3) labels[i] = child.GetComponent<Text>();
                }

                Text hint = go.transform.GetChild(3).GetComponent<Text>();
                var view = go.AddComponent<KeyEditorView>();
                view.Build(labels, hint);
                view.Show();
                view.Press(KeyCode.J);
                AssertKeys(KeyCode.Space, KeyCode.A, KeyCode.D);

                view.WaitFor(PadKey.Red);
                view.Press(KeyCode.Tab);
                StringAssert.Contains("不能用", hint.text);
                view.Press(KeyCode.D);
                AssertKeys(KeyCode.Space, KeyCode.D, KeyCode.A);
                StringAssert.Contains("綠", hint.text);
                Assert.AreEqual("紅：D", labels[(int)PadKey.Red].text);

                view.WaitFor(PadKey.Green);
                view.Press(KeyCode.Escape);
                view.Press(KeyCode.K);
                AssertKeys(KeyCode.Space, KeyCode.D, KeyCode.A);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
