using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// C-13。空白換高、顏色鍵紅／綠、Esc 暫停（DEC-53、DEC-58）。只在 Editor 與桌面啟用；按住不連續觸發；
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

            if (Input.GetKeyDown(KeyCode.Space))
            {
                session.SwitchHeight();
            }

            KeyCode redKey = ColorKeySettings.Current == ColorKeyScheme.AD ? KeyCode.A : KeyCode.LeftArrow;
            KeyCode greenKey = ColorKeySettings.Current == ColorKeyScheme.AD ? KeyCode.D : KeyCode.RightArrow;
            if (Input.GetKeyDown(redKey))
            {
                session.TryActivateLight(LightColor.Red);
            }

            if (Input.GetKeyDown(greenKey))
            {
                session.TryActivateLight(LightColor.Green);
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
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
