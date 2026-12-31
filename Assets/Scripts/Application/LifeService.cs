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
        /// <summary>真的多了一命才通知；滿命時不會。</summary>
        public event Action Healed;

        private int _killsTowardHeal;

        public void Reset()
        {
            Lives = GameBalance.PlayerLives;
            _killsTowardHeal = 0;
            LivesChanged?.Invoke(Lives);
        }

        /// <summary>FR-19、DEC-79。擊殺數每滿 2 隻回 1 命，扣命後從 0 重數；滿命時照樣計數但不回；已陣亡不能復活。</summary>
        public void CountMobKills(int kills)
        {
            _killsTowardHeal += kills;
            while (_killsTowardHeal >= GameBalance.KillsPerHeal)
            {
                _killsTowardHeal -= GameBalance.KillsPerHeal;
                if (Lives > 0 && Lives < GameBalance.PlayerLives)
                {
                    Lives++;
                    LivesChanged?.Invoke(Lives);
                    Healed?.Invoke();
                }
            }
        }

        public void LoseOne()
        {
            if (Lives <= 0)
            {
                return;
            }

            Lives--;
            _killsTowardHeal = 0; // 被撞後重新數，否則撞一次加殺一隻就回血，像是撞擊也算擊殺。
            LivesChanged?.Invoke(Lives);
            if (Lives == 0)
            {
                Died?.Invoke();
            }
        }
    }
}
