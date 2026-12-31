using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// C-24、FR-12。開始介面：按任意處開始，設定在左上角（DEC-76）。後面的場景由 SceneryView 調暗。
    /// 設定頁可更改按鍵（DEC-81），暫停介面也用同一頁（DEC-83）。手機改為調整虛擬鍵位置（DEC-65）。
    /// </summary>
    public sealed class StartMenuView : MonoBehaviour
    {
        public const string GameName = "飛行武士";

        private const float HintBlinkSeconds = 1.6f;

        public static readonly KeyCode[] IgnoredKeys =
        {
            KeyCode.Escape,
            KeyCode.LeftControl, KeyCode.RightControl,
            KeyCode.LeftAlt, KeyCode.RightAlt, KeyCode.AltGr,
            KeyCode.LeftCommand, KeyCode.RightCommand,
            KeyCode.LeftWindows, KeyCode.RightWindows,
            KeyCode.Mouse0, KeyCode.Mouse1, KeyCode.Mouse2
        };

        [SerializeField] private GameSessionController session;
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject settingsPanel;
        private Text _soundLabel;
        private Text _highScoreLabel;
        private Text _hint;
        private RectTransform _settingsButton;
        /// <summary>介面出現後，要先放開所有按鍵才接受開始。</summary>
        private bool _armed;
        private PadLayoutEditorView _padEditor;
        private KeyEditorView _keyEditor;
        private TutorialView _tutorial;
        /// <summary>從暫停介面打開設定時，關閉後要通知它。</summary>
        private System.Action _settingsClosed;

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

        private void Update()
        {
            if (menuPanel == null || !menuPanel.activeSelf)
            {
                return;
            }

            Color color = _hint.color;
            color.a = Mathf.Lerp(0.35f, 1f, 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f / HintBlinkSeconds));
            _hint.color = color;
            PlaceSettingsButton();

            if (AcceptsStart(ref _armed, Input.anyKey || Input.touchCount > 0, Input.anyKeyDown, IsIgnoredKey()))
            {
                StartGame();
            }
        }

        /// <summary>按任意鍵開始。armed 記住介面出現後是否已經放開過所有按鍵。</summary>
        public static bool AcceptsStart(ref bool armed, bool anyHeld, bool anyDown, bool ignored)
        {
            if (!armed)
            {
                armed = !anyHeld;
                return false;
            }

            return anyDown && !ignored;
        }

        /// <summary>Esc、切換視窗用的修飾鍵不算。滑鼠與觸控由接收區處理，才不會搶走設定鈕。</summary>
        private static bool IsIgnoredKey()
        {
            foreach (KeyCode key in IgnoredKeys)
            {
                if (Input.GetKey(key))
                {
                    return true;
                }
            }

            return false;
        }

        private void OnPressAnywhere()
        {
            if (_armed)
            {
                StartGame();
            }
        }

        /// <summary>避開瀏海：加上安全區左緣與上緣的內縮。</summary>
        private void PlaceSettingsButton()
        {
            float scale = GetComponentInParent<Canvas>().scaleFactor;
            Rect safe = Screen.safeArea;
            _settingsButton.anchoredPosition = new Vector2(20f + safe.xMin / scale, -16f - (Screen.height - safe.yMax) / scale);
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Tutorial && _tutorial != null)
            {
                _tutorial.Show(session);
            }

            bool show = phase == GamePhase.Menu;
            _armed = false;
            if (!show)
            {
                if (settingsPanel != null) settingsPanel.SetActive(false);
                if (_padEditor != null) _padEditor.gameObject.SetActive(false);
                if (_keyEditor != null) _keyEditor.gameObject.SetActive(false);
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
            // 透明但仍接收按下事件。先建立，所以排在設定鈕後面。
            menuPanel.GetComponent<Image>().color = Color.clear;
            PointerDownTrigger.On(menu).Pressed += OnPressAnywhere;
            Text title = CreateMenuText(menu, font, GameName, 72, 126f);
            var outline = title.gameObject.AddComponent<Outline>();
            outline.effectColor = Palette.PixelOutline;
            outline.effectDistance = new Vector2(6f, 6f); // 72 級的一個字點
            _highScoreLabel = CreateMenuText(menu, font, "最高分 0", 24, 62f);
            _hint = CreateMenuText(menu, font, "按任意處開始遊戲", 48, -202f);

            _settingsButton = (RectTransform)CreateButton(menu, font, "設定", Vector2.zero, ShowSettings).transform.parent;
            _settingsButton.anchorMin = new Vector2(0f, 1f);
            _settingsButton.anchorMax = new Vector2(0f, 1f);
            _settingsButton.pivot = new Vector2(0f, 1f);
            _settingsButton.sizeDelta = new Vector2(92f, 40f);

            settingsPanel = CreateOverlay(root, "Settings", font, out RectTransform settings);
            CreateCaption(settings, font, "設定");
            if (ColorKeySettings.IsAvailable)
            {
                CreateButton(settings, font, "更改按鍵", new Vector2(0f, 40f), ShowKeyEditor);
                BuildKeyEditor(root, font);
            }
            else
            {
                CreateButton(settings, font, "調整按鍵位置", new Vector2(0f, 40f), ShowPadEditor);
                BuildPadEditor(root, font);
            }

            _soundLabel = CreateButton(settings, font, SoundView.ButtonLabel(), new Vector2(0f, -20f), ToggleSound);
#if UNITY_WEBGL
            // 瀏覽器不能結束程式，網頁版不放退出鈕（DEC-61）。
            CreateButton(settings, font, "返回", new Vector2(0f, -80f), ShowMenu);
#else
            CreateButton(settings, font, "退出遊戲", new Vector2(0f, -80f), () => session?.Quit());
            CreateButton(settings, font, "返回", new Vector2(0f, -140f), ShowMenu);
#endif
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

            session.StartTakeoff(!TutorialView.IsDone);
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
            CreateCaption(panel, font, "分數規則").anchoredPosition = new Vector2(0f, 170f);
            RectTransform rules = CreateCaption(panel, font, TutorialView.ScoreRules);
            rules.sizeDelta = new Vector2(700f, 230f);
            rules.anchoredPosition = new Vector2(0f, 26f);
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

            // 從暫停打開時後面有 HUD 頂欄（高 56），用不透明底蓋住，文字才不會疊在一起。
            var bar = new GameObject("TopBar", typeof(RectTransform)).AddComponent<Image>();
            bar.color = Palette.CameraClear;
            RectTransform barRect = bar.rectTransform;
            barRect.SetParent(panel, false);
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = Vector2.one;
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.sizeDelta = new Vector2(0f, 56f);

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

        private void BuildKeyEditor(RectTransform root, Font font)
        {
            GameObject go = CreateOverlay(root, "Keys", font, out RectTransform panel);
            _keyEditor = go.AddComponent<KeyEditorView>();
            CreateMenuText(panel, font, "更改按鍵", 24, 190f);
            Text hint = CreateMenuText(panel, font, string.Empty, 24, 150f);
            hint.color = Palette.HudMuted;
            var labels = new Text[PadLayoutSettings.Keys.Length];
            foreach (PadKey action in PadLayoutSettings.Keys)
            {
                labels[(int)action] = CreateButton(panel, font, action.ToString(), new Vector2(0f, 90f - 60f * (int)action), () => _keyEditor.WaitFor(action));
            }

            CreateButton(panel, font, "恢復預設", new Vector2(0f, -90f), _keyEditor.ResetToDefault);
            CreateButton(panel, font, "返回", new Vector2(0f, -150f), CloseKeyEditor);
            _keyEditor.Build(labels, hint);
            go.SetActive(false);
        }

        private void ShowKeyEditor()
        {
            settingsPanel.SetActive(false);
            _keyEditor.Show();
        }

        private void CloseKeyEditor()
        {
            _keyEditor.gameObject.SetActive(false);
            ShowSettings();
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

        /// <summary>DEC-83。暫停介面打開同一個設定頁，按返回時呼叫 closed。</summary>
        public void OpenSettings(System.Action closed)
        {
            _settingsClosed = closed;
            ShowSettings();
        }

        /// <summary>Esc 退回上一層。沒有打開設定時回傳 false，由呼叫端照常處理 Esc。</summary>
        public bool Back()
        {
            if (_keyEditor != null && _keyEditor.gameObject.activeSelf)
            {
                if (_keyEditor.IsWaiting)
                {
                    _keyEditor.Press(KeyCode.Escape);
                }
                else
                {
                    CloseKeyEditor();
                }

                return true;
            }

            if (_padEditor != null && _padEditor.gameObject.activeSelf)
            {
                ClosePadEditor();
                return true;
            }

            if (settingsPanel != null && settingsPanel.activeSelf)
            {
                ShowMenu();
                return true;
            }

            return false;
        }

        private void ShowMenu()
        {
            _armed = false;
            if (settingsPanel != null) settingsPanel.SetActive(false);
            System.Action closed = _settingsClosed;
            _settingsClosed = null;
            closed?.Invoke();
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

        private static Text CreateMenuText(RectTransform parent, Font font, string label, int size, float y)
        {
            RectTransform rt = CreateCaption(parent, font, label);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(600f, size * 1.6f);
            var text = rt.GetComponent<Text>();
            text.fontSize = size;
            return text;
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
            // 否則空白鍵會再觸發上次點過的按鈕。
            button.navigation = new Navigation { mode = Navigation.Mode.None };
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
            text.fontSize = 24;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Palette.RestartText;
            text.text = label;
            text.raycastTarget = false;
            return text;
        }
    }
}
