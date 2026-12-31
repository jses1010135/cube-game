using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// C-25、FR-13、DEC-71。首次遊玩教學的畫面：手機、電腦、網頁各一版提示。
    /// 流程與停頓由 GameSimulation 決定，這裡只顯示。除了分數頁，全部不擋觸控。
    /// </summary>
    public sealed class TutorialView : MonoBehaviour
    {
        public const string PrefsKey = "cube_rhythm_tutorial_done";
        public const string ScoreRules =
            "每前進 10 公尺　+1 分\n擊敗小怪　+1 分\n擊敗 BOSS　+5 分\n每 1 公里出現一隻 BOSS，期間距離不計分\n\n沒擋住會扣 1 命，每擊敗 2 隻小怪回 1 命\n站在不同高度可以閃過，但不得分";

        /// <summary>橫幅裡一行文字的寬度。超過會折行蓋到下一行。</summary>
        public const float TextWidth = 590f;
        private const float FrameWidth = 6f;

        // 0～3 是鍵四周的暗幕，4～7 是亮框；順序都是左、右、下、上。
        private readonly Image[] _spotlight = new Image[8];
        private GameSessionController _session;
        private RectTransform _root;
        private GameObject _score;
        private GameObject _banner;
        private Text _message;
        private Text _tip;
        private GameObject _keycap;
        private Text _keycapLabel;

        public static bool IsDone => PlayerPrefs.GetInt(PrefsKey, 0) != 0;

        public static string Message(TutorialStep step, bool waiting, bool touch)
        {
            string verb = touch ? "點亮起的" : "按";
            switch (step)
            {
                case TutorialStep.Red:
                    return waiting ? verb + KeyLabel(PadKey.Red, touch) + "，用紅光擋下紅色小怪" : "小怪來了！同高度、同顏色才擋得住";
                case TutorialStep.SwitchHeight:
                    return waiting ? verb + KeyLabel(PadKey.SwitchHeight, touch) + "，換到上面的高度" : "下一隻是綠色，走在上面";
                case TutorialStep.Green:
                    return waiting ? verb + KeyLabel(PadKey.Green, touch) + "，用綠光擋下綠色小怪" : "同高度了，等牠靠近";
                default:
                    return "擋下了！";
            }
        }

        /// <summary>三個版本各自的補充說明。</summary>
        public static string Tip(bool touch, bool web)
        {
            if (touch)
            {
                return web ? "請把手機橫放，用兩手拇指操作" : "用兩手拇指操作；按鍵位置可在設定調整";
            }

            return web ? "按鍵沒反應時，先點一下遊戲畫面" : "按鍵可在設定更改；Esc 暫停";
        }

        private static string KeyLabel(PadKey key, bool touch)
        {
            if (!touch)
            {
                return " " + ColorKeySettings.KeyName(key) + " ";
            }

            return key == PadKey.SwitchHeight ? "「換高」" : key == PadKey.Red ? "「紅」" : "「綠」";
        }

        private static bool IsTouch => !ColorKeySettings.IsAvailable;

        private static bool IsWeb
        {
            get
            {
#if UNITY_WEBGL
                return true;
#else
                return false;
#endif
            }
        }

        public void Build(RectTransform root, GameObject score, Font font)
        {
            _root = root;
            _score = score;
            for (int i = 0; i < _spotlight.Length; i++)
            {
                _spotlight[i] = AddImage("Spotlight" + i, i < 4 ? new Color(0f, 0f, 0f, 0.55f) : Color.white);
                RectTransform rt = _spotlight[i].rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.zero;
                rt.pivot = Vector2.zero;
            }

            // HUD 頂欄 56 到跑道上緣 128 之間（04 第 2 節）。
            Image banner = AddImage("Banner", new Color(0.09f, 0.09f, 0.11f, 0.94f));
            _banner = banner.gameObject;
            Place(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(600f, 64f));
            _message = AddText(banner.rectTransform, font, 24, Palette.HudText, new Vector2(0f, 14f));
            _tip = AddText(banner.rectTransform, font, 24, Palette.HudMuted, new Vector2(0f, -14f));

            Image keycap = AddImage("Keycap", Palette.HudText);
            _keycap = keycap.gameObject;
            Place(keycap.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(180f, 72f));
            _keycapLabel = AddText(keycap.rectTransform, font, 48, Palette.CameraClear, Vector2.zero);

            _score.transform.SetAsLastSibling();
        }

        /// <summary>起跳結束、進入 Tutorial 階段時由 StartMenuView 呼叫。面板平常關著，不收事件。</summary>
        public void Show(GameSessionController session)
        {
            _session = session;
            gameObject.SetActive(true);
            Refresh();
        }

        /// <summary>看完分數規則：記下已完成，開始正式對局。</summary>
        public void Finish()
        {
            PlayerPrefs.SetInt(PrefsKey, 1);
            PlayerPrefs.Save();
            _session.StartNew();
        }

        private void OnEnable()
        {
            if (_session != null)
            {
                _session.TutorialChanged += Refresh;
                _session.PauseChanged += OnPauseChanged;
                _session.PhaseChanged += OnPhaseChanged;
            }
        }

        private void OnDisable()
        {
            if (_session != null)
            {
                _session.TutorialChanged -= Refresh;
                _session.PauseChanged -= OnPauseChanged;
                _session.PhaseChanged -= OnPhaseChanged;
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase != GamePhase.Tutorial)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnPauseChanged(bool paused)
        {
            Refresh();
        }

        private void Update()
        {
            // 亮框閃爍。旋轉或改變視窗大小時一起重排。
            if (_spotlight[4].gameObject.activeSelf)
            {
                PlaceSpotlight();
                Color color = FrameColor(_session.Simulation.TutorialStep);
                color.a = 0.6f + 0.4f * Mathf.PingPong(Time.unscaledTime * 2f, 1f);
                for (int i = 4; i < 8; i++)
                {
                    _spotlight[i].color = color;
                }
            }
        }

        private void Refresh()
        {
            TutorialStep step = _session.Simulation.TutorialStep;
            bool waiting = _session.Simulation.TutorialWaiting;
            // 這個面板蓋在暫停介面上，暫停與倒數時要讓開。
            bool visible = !_session.IsPaused;
            bool score = step == TutorialStep.Score && waiting;
            bool prompt = visible && waiting && !score;

            _score.SetActive(visible && score);
            _banner.SetActive(visible && !score);
            _message.text = Message(step, waiting, IsTouch);
            _tip.text = Tip(IsTouch, IsWeb);
            _keycap.SetActive(prompt && !IsTouch);
            if (prompt)
            {
                _keycapLabel.text = ColorKeySettings.KeyName(KeyOf(step));
            }

            foreach (Image part in _spotlight)
            {
                part.gameObject.SetActive(prompt && IsTouch);
            }

            if (prompt && IsTouch)
            {
                PlaceSpotlight();
            }
        }

        private static PadKey KeyOf(TutorialStep step)
        {
            return step == TutorialStep.Red ? PadKey.Red : step == TutorialStep.Green ? PadKey.Green : PadKey.SwitchHeight;
        }

        private static Color FrameColor(TutorialStep step)
        {
            return step == TutorialStep.Red ? Palette.Red : step == TutorialStep.Green ? Palette.Green : Palette.HudText;
        }

        /// <summary>在目前要按的虛擬鍵留洞，其餘壓暗。位置含玩家自訂（DEC-65）。</summary>
        private void PlaceSpotlight()
        {
            PadKey key = KeyOf(_session.Simulation.TutorialStep);
            Vector2 canvas = _root.rect.size;
            Vector2 center = PadLayoutSettings.CenterOf(key, canvas, PadLayoutSettings.AreaOf(_root));
            Vector2 half = PadLayoutSettings.SizeOf(key) * 0.5f;
            Vector2 min = center - half;
            Vector2 max = center + half;
            const float w = FrameWidth;
            SetRect(0, 0f, 0f, min.x, canvas.y);
            SetRect(1, max.x, 0f, canvas.x, canvas.y);
            SetRect(2, min.x, 0f, max.x, min.y);
            SetRect(3, min.x, max.y, max.x, canvas.y);
            SetRect(4, min.x - w, min.y - w, min.x, max.y + w);
            SetRect(5, max.x, min.y - w, max.x + w, max.y + w);
            SetRect(6, min.x, min.y - w, max.x, min.y);
            SetRect(7, min.x, max.y, max.x, max.y + w);
        }

        private void SetRect(int index, float xMin, float yMin, float xMax, float yMax)
        {
            RectTransform rt = _spotlight[index].rectTransform;
            rt.anchoredPosition = new Vector2(xMin, yMin);
            rt.sizeDelta = new Vector2(xMax - xMin, yMax - yMin);
        }

        private Image AddImage(string objectName, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(_root, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text AddText(RectTransform parent, Font font, int size, Color color, Vector2 position)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Place(rt, new Vector2(0.5f, 0.5f), position, new Vector2(TextWidth, 64f));
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }
    }
}
