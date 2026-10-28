using CubeRhythm.Contracts;

namespace CubeRhythm.Application
{
    /// <summary>C-03。兩高度切換，立刻生效，沒有跳躍過程與無敵。</summary>
    public sealed class HeightSwitchController
    {
        public Lane Lane { get; private set; } = Lane.Low;

        public void Reset()
        {
            Lane = Lane.Low;
        }

        public void SwitchHeight()
        {
            Lane = Lane == Lane.Low ? Lane.High : Lane.Low;
        }
    }
}
