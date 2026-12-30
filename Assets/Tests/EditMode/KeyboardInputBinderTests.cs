using System.Reflection;
using CubeRhythm.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace CubeRhythm.Tests
{
    public class KeyboardInputBinderTests
    {
        /// <summary>要在 Android 或 iOS 建置目標下跑才測得到（DEC-16：Editor 一律接受鍵盤）。</summary>
        [Test]
        public void AT_A108_KeyboardInputBinder_StaysEnabledInEditor()
        {
            var go = new GameObject("Input");
            try
            {
                var binder = go.AddComponent<KeyboardInputBinder>();
                // Edit Mode 不會自動呼叫 Awake；桌面目標下可能沒有這個方法。
                typeof(KeyboardInputBinder).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(binder, null);
                Assert.IsTrue(binder.enabled);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
