using CubeRhythm.Contracts;

namespace CubeRhythm.Application
{
    /// <summary>C-02。加速、上限、凍結、每步像素。內部用千分像素整數（DEC-27）。</summary>
    public sealed class WorldSpeedService
    {
        public int SpeedQuantum { get; private set; } = SimQuantum.SpeedInitial;
        public bool IsFrozen { get; private set; }
        public int FrozenSpeedQuantum { get; private set; }

        public float CurrentSpeed => SimQuantum.ToPixels(SpeedQuantum);
        public float FrozenSpeed => SimQuantum.ToPixels(FrozenSpeedQuantum);

        public void Reset()
        {
            SpeedQuantum = SimQuantum.SpeedInitial;
            IsFrozen = false;
            FrozenSpeedQuantum = 0;
        }

        /// <summary>未凍結且未達上限時 +1 量子（0.001 像素）。</summary>
        public void AccelerateOneStep()
        {
            if (IsFrozen)
            {
                return;
            }

            if (SpeedQuantum < SimQuantum.SpeedMax)
            {
                SpeedQuantum += SimQuantum.SpeedAccel;
            }
        }

        public void Freeze()
        {
            if (IsFrozen)
            {
                return;
            }

            IsFrozen = true;
            FrozenSpeedQuantum = SpeedQuantum;
        }

        /// <summary>解除凍結。速度數值維持凍結當下的值，不重設回初速。</summary>
        public void Unfreeze()
        {
            IsFrozen = false;
        }
    }
}
