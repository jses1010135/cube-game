using System;

namespace CubeRhythm.Contracts
{
    public interface ILife
    {
        int Lives { get; }
        event Action<int> LivesChanged;
        event Action Died;
    }
}
