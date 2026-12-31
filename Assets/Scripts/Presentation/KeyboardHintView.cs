using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// C-22、FR-11。桌面建置在虛擬鍵的位置顯示半透明輸入引導（DEC-50）。
    /// 只顯示，不擋射線。Editor 預設不顯示，可用 showInEditor 預覽。
    /// </summary>
    public sealed class KeyboardHintView : MonoBehaviour
    {
        [SerializeField] private GameSessionController session;
        [SerializeField] private GameObject root;
        [SerializeField] private bool showInEditor;

        public void Configure(GameSessionController controller, GameObject hintRoot)
        {
            session = controller;
            root = hintRoot;
        }

        public bool ShouldShowOnThisBuild()
        {
#if UNITY_EDITOR
            return showInEditor;
#elif UNITY_STANDALONE
            return true;
#elif UNITY_WEBGL
            return !UnityEngine.Application.isMobilePlatform;
#else
            return false;
#endif
        }

        private void Awake()
        {
            // DEC-60。右下角：紅左、綠右。手機的虛擬鍵另外上移（DEC-72）。
            PlaceHint("RedHint", VirtualPadView.RedKeyPosition);
            PlaceHint("GreenHint", VirtualPadView.GreenKeyPosition);
        }

        private void PlaceHint(string blockName, Vector2 anchoredPosition)
        {
            Transform scope = root != null ? root.transform : transform;
            Transform block = scope.Find(blockName);
            if (block == null)
            {
                return;
            }

            RectTransform rt = block.GetComponent<RectTransform>();
            if (rt == null)
            {
                return;
            }

            VirtualPadView.PlaceColorKey(rt, anchoredPosition);
        }

        private void OnEnable()
        {
            ColorKeySettings.Changed += RefreshKeyLabels;
            RefreshKeyLabels();
            if (session != null)
            {
                session.PhaseChanged += OnPhaseChanged;
                OnPhaseChanged(session.Phase);
            }
            else
            {
                SetVisible(ShouldShowOnThisBuild());
            }
        }

        private void OnDisable()
        {
            ColorKeySettings.Changed -= RefreshKeyLabels;
            if (session != null)
            {
                session.PhaseChanged -= OnPhaseChanged;
            }
        }

        private void RefreshKeyLabels()
        {
            SetBlockLabel("LeftHint", ColorKeySettings.Hint(PadKey.SwitchHeight));
            SetBlockLabel("RedHint", ColorKeySettings.Hint(PadKey.Red));
            SetBlockLabel("GreenHint", ColorKeySettings.Hint(PadKey.Green));
        }

        private void SetBlockLabel(string blockName, string value)
        {
            Transform scope = root != null ? root.transform : transform;
            Transform block = scope.Find(blockName);
            if (block == null)
            {
                return;
            }

            Transform label = block.Find("Label");
            if (label == null)
            {
                return;
            }

            Text text = label.GetComponent<Text>();
            if (text != null)
            {
                text.text = value;
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            SetVisible((phase == GamePhase.Playing || phase == GamePhase.Boss || phase == GamePhase.Tutorial) && ShouldShowOnThisBuild());
        }

        private void SetVisible(bool visible)
        {
            GameObject target = root != null ? root : gameObject;
            if (target == gameObject)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    transform.GetChild(i).gameObject.SetActive(visible);
                }

                return;
            }

            if (target.activeSelf != visible)
            {
                target.SetActive(visible);
            }
        }
    }
}
