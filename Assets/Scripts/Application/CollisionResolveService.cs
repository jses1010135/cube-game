using System.Collections.Generic;
using CubeRhythm.Contracts;

namespace CubeRhythm.Application
{
    /// <summary>
    /// X-04。軸對齊矩形。接觸判定用水平區間的閉區間重疊；高度用 Lane 列舉比較，
    /// 這樣不同高度的「閃躲」也算一次接觸（§3.2）。
    /// </summary>
    public readonly struct Aabb
    {
        public readonly float CenterX;
        public readonly float HalfWidth;

        public Aabb(float centerX, float halfWidth)
        {
            CenterX = centerX;
            HalfWidth = halfWidth;
        }

        public float Left => CenterX - HalfWidth;
        public float Right => CenterX + HalfWidth;

        public bool OverlapsHorizontally(in Aabb other)
        {
            return Left <= other.Right && other.Left <= Right;
        }
    }

    /// <summary>一個模擬步的接觸結算結果。</summary>
    public struct ContactOutcome
    {
        public int PlayerHits;
        public int MobsKilled;
        /// <summary>失敗接觸時碰到主角而消滅的小怪數（DEC-47）。不加擊殺分。</summary>
        public int MobsConsumed;
        public int LastKilledMobId;
        public bool BossDamaged;
        public bool BossDefeated;
        public bool BossContacted;

        public bool PlayerHit => PlayerHits > 0;
        public bool MobKilled => MobsKilled > 0;
    }

    /// <summary>C-08。同一次重疊只結算一次；格擋／失敗／閃躲（§5.4、DEC-07、DEC-13、DEC-47）。</summary>
    public sealed class CollisionResolveService
    {
        private readonly HashSet<int> _contacts = new HashSet<int>();
        private readonly HashSet<int> _present = new HashSet<int>();
        private readonly List<int> _toRemove = new List<int>();
        private readonly List<MobState> _scratch = new List<MobState>();

        public IReadOnlyCollection<int> Contacts => _contacts;

        public void ResetContacts()
        {
            _contacts.Clear();
        }

        public ContactOutcome Resolve(
            float playerX,
            float playerHalfWidth,
            Lane playerLane,
            LightColor playerLight,
            EnemySpawnService spawner,
            BossEncounterController boss,
            PlayfieldLayout layout,
            IRandomSource rng)
        {
            var outcome = new ContactOutcome();
            var player = new Aabb(playerX, playerHalfWidth);
            _present.Clear();

            _scratch.Clear();
            _scratch.AddRange(spawner.Alive);
            float mobHalf = layout.MobHalfWidth;
            for (int i = 0; i < _scratch.Count; i++)
            {
                MobState mob = _scratch[i];
                _present.Add(mob.Id);
                var box = new Aabb(mob.X, mobHalf);
                bool overlapping = box.OverlapsHorizontally(player);
                if (!overlapping)
                {
                    _contacts.Remove(mob.Id);
                    if (mob.PendingReverse)
                    {
                        // 已經穿過主角。只有第一次會反轉、由另一側再撞一次；
                        // 之後維持朝向往右離場（DEC-07 v1.2、INV-08）。
                        mob.PendingReverse = false;
                        if (!mob.HasReversed)
                        {
                            mob.HasReversed = true;
                            mob.FlipHeading();
                        }
                    }

                    continue;
                }

                if (_contacts.Contains(mob.Id))
                {
                    continue;
                }

                _contacts.Add(mob.Id);
                ResolveMob(mob, playerLane, playerLight, spawner, ref outcome);
            }

            if (boss.IsActive && boss.Runtime != null)
            {
                BossRuntime b = boss.Runtime;
                _present.Add(b.Id);
                var box = new Aabb(b.X, layout.BossHalfWidth);
                bool overlapping = box.OverlapsHorizontally(player);
                if (!overlapping)
                {
                    _contacts.Remove(b.Id);
                }
                else if (!_contacts.Contains(b.Id))
                {
                    _contacts.Add(b.Id);
                    ResolveBoss(b, boss, playerLane, playerLight, rng, ref outcome);
                }
            }

            PruneAbsent();
            return outcome;
        }

        private void ResolveMob(MobState mob, Lane playerLane, LightColor playerLight, EnemySpawnService spawner, ref ContactOutcome outcome)
        {
            if (mob.Lane != playerLane)
            {
                return;
            }

            if (playerLight != LightColor.None && playerLight == mob.Color)
            {
                mob.Hp--;
                if (mob.Hp <= 0)
                {
                    spawner.Remove(mob.Id);
                    _contacts.Remove(mob.Id);
                    outcome.MobsKilled++;
                    outcome.LastKilledMobId = mob.Id;
                    return;
                }

                mob.PendingReverse = true;
                return;
            }

            // 失敗：主角 −1，小怪碰到主角自己也 −1（DEC-47）。小怪生命是 1，所以當下消滅、不計分。
            outcome.PlayerHits++;
            mob.Hp--;
            if (mob.Hp <= 0)
            {
                spawner.Remove(mob.Id);
                _contacts.Remove(mob.Id);
                outcome.MobsConsumed++;
                return;
            }

            mob.PendingReverse = true;
        }

        private void ResolveBoss(BossRuntime b, BossEncounterController boss, Lane playerLane, LightColor playerLight, IRandomSource rng, ref ContactOutcome outcome)
        {
            outcome.BossContacted = true;
            if (b.Lane == playerLane)
            {
                if (playerLight != LightColor.None && playerLight == b.TelegraphColor)
                {
                    b.Hp--;
                    outcome.BossDamaged = true;
                    if (b.Hp <= 0)
                    {
                        outcome.BossDefeated = true;
                        _contacts.Remove(b.Id);
                        boss.Deactivate();
                        return;
                    }
                }
                else
                {
                    outcome.PlayerHits++;
                }
            }

            boss.BeginReturn(rng);
        }

        private void PruneAbsent()
        {
            _toRemove.Clear();
            foreach (int id in _contacts)
            {
                if (!_present.Contains(id))
                {
                    _toRemove.Add(id);
                }
            }

            for (int i = 0; i < _toRemove.Count; i++)
            {
                _contacts.Remove(_toRemove[i]);
            }
        }
    }
}
