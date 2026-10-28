using System;

namespace CubeRhythm.Contracts
{
    public interface IScore
    {
        int Total { get; }
        event Action<int> ScoreChanged;
    }
}
