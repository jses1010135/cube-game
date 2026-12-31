using CubeRhythm.Application;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// C-21、FR-10。暫停面板：當前積分、繼續遊戲、設定、回到開始介面、退出。配色沿用結束畫面（DEC-49）。
    /// 繼續遊戲改走倒數（DEC-54）。倒數面板若沒指定，執行時會自己建一個。
    /// </summary>
    public sealed class PauseView : MonoBehaviour
    {
        [SerializeField] private GameSessionController session;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text scoreValue;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button returnToMenuButton;
        [SerializeField] private Button settingsButton;
        private bool _inSettings;
        [SerializeField] private GameObject countdownPanel;
        [SerializeField] private Text countdownValue;

        public void Configure(GameSessionController controller, GameObject pausePanel, Text score, Button resume, Button quit, GameObject countdown = null, Text countdownText = null, Button returnToMenu = null, Button settings = null)
        {
            session = controller;
            panel = pausePanel;
            scoreValue = score;
            resumeButton = resume;
            quitButton = quit;
            countdownPanel = countdown;
            countdownValue = countdownText;
            returnToMenuButton = returnToMenu;
            settingsButton = settings;
        }

        private void Awake()
        {
            // DEC-59。開場階段是 Menu，沒有開始介面就沒有任何入口，畫面會停住。
            // 這一行必須在下面的早退之前：ProjectBuilder 產生的場景已指定 countdownPanel。
            if (session != null)
            {
                StartMenuView.Ensure(session);
            }

            if (countdownPanel != null)
            {
                return;
            }

            Font font = UiFont.Get();
            var root = new GameObject("Countdown", typeof(RectTransform));
            var rt = root.GetComponent<RectTransform>();
            rt.SetParent(transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var image = root.AddComponent<Image>();
            Color backdrop = Palette.CameraClear;
            backdrop.a = 0.75f;
            image.color = backdrop;

            var textGo = new GameObject("Value", typeof(RectTransform));
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.SetParent(rt, false);
            textRt.anchorMin = new Vector2(0.5f, 0.5f);
            textRt.anchorMax = new Vector2(0.5f, 0.5f);
            textRt.sizeDelta = new Vector2(200f, 120f);
            var text = textGo.AddComponent<Text>();
            text.font = font;
            text.fontSize = 72;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Palette.HudText;
            text.raycastTarget = false;
            text.text = "3";

            countdownPanel = root;
            countdownValue = text;
            countdownPanel.SetActive(false);
            if (returnToMenuButton == null && panel != null)
            {
                returnToMenuButton = CreateMenuButton(panel.transform, "回到開始介面", new Vector2(0f, -160f));
            }
        }

        private Button CreateMenuButton(Transform parent, string label, Vector2 position)
        {
            Font font = UiFont.Get();
            var go = new GameObject(label, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(220f, 48f);
            var image = go.AddComponent<Image>();
            image.color = Palette.RestartButton;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var textGo = new GameObject("Label", typeof(RectTransform));
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.SetParent(rt, false);
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
            var text = textGo.AddComponent<Text>();
            text.font = font;
            text.fontSize = 24;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Palette.RestartText;
            text.text = label;
            text.raycastTarget = false;
            return button;
        }

        private void OnEnable()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResume);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
#if UNITY_WEBGL
            if (quitButton != null) quitButton.gameObject.SetActive(false); // DEC-61：瀏覽器不能結束程式
#endif
            if (returnToMenuButton != null) returnToMenuButton.onClick.AddListener(OnReturnToMenu);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettings);
            if (session != null)
            {
                session.PauseChanged += OnPauseChanged;
                session.ResumeCountdownChanged += OnCountdown;
                OnPauseChanged(session.IsPaused);
                OnCountdown(session.ResumeCountdownRemaining > 0f ? 3 : 0);
            }
        }

        private void OnDisable()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResume);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuit);
            if (returnToMenuButton != null) returnToMenuButton.onClick.RemoveListener(OnReturnToMenu);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OnSettings);
            if (session != null)
            {
                session.PauseChanged -= OnPauseChanged;
                session.ResumeCountdownChanged -= OnCountdown;
            }
        }

        private void OnPauseChanged(bool paused)
        {
            if (paused && scoreValue != null && session != null)
            {
                scoreValue.text = session.Total.ToString();
            }

            ApplyPanels();
        }

        private void OnCountdown(int seconds)
        {
            if (countdownValue != null && seconds > 0)
            {
                countdownValue.text = seconds.ToString();
            }

            ApplyPanels();
        }

        private void ApplyPanels()
        {
            bool counting = session != null && session.ResumeCountdownRemaining > 0f;
            bool showPause = session != null && session.IsPaused && !counting && !_inSettings;
            if (panel != null && panel.activeSelf != showPause)
            {
                panel.SetActive(showPause);
            }

            if (countdownPanel != null && countdownPanel.activeSelf != counting)
            {
                countdownPanel.SetActive(counting);
            }
        }

        private void OnResume()
        {
            session?.BeginResumeCountdown();
        }

        private void OnQuit()
        {
            session?.Quit();
        }

        /// <summary>DEC-83。設定頁的遮罩透得出後面，所以先把暫停面板收起來。</summary>
        private void OnSettings()
        {
            var menu = FindAnyObjectByType<StartMenuView>();
            if (menu == null)
            {
                return;
            }

            _inSettings = true;
            ApplyPanels();
            menu.OpenSettings(() =>
            {
                _inSettings = false;
                ApplyPanels();
            });
        }

        private void OnReturnToMenu()
        {
            session?.ReturnToMenu();
        }
    }
}
