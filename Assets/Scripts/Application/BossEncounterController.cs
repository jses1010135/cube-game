using System;
using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Application
{
    /// <summary>X-06。一隻 BOSS 的規則狀態。</summary>
    public sealed class BossRuntime
    {
        public int Id;
        public int SpawnIndex;
        public EnemyShape Shape;
        public Lane Lane;
        public LightColor TelegraphColor;
        public int Hp;
        public int MaxHp;
        public float AnchorX;
        public float X;
        /// <summary>上一個模擬步結束時的 X。只供畫面補間，規則不讀（DEC-64）。</summary>
        public float PreviousX;
        public BossMotion Motion;
        public int StepsRemaining;
        public int PendingCooldownSteps;

        /// <summary>補間後的畫面 X。alpha 0 是上一步、1 是最新一步。</summary>
        public float RenderX(float alpha)
        {
            return PreviousX + (X - PreviousX) * alpha;
        }
    }

    /// <summary>C-09。預兆、衝刺、回錨點、冷卻、生命（§3.4、§5.5、DEC-06、DEC-11、DEC-12）。</summary>
    public sealed class BossEncounterController
    {
        public const int TelegraphSteps = 24; // 0.4 s × 60
        public const int IdOffset = 1_000_000;

        private int _nextId = 1;

        public bool IsActive { get; private set; }
        public int SpawnIndex { get; private set; }
        public BossRuntime Runtime { get; private set; }

        public void Reset()
        {
            IsActive = false;
            SpawnIndex = 0;
            Runtime = null;
            _nextId = 1;
        }

        /// <summary>
        /// 生成下一隻。生命 5 + (序號 − 1)。外形、跑道各隨機一次；預兆色另隨機。
        /// 隨機呼叫順序：Int(0,3) 外形 → Int(0,2) 跑道 → Int(0,2) 預兆色。
        /// </summary>
        public void SpawnNext(float anchorX, IRandomSource rng)
        {
            SpawnIndex++;
            Runtime = new BossRuntime
            {
                Id = IdOffset + _nextId++,
                SpawnIndex = SpawnIndex,
                Shape = (EnemyShape)rng.Int(0, 3),
                Lane = rng.Int(0, 2) == 0 ? Lane.Low : Lane.High,
                TelegraphColor = PickColor(rng),
                MaxHp = GameBalance.BossFirstHp + (SpawnIndex - 1) * GameBalance.BossHpIncrease,
                AnchorX = anchorX,
                X = anchorX,
                PreviousX = anchorX,
                Motion = BossMotion.Telegraph,
                StepsRemaining = TelegraphSteps
            };
            Runtime.Hp = Runtime.MaxHp;
            IsActive = true;
        }

        /// <summary>模擬步開始時記下目前 X，供畫面補間（DEC-64）。</summary>
        public void RecordPreviousPosition()
        {
            if (Runtime != null)
            {
                Runtime.PreviousX = Runtime.X;
            }
        }

        /// <summary>每個模擬步一次。預兆與冷卻倒數；衝刺與回程每步 2 × frozenSpeed。</summary>
        public void TickMotion(float frozenSpeed, float playerX, IRandomSource rng)
        {
            if (!IsActive || Runtime == null)
            {
                return;
            }

            float step = GameBalance.BossDashMultiplier * frozenSpeed;
            BossRuntime b = Runtime;
            switch (b.Motion)
            {
                case BossMotion.Telegraph:
                    b.StepsRemaining--;
                    if (b.StepsRemaining <= 0)
                    {
                        b.StepsRemaining = 0;
                        b.Motion = BossMotion.Dash;
                    }
                    break;

                case BossMotion.Dash:
                    b.X += playerX < b.AnchorX ? -step : step;
                    break;

                case BossMotion.Return:
                    {
                        float remaining = b.AnchorX - b.X;
                        float distance = Mathf.Abs(remaining);
                        if (distance <= step)
                        {
                            b.X = b.AnchorX;
                            b.Motion = BossMotion.Cooldown;
                            b.StepsRemaining = b.PendingCooldownSteps;
                        }
                        else
                        {
                            b.X += remaining > 0f ? step : -step;
                        }
                    }
                    break;

                case BossMotion.Cooldown:
                    b.StepsRemaining--;
                    if (b.StepsRemaining <= 0)
                    {
                        b.TelegraphColor = PickColor(rng);
                        b.StepsRemaining = TelegraphSteps;
                        b.Motion = BossMotion.Telegraph;
                    }
                    break;
            }
        }

        /// <summary>
        /// 接觸後回錨點 X。先重抽跑道（DEC-51），再抽回到錨點後的冷卻步數（DEC-12）。
        /// 隨機順序：Int(0,2) 跑道 → Value01() 冷卻秒數。
        /// </summary>
        public void BeginReturn(IRandomSource rng)
        {
            if (!IsActive || Runtime == null)
            {
                return;
            }

            Runtime.Lane = rng.Int(0, 2) == 0 ? Lane.Low : Lane.High;
            Runtime.Motion = BossMotion.Return;
            Runtime.PendingCooldownSteps = CooldownSteps(rng);
        }

        /// <summary>生命歸零時呼叫。不回錨點。</summary>
        public void Deactivate()
        {
            IsActive = false;
        }

        public static int CooldownSteps(IRandomSource rng)
        {
            float seconds = GameBalance.BossCooldownMinSeconds
                            + (GameBalance.BossCooldownMaxSeconds - GameBalance.BossCooldownMinSeconds) * Mathf.Clamp01(rng.Value01());
            return (int)Math.Round(seconds / GameBalance.SimStepSeconds, MidpointRounding.AwayFromZero);
        }

        private static LightColor PickColor(IRandomSource rng)
        {
            return rng.Int(0, 2) == 0 ? LightColor.Red : LightColor.Green;
        }
    }
}
