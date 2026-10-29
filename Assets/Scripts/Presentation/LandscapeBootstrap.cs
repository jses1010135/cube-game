using UnityEngine;

namespace CubeRhythm.Presentation
{
    /// <summary>C-18。只允許左右橫向；vSync 跟螢幕刷新；不設定 targetFrameRate（§6.5、DEC-28、DEC-29）。</summary>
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
        }
    }
}
