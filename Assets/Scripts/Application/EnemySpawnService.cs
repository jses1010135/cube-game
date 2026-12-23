using System.Collections.Generic;
using CubeRhythm.Contracts;

namespace CubeRhythm.Application
{
    /// <summary>C-06。間距、上限 2、清場、0.25 公里抑制（§5.5、INV-02、DEC-08、DEC-09）。</summary>
    public sealed class EnemySpawnService
    {
        private readonly List<MobState> _alive = new List<MobState>();
        private int _nextId = 1;

        public float MobResumeAtPixels { get; private set; }
        public IReadOnlyList<MobState> Alive => _alive;

        public void Reset()
        {
            _alive.Clear();
            _nextId = 1;
            MobResumeAtPixels = 0f;
        }

        /// <summary>BOSS 出現時清場。不加擊殺分（INV-05）。</summary>
        public void ClearWithoutScore()
        {
            _alive.Clear();
        }

        public void SetResumeAt(float distancePixels)
        {
            MobResumeAtPixels = distancePixels;
        }

        /// <summary>
        /// 每個模擬步最多嘗試一次。失敗條件：BOSS 在場、距離未到恢復點、
        /// 或與任一存活者水平距離小於 280 + 本次隨機 [0, 320]。沒有同時人數上限（INV-02）。
        /// 隨機呼叫順序：Value01（間距）→ Int(0,2) 跑道 → Int(0,3) 外形 → Int(0,2) 顏色。
        /// </summary>
        public bool TrySpawn(float distancePixels, bool bossActive, float spawnX, IRandomSource rng)
        {
            if (bossActive || distancePixels < MobResumeAtPixels)
            {
                return false;
            }

            float required = GameBalance.MobMinGapPx + GameBalance.MobExtraGapPx * Clamp01(rng.Value01());
            for (int i = 0; i < _alive.Count; i++)
            {
                float gap = spawnX - _alive[i].X;
                if (gap < 0f)
                {
                    gap = -gap;
                }

                if (gap < required)
                {
                    return false;
                }
            }

            var state = new MobState
            {
                Id = _nextId++,
                Lane = rng.Int(0, 2) == 0 ? Lane.Low : Lane.High,
                Shape = (EnemyShape)rng.Int(0, 3),
                Color = rng.Int(0, 2) == 0 ? LightColor.Red : LightColor.Green,
                Hp = GameBalance.MobHp,
                X = spawnX,
                PreviousX = spawnX,
                Heading = MobHeading.Left
            };
            _alive.Add(state);
            return true;
        }

        /// <summary>測試與場景組裝用：直接放一隻已定義好的小怪。沒有編號時自動配號。</summary>
        public MobState SpawnDefined(MobState state)
        {
            if (state.Id <= 0)
            {
                state.Id = _nextId++;
            }
            else if (state.Id >= _nextId)
            {
                _nextId = state.Id + 1;
            }

            state.PreviousX = state.X;
            _alive.Add(state);
            return state;
        }

        /// <summary>模擬步開始時記下每隻小怪目前的 X，供畫面補間（DEC-64）。</summary>
        public void RecordPreviousPositions()
        {
            for (int i = 0; i < _alive.Count; i++)
            {
                _alive[i].PreviousX = _alive[i].X;
            }
        }

        public void MoveAll(float stepPixels)
        {
            for (int i = 0; i < _alive.Count; i++)
            {
                _alive[i].Move(stepPixels);
            }
        }

        /// <summary>
        /// DEC-52。朝向那一側的邊緣碰到鏡頭就折返並對齊。不回收、不計分。
        /// 朝左、人還在右緣外的小怪不會因此折返。回傳折返數量。
        /// </summary>
        public int ReverseAtCameraEdges(float cameraLeft, float cameraRight, float mobHalfWidth)
        {
            int reversed = 0;
            for (int i = 0; i < _alive.Count; i++)
            {
                MobState mob = _alive[i];
                if (mob.Heading == MobHeading.Right && mob.X + mobHalfWidth >= cameraRight)
                {
                    mob.X = cameraRight - mobHalfWidth;
                    mob.FlipHeading();
                    reversed++;
                }
                else if (mob.Heading == MobHeading.Left && mob.X - mobHalfWidth <= cameraLeft)
                {
                    mob.X = cameraLeft + mobHalfWidth;
                    mob.FlipHeading();
                    reversed++;
                }
            }

            return reversed;
        }

        public bool Remove(int id)
        {
            for (int i = 0; i < _alive.Count; i++)
            {
                if (_alive[i].Id == id)
                {
                    _alive.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        private static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }
    }
}
