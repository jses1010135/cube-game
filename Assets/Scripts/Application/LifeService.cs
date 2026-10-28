using System;
using CubeRhythm.Contracts;

namespace CubeRhythm.Application
{
    /// <summary>C-12。3 命與死亡事件。歸零只通知一次（DEC-30）。</summary>
    public sealed class LifeService : ILife
    {
        public int Lives { get; private set; } = GameBalance.PlayerLives;

        public event Action<int> LivesChanged;
        public event Action Died;

        public void Reset()
        {
            Lives = GameBalance.PlayerLives;
            LivesChanged?.Invoke(Lives);
        }

        public void LoseOne()
        {
            if (Lives <= 0)
            {
                return;
            }

            Lives--;
            LivesChanged?.Invoke(Lives);
            if (Lives == 0)
            {
                Died?.Invoke();
            }
        }
    }
}
