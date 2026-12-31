using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// C-13。換高、紅、綠用設定的按鍵，Esc 暫停（DEC-53、DEC-81）。只在 Editor 與桌面啟用；按住不連續觸發；
    /// 同一幀紅鍵與綠鍵都按下時先紅（DEC-14、DEC-15）。暫停時換高與出燈會被忽略。
    /// </summary>
    [DefaultExecutionOrder(0)]
    public sealed class KeyboardInputBinder : MonoBehaviour
    {
        [SerializeField] private GameSessionController session;

        public void Configure(GameSessionController controller)
        {
            session = controller;
        }

        private void Awake()
        {
#if !UNITY_EDITOR && (UNITY_IOS || UNITY_ANDROID)
            enabled = false;
#endif
        }

        private void Update()
        {
            if (session == null)
            {
                return;
            }

            if (Input.GetKeyDown(ColorKeySettings.KeyOf(PadKey.SwitchHeight)))
            {
                session.SwitchHeight();
            }

            if (Input.GetKeyDown(ColorKeySettings.KeyOf(PadKey.Red)))
            {
                session.TryActivateLight(LightColor.Red);
            }

            if (Input.GetKeyDown(ColorKeySettings.KeyOf(PadKey.Green)))
            {
                session.TryActivateLight(LightColor.Green);
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                // 設定頁開著時 Esc 是返回上一層，不能直接恢復對局。
                var menu = FindAnyObjectByType<StartMenuView>();
                if (menu != null && menu.Back())
                {
                    return;
                }

                if (session.ResumeCountdownRemaining > 0f)
                {
                    return;
                }

                if (session.IsPaused)
                {
                    session.BeginResumeCountdown();
                }
                else
                {
                    session.Pause();
                }
            }
        }
    }
}
