namespace CubeRhythm.Contracts
{
    /// <summary>對局階段。<c>Result</c> 時模擬步停止。</summary>
    public enum GamePhase
    {
        Playing = 0,
        Boss = 1,
        Result = 2,
        Menu = 3,
        /// <summary>首次遊玩教學（FR-13）。不累加距離、不扣命、不寫最高分。</summary>
        Tutorial = 4,
        /// <summary>從屋頂起跳（FR-16、DEC-76）。不累加距離、不加速、不收輸入。</summary>
        Takeoff = 5
    }

    /// <summary>FR-17。揮砍的三種動作，依序輪換。</summary>
    public enum SlashMotion
    {
        Down,
        Up,
        Side
    }

    /// <summary>FR-13。教學目前要玩家做的事。</summary>
    public enum TutorialStep
    {
        Red,
        SwitchHeight,
        Green,
        Score
    }

    /// <summary>FR-14。規則層發出的音效時機。名稱就是 Resources/Audio 的檔名。</summary>
    public enum SoundCue
    {
        Slash,
        MobKillRed,
        MobKillGreen,
        BossDash,
        BossHit,
        BossDefeat,
        PlayerHurt,
        PlayerDeath
    }

    /// <summary>主角燈號與敵人顏色共用的顏色列舉。敵人不會是 <c>None</c>。</summary>
    public enum LightColor
    {
        None,
        Red,
        Green
    }

    /// <summary>同一條線上的兩個高度。</summary>
    public enum Lane
    {
        Low,
        High
    }

    public enum EnemyShape
    {
        Triangle,
        Circle,
        Rect
    }

    /// <summary><c>Left</c> 表示這一模擬步世界 X 減少。</summary>
    public enum MobHeading
    {
        Left,
        Right
    }

    public enum BossMotion
    {
        Telegraph,
        Dash,
        Return,
        Cooldown
    }
}
