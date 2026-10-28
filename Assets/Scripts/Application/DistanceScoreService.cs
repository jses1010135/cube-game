using CubeRhythm.Contracts;

namespace CubeRhythm.Application
{
    /// <summary>C-10。距離像素、200 px 計分、公里門檻。整數量子（DEC-27）。</summary>
    public sealed class DistanceScoreService
    {
        public long DistanceQuantum { get; private set; }
        public long RemainderQuantum { get; private set; }
        public bool DistanceScorePaused { get; private set; }
        public long NextBossAtQuantum { get; private set; } = SimQuantum.Kilometer;

        public float DistancePixels => SimQuantum.ToPixels(DistanceQuantum);

        public void Reset()
        {
            DistanceQuantum = 0;
            RemainderQuantum = 0;
            DistanceScorePaused = false;
            NextBossAtQuantum = SimQuantum.Kilometer;
        }

        /// <summary>
        /// 未暫停時距離與餘數都增加，每滿 200 px 回報 1 分。
        /// 暫停（含 BOSS，INV-03）時距離與餘數都不增加，回傳 0。
        /// </summary>
        public int AddTravel(int speedQuantum)
        {
            if (speedQuantum <= 0 || DistanceScorePaused)
            {
                return 0;
            }

            DistanceQuantum += speedQuantum;

            RemainderQuantum += speedQuantum;
            int points = 0;
            while (RemainderQuantum >= SimQuantum.Point)
            {
                RemainderQuantum -= SimQuantum.Point;
                points++;
            }

            return points;
        }

        /// <summary>跨過下一個 20,000 px 門檻時回傳 true，並把門檻推進一公里。一次只吃一個。</summary>
        public bool TryConsumeKilometer()
        {
            if (DistanceQuantum < NextBossAtQuantum)
            {
                return false;
            }

            NextBossAtQuantum += SimQuantum.Kilometer;
            return true;
        }

        public void PauseDistanceScore()
        {
            DistanceScorePaused = true;
        }

        public void ResumeDistanceScore()
        {
            DistanceScorePaused = false;
        }
    }
}
