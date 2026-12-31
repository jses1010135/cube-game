using UnityEngine;

namespace CubeRhythm.Presentation
{
    public enum PadKey
    {
        SwitchHeight = 0,
        Red = 1,
        Green = 2
    }

    /// <summary>
    /// X-18、DEC-65。手機虛擬鍵的位置。座標是鍵的中心，原點在畫布左下角。
    /// 自訂位置以畫布寬高的比例存在本機；沒存過就用預設位置（DEC-72）。
    /// </summary>
    public static class PadLayoutSettings
    {
        public const string PrefsPrefix = "cube_rhythm_pad_";
        public const float HudHeight = 56f;

        public static readonly PadKey[] Keys = { PadKey.SwitchHeight, PadKey.Red, PadKey.Green };

        public static string PrefsKeyX(PadKey key) => PrefsPrefix + (int)key + "_x";
        public static string PrefsKeyY(PadKey key) => PrefsPrefix + (int)key + "_y";

        public static Vector2 SizeOf(PadKey key)
        {
            return key == PadKey.SwitchHeight ? new Vector2(92f, 180f) : VirtualPadView.ColorKeySize;
        }

        /// <summary>可放鍵的範圍：扣掉安全區內縮與 HUD 頂欄。</summary>
        public static Rect AreaOf(RectTransform pad)
        {
            Vector2 canvasSize = pad.rect.size;
            if (Screen.width <= 0)
            {
                return Area(canvasSize, 0f, 0f, 0f);
            }

            Rect safe = Screen.safeArea;
            var canvas = pad.GetComponentInParent<Canvas>();
            float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            const float max = VirtualPadView.MaxSafeAreaShift;
            return Area(
                canvasSize,
                Mathf.Clamp(safe.xMin / scale, 0f, max),
                Mathf.Clamp((Screen.width - safe.xMax) / scale, 0f, max),
                Mathf.Clamp(safe.yMin / scale, 0f, max));
        }

        public static Rect Area(Vector2 canvasSize, float leftInset, float rightInset, float bottomInset)
        {
            return new Rect(leftInset, bottomInset, canvasSize.x - leftInset - rightInset, canvasSize.y - bottomInset - HudHeight);
        }

        /// <summary>預設位置。左右排列見 DEC-60；紅綠鍵頂部對齊換高鍵底部（DEC-72）。</summary>
        public static Vector2 DefaultCenter(PadKey key, Vector2 canvasSize, Rect area)
        {
            const float margin = VirtualPadView.ColorKeyMargin;
            Vector2 size = SizeOf(key);
            float switchBottom = canvasSize.y - 200f - SizeOf(PadKey.SwitchHeight).y;
            switch (key)
            {
                case PadKey.SwitchHeight:
                    return new Vector2(area.xMin + margin + size.x * 0.5f, switchBottom + size.y * 0.5f);
                case PadKey.Red:
                    return new Vector2(area.xMax - margin - size.x * 1.5f - VirtualPadView.ColorKeyGap, switchBottom - size.y * 0.5f);
                default:
                    return new Vector2(area.xMax - margin - size.x * 0.5f, switchBottom - size.y * 0.5f);
            }
        }

        public static Vector2 CenterOf(PadKey key, Vector2 canvasSize, Rect area)
        {
            if (!PlayerPrefs.HasKey(PrefsKeyX(key)) || !PlayerPrefs.HasKey(PrefsKeyY(key)))
            {
                return DefaultCenter(key, canvasSize, area);
            }

            var saved = new Vector2(
                PlayerPrefs.GetFloat(PrefsKeyX(key)) * canvasSize.x,
                PlayerPrefs.GetFloat(PrefsKeyY(key)) * canvasSize.y);
            return ClampCenter(key, saved, area);
        }

        /// <summary>暫停中也能調整，畫面上的虛擬鍵要立刻跟著移動。</summary>
        public static event System.Action Changed;

        /// <summary>三個鍵一起存，之後預設值改變也不會和自訂位置混在一起。</summary>
        public static void Save(Vector2[] centers, Vector2 canvasSize)
        {
            foreach (PadKey key in Keys)
            {
                Vector2 center = centers[(int)key];
                PlayerPrefs.SetFloat(PrefsKeyX(key), center.x / canvasSize.x);
                PlayerPrefs.SetFloat(PrefsKeyY(key), center.y / canvasSize.y);
            }

            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void ResetToDefault()
        {
            foreach (PadKey key in Keys)
            {
                PlayerPrefs.DeleteKey(PrefsKeyX(key));
                PlayerPrefs.DeleteKey(PrefsKeyY(key));
            }

            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>整個鍵都留在範圍內。</summary>
        public static Vector2 ClampCenter(PadKey key, Vector2 center, Rect area)
        {
            Vector2 half = SizeOf(key) * 0.5f;
            return new Vector2(
                Mathf.Clamp(center.x, area.xMin + half.x, area.xMax - half.x),
                Mathf.Clamp(center.y, area.yMin + half.y, area.yMax - half.y));
        }

        /// <summary>key 放在 centers 裡的位置時，是否蓋到其他鍵。</summary>
        public static bool OverlapsOthers(PadKey key, Vector2[] centers)
        {
            foreach (PadKey other in Keys)
            {
                if (other == key)
                {
                    continue;
                }

                Vector2 distance = centers[(int)key] - centers[(int)other];
                Vector2 reach = (SizeOf(key) + SizeOf(other)) * 0.5f;
                if (Mathf.Abs(distance.x) < reach.x && Mathf.Abs(distance.y) < reach.y)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
