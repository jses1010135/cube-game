using System;
using CubeRhythm.Contracts;

namespace CubeRhythm.Application
{
    /// <summary>C-11。擊殺分與總分。INV-04：Total = Distance + Kill。</summary>
    public sealed class ScoreService : IScore
    {
        public int DistanceScore { get; private set; }
        public int KillScore { get; private set; }
        public int Total => DistanceScore + KillScore;

        public event Action<int> ScoreChanged;

        public void Reset()
        {
            DistanceScore = 0;
            KillScore = 0;
            ScoreChanged?.Invoke(Total);
        }

        public void AddDistance(int points)
        {
            if (points <= 0)
            {
                return;
            }

            DistanceScore += points;
            ScoreChanged?.Invoke(Total);
        }

        public void AddKill(int points)
        {
            if (points <= 0)
            {
                return;
            }

            KillScore += points;
            ScoreChanged?.Invoke(Total);
        }
    }
}
