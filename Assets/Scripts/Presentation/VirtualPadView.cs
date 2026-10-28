using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// C-14。左換高、右下角紅綠左右排列（紅左、綠右，DEC-60）。Editor、iOS、Android 顯示；桌面玩家建置關閉（DEC-16）。
    /// 安全區只內縮，不把鍵推進碰撞區（DEC-36）。
    /// </summary>
    public sealed class VirtualPadView : MonoBehaviour
    {
        /// <summary>參考解析度下鍵與碰撞區的空隙（LAY-03、LAY-06）。</summary>
        public const float MaxSafeAreaShift = 20f;

        /// <summary>DEC-60。顏色鍵的尺寸與右下角錨點位置；桌面輸入引導共用。</summary>
        public static readonly Vector2 ColorKeySize = new Vector2(92f, 84f);
        public const float ColorKeyMargin = 20f;
        public const float ColorKeyGap = 12f;
        public static readonly Vector2 GreenKeyPosition = new Vector2(-ColorKeyMargin, ColorKeyMargin);
        public static readonly Vector2 RedKeyPosition = new Vector2(-ColorKeyMargin - ColorKeySize.x - ColorKeyGap, ColorKeyMargin);

        /// <summary>錨在右下角，pivot 也在右下角。</summary>
        public static void PlaceColorKey(RectTransform rt, Vector2 anchoredPosition)
        {
            if (rt == null)
            {
                return;
            }

            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = ColorKeySize;
        }

        [SerializeField] private GameSessionController session;
        [SerializeField] private Button switchHeightButton;
        [SerializeField] private Button redButton;
        [SerializeField] private Button greenButton;
        [SerializeField] private RectTransform leftGroup;
        [SerializeField] private RectTransform rightGroup;
        [SerializeField] private GameObject root;

        public void Configure(GameSessionController controller, Button switchHeight, Button red, Button green, RectTransform left, RectTransform right, GameObject padRoot)
        {
            session = controller;
            switchHeightButton = switchHeight;
            redButton = red;
            greenButton = green;
            leftGroup = left;
            rightGroup = right;
            root = padRoot;
        }

        public static bool ShouldShowOnThisBuild()
        {
#if UNITY_EDITOR
            return true;
#elif UNITY_IOS || UNITY_ANDROID
            return true;
#elif UNITY_WEBGL
            return UnityEngine.Application.isMobilePlatform;
#else
            return false;
#endif
        }

        private PointerDownTrigger _switchTrigger;
        private PointerDownTrigger _redTrigger;
        private PointerDownTrigger _greenTrigger;

        private void Awake()
        {
            GameObject target = root != null ? root : gameObject;
            if (!ShouldShowOnThisBuild())
            {
                target.SetActive(false);
            }

            // DEC-45：按下當幀觸發。Button 只留做按壓變色，不掛 onClick。
            _switchTrigger = PointerDownTrigger.On(switchHeightButton);
            _redTrigger = PointerDownTrigger.On(redButton);
            _greenTrigger = PointerDownTrigger.On(greenButton);

            // DEC-60。舊場景的右群組錨在右上角，這裡改到右下角，不必重建場景。
            if (rightGroup != null)
            {
                rightGroup.anchorMin = new Vector2(1f, 0f);
                rightGroup.anchorMax = new Vector2(1f, 0f);
                rightGroup.pivot = new Vector2(1f, 0f);
                rightGroup.sizeDelta = Vector2.zero;
            }

            if (redButton != null) PlaceColorKey(redButton.GetComponent<RectTransform>(), RedKeyPosition);
            if (greenButton != null) PlaceColorKey(greenButton.GetComponent<RectTransform>(), GreenKeyPosition);
        }

        private void OnEnable()
        {
            if (_switchTrigger != null) _switchTrigger.Pressed += OnSwitchHeight;
            if (_redTrigger != null) _redTrigger.Pressed += OnRed;
            if (_greenTrigger != null) _greenTrigger.Pressed += OnGreen;
            if (session != null)
            {
                session.PhaseChanged += OnPhaseChanged;
                OnPhaseChanged(session.Phase);
            }

            ApplySafeArea();
        }

        private void OnDisable()
        {
            if (_switchTrigger != null) _switchTrigger.Pressed -= OnSwitchHeight;
            if (_redTrigger != null) _redTrigger.Pressed -= OnRed;
            if (_greenTrigger != null) _greenTrigger.Pressed -= OnGreen;
            if (session != null)
            {
                session.PhaseChanged -= OnPhaseChanged;
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            bool show = (phase == GamePhase.Playing || phase == GamePhase.Boss) && ShouldShowOnThisBuild();
            SetButtonsVisible(show);
        }

        private void SetButtonsVisible(bool visible)
        {
            if (leftGroup != null && leftGroup.gameObject.activeSelf != visible) leftGroup.gameObject.SetActive(visible);
            if (rightGroup != null && rightGroup.gameObject.activeSelf != visible) rightGroup.gameObject.SetActive(visible);
        }

        private void ApplySafeArea()
        {
            if (Screen.width <= 0)
            {
                return;
            }

            Rect safe = Screen.safeArea;
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            float leftInset = Mathf.Clamp(safe.xMin / scale, 0f, MaxSafeAreaShift);
            float rightInset = Mathf.Clamp((Screen.width - safe.xMax) / scale, 0f, MaxSafeAreaShift);
            float bottomInset = Mathf.Clamp(safe.yMin / scale, 0f, MaxSafeAreaShift);

            if (leftGroup != null)
            {
                Vector2 p = leftGroup.anchoredPosition;
                leftGroup.anchoredPosition = new Vector2(leftInset, p.y);
            }

            if (rightGroup != null)
            {
                rightGroup.anchoredPosition = new Vector2(-rightInset, bottomInset);
            }
        }

        private void OnSwitchHeight()
        {
            session?.SwitchHeight();
        }

        private void OnRed()
        {
            session?.TryActivateLight(LightColor.Red);
        }

        private void OnGreen()
        {
            session?.TryActivateLight(LightColor.Green);
        }
    }
}
