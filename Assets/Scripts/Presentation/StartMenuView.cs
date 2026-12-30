using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// C-24、FR-12。開始介面：開始、設定、退出遊戲。風格與暫停介面相同（DEC-57）。
    /// 設定頁可切換顏色鍵：方向鍵左右，或 A／D（DEC-58）。手機改為調整虛擬鍵位置（DEC-65）。
    /// </summary>
    public sealed class StartMenuView : MonoBehaviour
    {
        [SerializeField] private GameSessionController session;
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject settingsPanel;
        private Text _inputLabel;
        private Text _soundLabel;
        private Text _highScoreLabel;
        private PadLayoutEditorView _padEditor;
        private TutorialView _tutorial;

        /// <summary>
        /// DEC-59。場景載入、各物件 Awake 之後、Controller.Start 切到 Menu 之前補上開始介面，
        /// 不依賴場景裡有沒有 PauseView 或 ProjectBuilder 有沒有重跑。
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureAfterSceneLoad()
        {
            Ensure(Object.FindAnyObjectByType<GameSessionController>());
        }

        public static void Ensure(GameSessionController controller)
        {
            if (controller == null || Object.FindAnyObjectByType<StartMenuView>() != null)
            {
                return;
            }

            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("StartMenuView: 場景沒有 Canvas，無法建立開始介面。");
                return;
            }

            var go = new GameObject("StartMenu", typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(canvas.rootCanvas.transform, false);
            rt.SetAsLastSibling();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var view = go.AddComponent<StartMenuView>();
            view.Bind(controller);
        }

        public void Bind(GameSessionController controller)
        {
            if (session != null)
            {
                session.PhaseChanged -= OnPhaseChanged;
            }

            session = controller;
            if (isActiveAndEnabled && session != null)
            {
                session.PhaseChanged += OnPhaseChanged;
                OnPhaseChanged(session.Phase);
            }
        }

        public void Configure(GameSessionController controller, GameObject menu, GameObject settings)
        {
            session = controller;
            menuPanel = menu;
            settingsPanel = settings;
        }

        private void Awake()
        {
            if (menuPanel == null)
            {
                Build(GetComponent<RectTransform>());
            }
        }

        private void OnEnable()
        {
            if (session != null)
            {
                session.PhaseChanged += OnPhaseChanged;
                OnPhaseChanged(session.Phase);
            }
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.PhaseChanged -= OnPhaseChanged;
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            bool show = phase == GamePhase.Menu;
            if (!show)
            {
                if (settingsPanel != null) settingsPanel.SetActive(false);
                if (_padEditor != null) _padEditor.gameObject.SetActive(false);
            }

            if (show && _highScoreLabel != null)
            {
                _highScoreLabel.text = "最高分 " + session.HighScore;
            }

            if (menuPanel != null && menuPanel.activeSelf != show)
            {
                menuPanel.SetActive(show);
            }
        }

        private void Build(RectTransform root)
        {
            Font font = UiFont.Get();
            menuPanel = CreateOverlay(root, "Menu", font, out RectTransform menu);
            // DEC-68。標題上移，最高分放在標題與「開始」之間。
            CreateCaption(menu, font, "方塊節奏").anchoredPosition = new Vector2(0f, 134f);
            RectTransform highScore = CreateCaption(menu, font, "最高分 0");
            highScore.anchoredPosition = new Vector2(0f, 90f);
            _highScoreLabel = highScore.GetComponent<Text>();
            _highScoreLabel.fontSize = 16;
            CreateButton(menu, font, "開始", new Vector2(0f, 40f), StartGame);
            CreateButton(menu, font, "設定", new Vector2(0f, -20f), ShowSettings);
#if !UNITY_WEBGL
            // 瀏覽器不能結束程式，網頁版不放退出鈕（DEC-61）。
            CreateButton(menu, font, "退出遊戲", new Vector2(0f, -80f), () => session?.Quit());
#endif

            settingsPanel = CreateOverlay(root, "Settings", font, out RectTransform settings);
            CreateCaption(settings, font, "設定");
            if (ColorKeySettings.IsAvailable)
            {
                _inputLabel = CreateButton(settings, font, ColorKeySettings.ButtonLabel(), new Vector2(0f, 40f), ToggleColorKeys);
            }
            else
            {
                CreateButton(settings, font, "調整按鍵位置", new Vector2(0f, 40f), ShowPadEditor);
                BuildPadEditor(root, font);
            }

            _soundLabel = CreateButton(settings, font, SoundView.ButtonLabel(), new Vector2(0f, -20f), ToggleSound);
            CreateButton(settings, font, "返回", new Vector2(0f, -80f), ShowMenu);
            BuildTutorial(root, font);
            settingsPanel.SetActive(false);
            menuPanel.SetActive(false);
        }

        /// <summary>FR-13。教學還沒完成過就先教學。</summary>
        private void StartGame()
        {
            if (session == null)
            {
                return;
            }

            if (TutorialView.IsDone)
            {
                session.StartNew();
            }
            else
            {
                _tutorial.Begin(session);
            }
        }

        private void BuildTutorial(RectTransform root, Font font)
        {
            var go = new GameObject("Tutorial", typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _tutorial = go.AddComponent<TutorialView>();

            GameObject score = CreateOverlay(rt, "Score", font, out RectTransform panel);
            CreateCaption(panel, font, "分數規則").anchoredPosition = new Vector2(0f, 150f);
            RectTransform rules = CreateCaption(panel, font, TutorialView.ScoreRules);
            rules.sizeDelta = new Vector2(640f, 190f);
            rules.anchoredPosition = new Vector2(0f, 25f);
            var text = rules.GetComponent<Text>();
            text.fontSize = 18;
            text.lineSpacing = 1.2f;
            CreateButton(panel, font, "開始遊戲", new Vector2(0f, -120f), _tutorial.Finish);
            _tutorial.Build(rt, score, font);
            go.SetActive(false);
        }

        private void BuildPadEditor(RectTransform root, Font font)
        {
            GameObject go = CreateOverlay(root, "PadLayout", font, out RectTransform panel);
            // 調淡遮罩，看得到主角的位置，避免把鍵放在上面。
            var image = go.GetComponent<Image>();
            Color backdrop = image.color;
            backdrop.a = 0.6f;
            image.color = backdrop;

            _padEditor = go.AddComponent<PadLayoutEditorView>();
            _padEditor.Build(panel, font);

            PlaceInTopBar(CreateCaption(panel, font, "拖曳按鍵調整位置"), 0.5f, new Vector2(300f, 40f));
            Text reset = CreateButton(panel, font, "恢復預設", Vector2.zero, _padEditor.ResetToDefault);
            PlaceInTopBar((RectTransform)reset.transform.parent, 0f, new Vector2(120f, 40f));
            Text done = CreateButton(panel, font, "完成", Vector2.zero, ClosePadEditor);
            PlaceInTopBar((RectTransform)done.transform.parent, 1f, new Vector2(120f, 40f));
            go.SetActive(false);
        }

        /// <summary>放進 HUD 頂欄的高度，虛擬鍵拖不到這裡。side：0 左、0.5 中、1 右。</summary>
        private static void PlaceInTopBar(RectTransform rt, float side, Vector2 size)
        {
            rt.anchorMin = new Vector2(side, 1f);
            rt.anchorMax = new Vector2(side, 1f);
            rt.pivot = new Vector2(side, 0.5f);
            rt.sizeDelta = size;
            // 左右留 40：邊距 20 加上安全區內縮上限 20。
            rt.anchoredPosition = new Vector2((0.5f - side) * 80f, -PadLayoutSettings.HudHeight * 0.5f);
        }

        private void ShowPadEditor()
        {
            settingsPanel.SetActive(false);
            _padEditor.Show();
        }

        private void ClosePadEditor()
        {
            _padEditor.gameObject.SetActive(false);
            ShowSettings();
        }

        private void ToggleColorKeys()
        {
            ColorKeySettings.Toggle();
            if (_inputLabel != null)
            {
                _inputLabel.text = ColorKeySettings.ButtonLabel();
            }
        }

        private void ToggleSound()
        {
            SoundView.IsOn = !SoundView.IsOn;
            _soundLabel.text = SoundView.ButtonLabel();
        }

        private void ShowSettings()
        {
            if (menuPanel != null) menuPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        private void ShowMenu()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (menuPanel != null && session != null && session.Phase == GamePhase.Menu)
            {
                menuPanel.SetActive(true);
            }
        }

        private static GameObject CreateOverlay(RectTransform parent, string name, Font font, out RectTransform panel)
        {
            var go = new GameObject(name, typeof(RectTransform));
            panel = go.GetComponent<RectTransform>();
            panel.SetParent(parent, false);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            Color backdrop = Palette.CameraClear;
            backdrop.a = 0.94f;
            image.color = backdrop;
            return go;
        }

        private static RectTransform CreateCaption(RectTransform parent, Font font, string label)
        {
            var go = new GameObject("Caption", typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(300f, 40f);
            rt.anchoredPosition = new Vector2(0f, 110f); // 下緣 90，與「開始」上緣 64 留 26
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = 24;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Palette.HudText;
            text.text = label;
            text.raycastTarget = false;
            return rt;
        }

        private static Text CreateButton(RectTransform parent, Font font, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(label, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(220f, 48f);
            rt.anchoredPosition = position;
            var image = go.AddComponent<Image>();
            image.color = Palette.RestartButton;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            var textGo = new GameObject("Label", typeof(RectTransform));
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.SetParent(rt, false);
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
            var text = textGo.AddComponent<Text>();
            text.font = font;
            text.fontSize = 16;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Palette.RestartText;
            text.text = label;
            text.raycastTarget = false;
            return text;
        }
    }
}
