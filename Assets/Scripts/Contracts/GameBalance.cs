namespace CubeRhythm.Contracts
{
    /// <summary>
    /// 系統規格書 §7.3 的平衡常數。規則數字只放這裡，服務不得另寫魔術數字。
    /// </summary>
    public static class GameBalance
    {
        public const float SimStepSeconds = 1f / 60f;
        public const float PixelsPerMeter = 20f;
        public const float PixelsPerDistancePoint = 200f;
        public const float PixelsPerKilometer = 20000f;
        public const float PixelsBeforeMobsResume = 5000f;
        public const int LightSimFrames = 15;
        public const int TakeoffSimSteps = 48; // 0.8 秒（DEC-76）
        public const float ResumeCountdownSeconds = 3f;
        public const float SpeedInitial = 6f;
        public const float SpeedMax = 13f;
        public const float SpeedAccelPerStep = 0.001f;
        public const int PlayerLives = 3;
        public const int KillsPerHeal = 2; // 每擊殺幾隻小怪回 1 命（DEC-79）
        public const int MobHp = 1;
        public const int MobMaxAlive = 2;
        public const float MobMinGapPx = 280f;
        public const float MobExtraGapPx = 320f;
        public const float MobSpeedMultiplier = 1f;
        public const int MobKillScore = 1;
        public const int BossFirstHp = 5;
        public const int BossHpIncrease = 1;
        public const int BossKillScore = 5;
        public const float BossTelegraphSeconds = 0.4f;
        public const float BossCooldownMinSeconds = 0.8f;
        public const float BossCooldownMaxSeconds = 1.5f;
        public const float BossDashMultiplier = 2f;
        public const string HighScoreKey = "cube_rhythm_high_score";
        public const int HighScoreSaveIntervalSteps = 180; // 3 秒（DEC-66）
        public const float TutorialSwitchGapPx = 330f; // 停下來等換高時，小怪中心與主角的距離（DEC-71）
        public const float TutorialLightLeadPx = 60f; // 停下來等出燈時離碰撞的距離，要小於 LightSimFrames × SpeedInitial
    }

    /// <summary>
    /// 速度與距離的整數量子（DEC-27）。1 像素 = 1000 量子。
    /// 單精度浮點連續加 0.001 會在第 6999 步就超過 13，整數才會正好在第 7000 步封頂。
    /// </summary>
    public static class SimQuantum
    {
        public const int PerPixel = 1000;
        public const int SpeedInitial = 6000;
        public const int SpeedAccel = 1;
        public const int SpeedMax = 13000;
        public const long Point = 200L * PerPixel;
        public const long Kilometer = 20000L * PerPixel;
        public const long MobResumeDistance = 5000L * PerPixel; // 0.25 公里（DEC-48）

        public static float ToPixels(long quantum)
        {
            return quantum / (float)PerPixel;
        }
    }
}
