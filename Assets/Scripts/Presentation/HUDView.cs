using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Presentation
{
    /// <summary>C-15。分數、可選距離、最高分、三格生命。只訂閱事件，不回查敵人。</summary>
    public sealed class HUDView : MonoBehaviour
    {
        [SerializeField] private GameSessionController session;
        [SerializeField] private Text scoreValue;
        [SerializeField] private Text distanceValue;
        [SerializeField] private Image[] lifeCells;
        [SerializeField] private GameObject root;
        [SerializeField] private Button pauseButton;
        [SerializeField] private bool showDistance = true;
        private static readonly Color LostLife = new Color(1f, 1f, 1f, 0.2f);
        private Text _highScoreValue;

        public void Configure(GameSessionController controller, Text score, Text distance, Image[] lives, GameObject hudRoot, Button pause = null)
        {
            session = controller;
            scoreValue = score;
            distanceValue = distance;
            lifeCells = lives;
            root = hudRoot;
            pauseButton = pause;
        }

        private void Awake()
        {
            // DEC-68。複製公尺文字放進同一個置中群組，不必重建場景。
            if (distanceValue != null)
            {
                _highScoreValue = Instantiate(distanceValue, distanceValue.transform.parent);
                _highScoreValue.name = "HighScoreValue";
            }
        }

        private void OnEnable()
        {
            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(OnPause);
            }

            if (session == null)
            {
                return;
            }

            session.ScoreChanged += OnScoreChanged;
            session.LivesChanged += OnLivesChanged;
            session.PhaseChanged += OnPhaseChanged;
            OnScoreChanged(session.Total);
            OnLivesChanged(session.Lives);
            OnPhaseChanged(session.Phase);
        }

        private void OnDisable()
        {
            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(OnPause);
            }

            if (session == null)
            {
                return;
            }

            session.ScoreChanged -= OnScoreChanged;
            session.LivesChanged -= OnLivesChanged;
            session.PhaseChanged -= OnPhaseChanged;
        }

        private void LateUpdate()
        {
            if (distanceValue == null || session == null)
            {
                return;
            }

            if (!showDistance)
            {
                if (distanceValue.enabled)
                {
                    distanceValue.enabled = false;
                }

                return;
            }

            int meters = Mathf.FloorToInt(session.DistancePixels / GameBalance.PixelsPerMeter);
            distanceValue.text = meters + " m";
        }

        /// <summary>FR-10。暫停鈕用 onClick（放開才觸發）即可，它不是節奏操作。</summary>
        private void OnPause()
        {
            if (session != null)
            {
                session.Pause();
            }
        }

        private void OnScoreChanged(int total)
        {
            if (scoreValue != null)
            {
                scoreValue.text = "分數 " + total;
            }

            if (_highScoreValue != null)
            {
                // 存檔每 3 秒才寫一次，破紀錄時直接跟著目前分數。
                // 教學的擊殺分不算紀錄（DEC-71）。
                int current = session.Phase == GamePhase.Tutorial ? 0 : total;
                _highScoreValue.text = "最高分 " + Mathf.Max(session.HighScore, current);
            }
        }

        private void OnLivesChanged(int lives)
        {
            if (lifeCells != null)
            {
                for (int i = 0; i < lifeCells.Length; i++)
                {
                    if (lifeCells[i] != null)
                    {
                        lifeCells[i].color = i < lives ? Color.white : LostLife;
                    }
                }
            }

            if (lives <= 0)
            {
                SetRootActive(false);
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            SetRootActive(phase == GamePhase.Playing || phase == GamePhase.Boss || phase == GamePhase.Tutorial);
        }

        private void SetRootActive(bool active)
        {
            GameObject target = root != null ? root : gameObject;
            if (target == gameObject)
            {
                // 不關閉自己，否則收不到重來後的事件；改為關閉子物件。
                for (int i = 0; i < transform.childCount; i++)
                {
                    transform.GetChild(i).gameObject.SetActive(active);
                }

                return;
            }

            if (target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }
    }
}
