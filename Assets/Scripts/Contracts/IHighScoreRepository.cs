namespace CubeRhythm.Contracts
{
    public interface IHighScoreRepository
    {
        int Load();
        /// <summary>只有 score 大於已存值才寫入。</summary>
        void SaveIfHigher(int score);
    }
}
