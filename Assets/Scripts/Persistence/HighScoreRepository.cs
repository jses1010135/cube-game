using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Persistence
{
    /// <summary>C-17。本機最高分，只在更高時寫入。</summary>
    public sealed class HighScoreRepository : IHighScoreRepository
    {
        private readonly string _key;

        public HighScoreRepository(string key = GameBalance.HighScoreKey)
        {
            _key = string.IsNullOrEmpty(key) ? GameBalance.HighScoreKey : key;
        }

        public string Key => _key;

        public int Load()
        {
            return PlayerPrefs.GetInt(_key, 0);
        }

        public void SaveIfHigher(int score)
        {
            if (score <= Load())
            {
                return;
            }

            PlayerPrefs.SetInt(_key, score);
            PlayerPrefs.Save();
        }
    }
}
