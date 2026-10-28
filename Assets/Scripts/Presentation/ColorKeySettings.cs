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
