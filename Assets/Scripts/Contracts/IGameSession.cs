using System;

namespace CubeRhythm.Contracts
{
    public interface IGameSession
    {
        GamePhase Phase { get; }
        /// <summary>FR-10。暫停中不跑模擬步、不接受換高與出燈。</summary>
        bool IsPaused { get; }
        event Action<bool> PauseChanged;
        void StartNew();
        /// <summary>FR-16。從屋頂起跳，結束後進入教學（FR-13）或正式對局。教學完成後由介面呼叫 StartNew。</summary>
        void StartTakeoff(bool tutorial);
        /// <summary>先存最高分（只在破紀錄時寫入），再回到開始介面。</summary>
        void ReturnToMenu();
        /// <summary>只應由 GameSessionController.Update 呼叫。</summary>
        void Tick(float deltaTimeSeconds);
        /// <summary>只在 Playing／Boss 有效。</summary>
        void Pause();
        /// <summary>立刻解除暫停。繼續遊戲的按鈕改走 BeginResumeCountdown。</summary>
        void Resume();
        /// <summary>已暫停時開始 3 秒倒數，結束才 Resume。倒數中再呼叫無效。</summary>
        void BeginResumeCountdown();
        float ResumeCountdownRemaining { get; }
        event Action<int> ResumeCountdownChanged;
        /// <summary>玩家建置結束應用程式；Editor 停止播放。結束前先存最高分。</summary>
        void Quit();
    }
}
