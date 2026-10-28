namespace CubeRhythm.Contracts
{
    public interface IPlayerCommand
    {
        void SwitchHeight();
        /// <summary>已有燈號時回傳 false，不刷新、不換色。</summary>
        bool TryActivateLight(LightColor color);
    }
}
