using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Presentation
{
    /// <summary>C-16。本次分數、最高分、重來。不自己比較或寫入最高分。</summary>
    public sealed class ResultView : MonoBehaviour
    {
        [SerializeField] private GameSessionController session;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text scoreValue;
        [SerializeField] private Text highScoreValue;
        [SerializeField] private Button restartButton;

        public void Configure(GameSessionController controller, GameObject resultPanel, Text score, Text highScore, Button restart)
        {
            session = controller;
            panel = resultPanel;
            scoreValue = score;
            highScoreValue = highScore;
            restartButton = restart;
        }

        private void OnEnable()
        {
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(OnRestart);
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

            if (session != null)
            {
                session.PhaseChanged -= OnPhaseChanged;
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            bool show = phase == GamePhase.Result;
            if (show)
            {
                if (scoreValue != null) scoreValue.text = session.Total.ToString();
                if (highScoreValue != null) highScoreValue.text = session.HighScore.ToString();
            }

            if (panel != null && panel.activeSelf != show)
            {
                panel.SetActive(show);
            }
        }

        private void OnRestart()
        {
            if (session != null)
            {
                session.StartNew();
            }
        }
    }
}
