namespace CubeRhythm.Contracts
{
    /// <summary>隨機縫（DEC-22）。正式用 UnityEngine.Random，測試用可重播序列。</summary>
    public interface IRandomSource
    {
        /// <summary>0 到 1，含兩端。</summary>
        float Value01();

        /// <summary>[minInclusive, maxExclusive) 的整數。</summary>
        int Int(int minInclusive, int maxExclusive);
    }
}
