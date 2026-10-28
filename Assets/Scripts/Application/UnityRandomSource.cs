using CubeRhythm.Contracts;

namespace CubeRhythm.Application
{
    /// <summary>X-02。轉呼叫 UnityEngine.Random。</summary>
    public sealed class UnityRandomSource : IRandomSource
    {
        public float Value01()
        {
            return UnityEngine.Random.value;
        }

        public int Int(int minInclusive, int maxExclusive)
        {
            return UnityEngine.Random.Range(minInclusive, maxExclusive);
        }
    }
}
