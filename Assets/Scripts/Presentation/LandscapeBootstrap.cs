using System;
using UnityEngine;

namespace CubeRhythm.Presentation
{
    /// <summary>C-18。只允許左右橫向；畫面幀率跟螢幕刷新：桌面用 vSync，手機用 targetFrameRate（§6.6、DEC-28、DEC-29、DEC-64）。</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class LandscapeBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            QualitySettings.vSyncCount = 1; // 關閉時桌面幀率無上限，GPU 滿載且撕裂（DEC-28）

            // 手機忽略 vSyncCount，不指定時預設只有 30 FPS。網頁由瀏覽器決定，不設定。
            if (UnityEngine.Application.platform == RuntimePlatform.IPhonePlayer
                || UnityEngine.Application.platform == RuntimePlatform.Android)
            {
                UnityEngine.Application.targetFrameRate = HighestRefreshRate();
            }
        }

        /// <summary>螢幕支援的最高刷新率。Android 目前模式可能低於最高值，所以也看支援清單。</summary>
        private static int HighestRefreshRate()
        {
            double highest = Screen.currentResolution.refreshRateRatio.value;
            foreach (Resolution resolution in Screen.resolutions)
            {
                highest = Math.Max(highest, resolution.refreshRateRatio.value);
            }

            // 讀不到刷新率時至少給 60，不退回 30。
            return Math.Max(60, (int)Math.Round(highest));
        }
    }
}
