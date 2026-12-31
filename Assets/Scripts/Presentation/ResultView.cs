using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Presentation
{
    /// <summary>C-16。本次分數、最高分、重來、回到主畫面。不自己比較或寫入最高分。</summary>
    public sealed class ResultView : MonoBehaviour
    {
        [SerializeField] private GameSessionController session;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text scoreValue;
        [SerializeField] private Text highScoreValue;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;

        public void Configure(GameSessionController controller, GameObject resultPanel, Text score, Text highScore, Button restart, Button menu)
        {
            session = controller;
            panel = resultPanel;
            scoreValue = score;
            highScoreValue = highScore;
            restartButton = restart;
            menuButton = menu;
        }

        private void OnEnable()
        {
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(OnRestart);
            }

            if (menuButton != null)
            {
                menuButton.onClick.AddListener(OnMenu);
            }

            if (session != null)
            {
                session.PhaseChanged += OnPhaseChanged;
                OnPhaseChanged(session.Phase);
            }
        }

        private void OnDisable()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(OnRestart);
            }

            if (menuButton != null)
            {
                menuButton.onClick.RemoveListener(OnMenu);
            }

            if (session != null)
            {
                session.PhaseChanged -= OnPhaseChanged;
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase != GamePhase.Result)
            {
                SetShown(false);
            }
        }

        // 階段切到 Result 的同一幀就開始墜落；這裡下一幀才檢查，所以不會搶先出現（FR-18）。
        private void Update()
        {
            if (session != null && session.Phase == GamePhase.Result && !session.PlayerFalling)
            {
                SetShown(true);
            }
        }

        private void SetShown(bool show)
        {
            if (show && panel != null && !panel.activeSelf)
            {
                if (scoreValue != null) scoreValue.text = session.Total.ToString();
                if (highScoreValue != null) highScoreValue.text = session.HighScore.ToString();
            }

            if (panel != null && panel.activeSelf != show)
            {
                panel.SetActive(show);
            }
        }

        private void OnMenu()
        {
            session?.ReturnToMenu();
        }

        private void OnRestart()
        {
            if (session != null)
            {
                session.StartTakeoff(false);
            }
        }
    }
}
