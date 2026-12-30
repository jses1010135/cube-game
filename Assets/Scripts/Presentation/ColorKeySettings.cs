using System;
using UnityEngine;

namespace CubeRhythm.Presentation
{
    /// <summary>DEC-58。桌面顏色鍵。0 是方向鍵左右，1 是 A／D。存在本機。</summary>
    public enum ColorKeyScheme
    {
        ArrowLeftRight = 0,
        AD = 1
    }

    public static class ColorKeySettings
    {
        public const string PrefsKey = "cube_rhythm_color_keys";

        /// <summary>
        /// DEC-65。手機用虛擬鍵，沒有顏色鍵可選，設定頁改放調整按鍵位置。用 UnityEngine.Device，編輯器的 Device Simulator 也看得到手機版。
        /// </summary>
        public static bool IsAvailable => !UnityEngine.Device.Application.isMobilePlatform;

        public static event Action Changed;

        public static ColorKeyScheme Current
        {
            get { return (ColorKeyScheme)PlayerPrefs.GetInt(PrefsKey, (int)ColorKeyScheme.ArrowLeftRight); }
            set
            {
                PlayerPrefs.SetInt(PrefsKey, (int)value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static void Toggle()
        {
            Current = Current == ColorKeyScheme.ArrowLeftRight ? ColorKeyScheme.AD : ColorKeyScheme.ArrowLeftRight;
        }

        public static string ButtonLabel()
        {
            return Current == ColorKeyScheme.ArrowLeftRight ? "顏色鍵：← →" : "顏色鍵：A D";
        }

        public static string KeyName(PadKey key)
        {
            if (key == PadKey.SwitchHeight) return "空白鍵";
            bool arrows = Current == ColorKeyScheme.ArrowLeftRight;
            return key == PadKey.Red ? (arrows ? "←" : "A") : (arrows ? "→" : "D");
        }

        public static string RedHint()
        {
            return Current == ColorKeyScheme.ArrowLeftRight ? "←\n紅" : "A\n紅";
        }

        public static string GreenHint()
        {
            return Current == ColorKeyScheme.ArrowLeftRight ? "→\n綠" : "D\n綠";
        }
    }
}
