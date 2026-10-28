using CubeRhythm.Contracts;

namespace CubeRhythm.Application
{
    /// <summary>C-04。出燈、`GameBalance.LightSimFrames`（15）個模擬步、拒絕刷新與換色（INV-01）。</summary>
    public sealed class LightSignalController
    {
        public LightColor Color { get; private set; } = LightColor.None;
        public int FramesRemaining { get; private set; }

        public void Reset()
        {
            Color = LightColor.None;
            FramesRemaining = 0;
        }

        /// <summary>只在無燈時接受。成功時剩餘幀數設為 GameBalance.LightSimFrames。</summary>
        public bool TryActivateLight(LightColor color)
        {
            if (color == LightColor.None || Color != LightColor.None)
            {
                return false;
            }

            Color = color;
            FramesRemaining = GameBalance.LightSimFrames;
            return true;
        }

        /// <summary>每個模擬步結束時呼叫一次。歸零則回無燈。</summary>
        public void DecayOneStep()
        {
            if (FramesRemaining <= 0)
            {
                return;
            }

            FramesRemaining--;
            if (FramesRemaining == 0)
            {
                Color = LightColor.None;
            }
        }
    }
}
