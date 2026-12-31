using System;
using UnityEngine;

namespace CubeRhythm.Presentation
{
    /// <summary>DEC-81。桌面換高、紅、綠三個動作的按鍵，玩家可自訂，存在本機。Esc 固定是暫停。</summary>
    public static class ColorKeySettings
    {
        /// <summary>舊版的二選一：0 是方向鍵左右，1 是 A／D。只讀，讓已經選過的玩家沿用。</summary>
        public const string LegacyPrefsKey = "cube_rhythm_color_keys";
        private const string PrefsPrefix = "cube_rhythm_key_";

        /// <summary>
        /// DEC-65。手機用虛擬鍵，沒有按鍵可選，設定頁改放調整按鍵位置。用 UnityEngine.Device，編輯器的 Device Simulator 也看得到手機版。
        /// </summary>
        public static bool IsAvailable => !UnityEngine.Device.Application.isMobilePlatform;

        public static event Action Changed;

        public static string PrefsKeyOf(PadKey action)
        {
            return PrefsPrefix + action;
        }

        public static KeyCode KeyOf(PadKey action)
        {
            var stored = (KeyCode)PlayerPrefs.GetInt(PrefsKeyOf(action), (int)KeyCode.None);
            return NameOf(stored) != null ? stored : DefaultOf(action);
        }

        private static KeyCode DefaultOf(PadKey action)
        {
            if (action == PadKey.SwitchHeight) return KeyCode.Space;
            bool arrows = PlayerPrefs.GetInt(LegacyPrefsKey, 1) == 0;
            return action == PadKey.Red ? (arrows ? KeyCode.LeftArrow : KeyCode.A) : (arrows ? KeyCode.RightArrow : KeyCode.D);
        }

        /// <summary>不能用的鍵回傳 false。鍵已經給了別的動作時兩者互換，不會有兩個動作同鍵或沒有鍵。</summary>
        public static bool TryBind(PadKey action, KeyCode key)
        {
            if (NameOf(key) == null)
            {
                return false;
            }

            KeyCode previous = KeyOf(action);
            var keys = new KeyCode[PadLayoutSettings.Keys.Length];
            foreach (PadKey other in PadLayoutSettings.Keys)
            {
                KeyCode current = KeyOf(other);
                keys[(int)other] = other == action ? key : current == key ? previous : current;
            }

            // 三個一起寫，之後就不再看舊版的設定。
            foreach (PadKey other in PadLayoutSettings.Keys)
            {
                PlayerPrefs.SetInt(PrefsKeyOf(other), (int)keys[(int)other]);
            }

            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        public static void ResetToDefault()
        {
            foreach (PadKey action in PadLayoutSettings.Keys)
            {
                PlayerPrefs.DeleteKey(PrefsKeyOf(action));
            }

            PlayerPrefs.DeleteKey(LegacyPrefsKey);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static string KeyName(PadKey action)
        {
            return NameOf(KeyOf(action));
        }

        /// <summary>
        /// 可以指定的鍵和顯示名稱，不能指定的回傳 null。不收 Ctrl、Alt、Cmd、Tab、F 鍵（系統或瀏覽器會攔截）
        /// 與 Shift（Windows 連按五次會跳出相黏鍵）。
        /// </summary>
        public static string NameOf(KeyCode key)
        {
            if (key >= KeyCode.A && key <= KeyCode.Z) return ((char)('A' + (key - KeyCode.A))).ToString();
            if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return ((char)('0' + (key - KeyCode.Alpha0))).ToString();
            if (key >= KeyCode.Keypad0 && key <= KeyCode.Keypad9) return "數字" + (key - KeyCode.Keypad0);
            switch (key)
            {
                case KeyCode.Space: return "空白鍵";
                case KeyCode.LeftArrow: return "←";
                case KeyCode.RightArrow: return "→";
                case KeyCode.UpArrow: return "↑";
                case KeyCode.DownArrow: return "↓";
                case KeyCode.Return: return "Enter";
                case KeyCode.Comma: return ",";
                case KeyCode.Period: return ".";
                case KeyCode.Slash: return "/";
                case KeyCode.Semicolon: return ";";
                case KeyCode.Quote: return "'";
                case KeyCode.LeftBracket: return "[";
                case KeyCode.RightBracket: return "]";
                case KeyCode.Minus: return "-";
                case KeyCode.Equals: return "=";
                default: return null;
            }
        }

        public static string ActionName(PadKey action)
        {
            return action == PadKey.SwitchHeight ? "換高" : action == PadKey.Red ? "紅" : "綠";
        }

        public static string Hint(PadKey action)
        {
            return KeyName(action) + "\n" + ActionName(action);
        }
    }
}
