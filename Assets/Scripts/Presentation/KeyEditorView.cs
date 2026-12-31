using System;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Presentation
{
    /// <summary>DEC-81。桌面更改按鍵的畫面：點一個動作，再按新的鍵，按下就存。</summary>
    public sealed class KeyEditorView : MonoBehaviour
    {
        private static readonly KeyCode[] AllKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));

        private Text[] _labels;
        private Text _hint;
        private PadKey? _waiting;

        /// <summary>labels 的順序同 PadKey。</summary>
        public void Build(Text[] labels, Text hint)
        {
            _labels = labels;
            _hint = hint;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            StopWaiting("點選要更改的動作，再按新的按鍵");
        }

        public void ResetToDefault()
        {
            ColorKeySettings.ResetToDefault();
            StopWaiting("已恢復預設");
        }

        public bool IsWaiting => _waiting != null;

        public void WaitFor(PadKey action)
        {
            _waiting = action;
            _hint.text = "請按新的按鍵，Esc 取消";
            Refresh();
        }

        /// <summary>等待時按下一個鍵。</summary>
        public void Press(KeyCode key)
        {
            if (_waiting == null)
            {
                return;
            }

            if (key == KeyCode.Escape)
            {
                StopWaiting("已取消");
                return;
            }

            PadKey action = _waiting.Value;
            string message = "已更改";
            foreach (PadKey other in PadLayoutSettings.Keys)
            {
                if (other != action && ColorKeySettings.KeyOf(other) == key)
                {
                    message = "已和「" + ColorKeySettings.ActionName(other) + "」互換按鍵";
                }
            }

            if (ColorKeySettings.TryBind(action, key))
            {
                StopWaiting(message);
            }
            else
            {
                _hint.text = "這個鍵不能用，請按別的鍵";
            }
        }

        private void Update()
        {
            if (_waiting == null || !Input.anyKeyDown)
            {
                return;
            }

            foreach (KeyCode key in AllKeys)
            {
                // 滑鼠用來點畫面上的按鈕，不當成按鍵。Esc 由 StartMenuView.Back 處理。
                if (key != KeyCode.None && key != KeyCode.Escape && key < KeyCode.Mouse0 && Input.GetKeyDown(key))
                {
                    Press(key);
                    return;
                }
            }
        }

        private void StopWaiting(string message)
        {
            _waiting = null;
            _hint.text = message;
            Refresh();
        }

        private void Refresh()
        {
            foreach (PadKey action in PadLayoutSettings.Keys)
            {
                _labels[(int)action].text = ColorKeySettings.ActionName(action) + "："
                    + (_waiting == action ? "＿" : ColorKeySettings.KeyName(action));
            }
        }
    }
}
