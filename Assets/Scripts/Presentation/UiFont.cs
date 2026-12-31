using UnityEngine;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// UI 共用字型：俐方體 11 號（DEC-74）。只用 24、48、72 級，字的點才會對齊像素。內建 LegacyRuntime.ttf 沒有中文字；桌面版會借系統字型，WebGL 借不到，中文會空白。
    /// </summary>
    public static class UiFont
    {
        public const string ResourcePath = "Fonts/Cubic_11";

        public static Font Get()
        {
            return Resources.Load<Font>(ResourcePath);
        }
    }
}
