using System.Reflection;
using CubeRhythm.Application;
using CubeRhythm.Contracts;
using CubeRhythm.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Tests
{
    public class PauseSettingsTests
    {
        [Test]
        public void AT_A139_Pause_SettingsOpenAndReturnToPause()
        {
            var root = new GameObject("Root", typeof(RectTransform), typeof(Canvas));
            try
            {
                var controller = root.AddComponent<GameSessionController>();
                controller.Configure(SimFactory.Layout(), null, null, null, null, null);
                controller.StartNew();

                var menuGo = new GameObject("StartMenu", typeof(RectTransform));
                menuGo.transform.SetParent(root.transform, false);
                var menu = menuGo.AddComponent<StartMenuView>();
                Call(menu, "Awake"); // Edit Mode 不會自動呼叫。
                GameObject settingsPage = menuGo.transform.Find("Settings").gameObject;
                GameObject keysPage = menuGo.transform.Find("Keys").gameObject;

                var panel = new GameObject("Panel");
                panel.transform.SetParent(root.transform, false);
                var settings = new GameObject("SettingsButton").AddComponent<Button>();
                settings.transform.SetParent(root.transform, false);
                var pause = root.AddComponent<PauseView>();
                pause.Configure(controller, panel, null, null, null, settings: settings);
                Call(pause, "OnEnable");
                Assert.IsFalse(menu.Back(), "沒開設定時 Esc 照常處理");

                controller.Pause();
                Assert.IsTrue(panel.activeSelf);
                settings.onClick.Invoke();
                Assert.IsTrue(settingsPage.activeSelf);
                Assert.IsFalse(panel.activeSelf);

                // 更改按鍵 → 等待按鍵 → Esc 一次退一層，全程保持暫停。
                Call(menu, "ShowKeyEditor");
                var editor = keysPage.GetComponent<KeyEditorView>();
                editor.WaitFor(PadKey.Red);
                Assert.IsTrue(menu.Back());
                Assert.IsFalse(editor.IsWaiting);
                Assert.IsTrue(keysPage.activeSelf);
                Assert.IsTrue(menu.Back());
                Assert.IsFalse(keysPage.activeSelf);
                Assert.IsTrue(settingsPage.activeSelf);
                Assert.IsTrue(menu.Back());
                Assert.IsFalse(settingsPage.activeSelf);
                Assert.IsTrue(panel.activeSelf, "回到暫停介面");
                Assert.IsFalse(menuGo.transform.Find("Menu").gameObject.activeSelf, "不會跳出開始介面");
                Assert.IsTrue(controller.IsPaused);
                Assert.AreEqual(GamePhase.Playing, controller.Phase);
                Assert.IsFalse(menu.Back());
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void Call(MonoBehaviour target, string method)
        {
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        }
    }
}
