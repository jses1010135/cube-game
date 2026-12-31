using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Application
{
    /// <summary>C-04。出燈、`GameBalance.LightSimFrames`（15）個模擬步、拒絕刷新與換色（INV-01）。</summary>
    public sealed class LightSignalController
    {
        public LightColor Color { get; private set; } = LightColor.None;
        public int FramesRemaining { get; private set; }
        private int _slashCount;

        /// <summary>FR-17、DEC-77。目前（或上一次）的揮砍動作。只供畫面。</summary>
        public SlashMotion Motion => (SlashMotion)(Mathf.Max(0, _slashCount - 1) % 3);

        /// <summary>揮砍動畫格 0～4，每格 3 個模擬步。無燈時沒有意義。</summary>
        public int AnimationFrame => (GameBalance.LightSimFrames - FramesRemaining) / 3;

        public void Reset()
        {
            Color = LightColor.None;
            FramesRemaining = 0;
            _slashCount = 0;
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
            _slashCount++;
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
