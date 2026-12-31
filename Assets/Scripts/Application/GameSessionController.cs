using System;
using System.Collections.Generic;
using CubeRhythm.Contracts;
using CubeRhythm.Persistence;
using UnityEngine;

namespace CubeRhythm.Application
{
    /// <summary>X-07。把渲染幀的 deltaTime 換成零到多個 1/60 秒模擬步（§5.1、DEC-23）。</summary>
    public sealed class SimClock
    {
        public const int MaxStepsPerFrame = 60;
        private const double Epsilon = 1e-9;
        // 用雙精度的 1/60，避免 float 常數 1/60f 的尾數讓 0.5 秒只拆出 29 步。
        private const double StepSeconds = 1.0 / 60.0;

        private double _accumulator;

        public double Accumulator => _accumulator;

        /// <summary>距離下一個模擬步的進度，0 到 1。只供畫面補間（DEC-64）。</summary>
        public float Alpha
        {
            get
            {
                double alpha = _accumulator / StepSeconds;
                return alpha >= 1d ? 1f : (float)alpha;
            }
        }

        public Action<string> OnOverrun;

        public void Reset()
        {
            _accumulator = 0d;
        }

        /// <summary>
        /// 每取出一個模擬步就呼叫 tryStep；回傳 false 表示停止（例如進入 Result），累加器清零。
        /// 單幀超過 60 步時清零並通知。回傳實際執行的步數。
        /// </summary>
        public int Consume(float deltaSeconds, Func<bool> tryStep)
        {
            if (deltaSeconds > 0f)
            {
                _accumulator += deltaSeconds;
            }

            double step = StepSeconds;
            int steps = 0;
            while (_accumulator + Epsilon >= step && steps < MaxStepsPerFrame)
            {
                _accumulator -= step;
                steps++;
                if (!tryStep())
                {
                    _accumulator = 0d;
                    return steps;
                }
            }

            if (steps >= MaxStepsPerFrame && _accumulator + Epsilon >= step)
            {
                _accumulator = 0d;
                OnOverrun?.Invoke("SimClock: dropped simulation steps after " + MaxStepsPerFrame + " in one frame.");
            }

            if (_accumulator < 0d)
            {
                _accumulator = 0d;
            }

            return steps;
        }
    }

    /// <summary>
    /// X-17。地面捲動的補間（DEC-64）。最後一個模擬步只先捲 alpha 的份量，其餘留到後面的渲染幀，
    /// 與小怪、BOSS 的補間位置同步。捲動總量不變。
    /// </summary>
    public sealed class ScrollInterpolator
    {
        private float _lastStepPixels;
        private float _heldBack;

        public void Reset()
        {
            _lastStepPixels = 0f;
            _heldBack = 0f;
        }

        /// <summary>記下一個模擬步的位移。</summary>
        public void AddStep(float stepPixels)
        {
            _heldBack += stepPixels;
            _lastStepPixels = stepPixels;
        }

        /// <summary>回傳這個渲染幀該捲的像素。</summary>
        public float Consume(float alpha)
        {
            float hold = _lastStepPixels * (1f - alpha);
            float pixels = _heldBack - hold;
            _heldBack = hold;
            return pixels;
        }
    }

    /// <summary>
    /// X-03。純 C# 的對局模擬：所有規則服務與模擬步順序（§5.7）。不碰 UnityEngine 物件。
    /// </summary>
    public sealed class GameSimulation : IPlayerCommand
    {
        private readonly PlayfieldLayout _layout;
        private readonly IRandomSource _rng;
        private readonly IHighScoreRepository _repository;
        private int _stepsSinceSave;
        private int _takeoffStepsElapsed;
        private bool _tutorialAfterTakeoff;

        public GameSimulation(PlayfieldLayout layout, IRandomSource rng, IHighScoreRepository repository)
        {
            _layout = layout;
            _rng = rng;
            _repository = repository;
            Speed = new WorldSpeedService();
            Height = new HeightSwitchController();
            Light = new LightSignalController();
            Life = new LifeService();
            Score = new ScoreService();
            Distance = new DistanceScoreService();
            Spawner = new EnemySpawnService();
            Boss = new BossEncounterController();
            Collision = new CollisionResolveService();
        }

        public WorldSpeedService Speed { get; }
        public HeightSwitchController Height { get; }
        public LightSignalController Light { get; }
        public LifeService Life { get; }
        public ScoreService Score { get; }
        public DistanceScoreService Distance { get; }
        public EnemySpawnService Spawner { get; }
        public BossEncounterController Boss { get; }
        public CollisionResolveService Collision { get; }
        public PlayfieldLayout Layout => _layout;

        public GamePhase Phase { get; private set; } = GamePhase.Playing;
        public int QueuedBosses { get; private set; }

        /// <summary>FR-10、DEC-49。暫停時 Step 不做事、輸入無效。</summary>
        public bool IsPaused { get; private set; }
        public event Action<bool> PauseChanged;

        /// <summary>DEC-54。繼續前的牆鐘倒數，0 表示沒有在倒數。</summary>
        public float ResumeCountdownRemaining { get; private set; }
        public event Action<int> ResumeCountdownChanged;

        public int ResumeCountdownShown
        {
            get
            {
                if (ResumeCountdownRemaining <= 0f)
                {
                    return 0;
                }

                return (int)Math.Ceiling(ResumeCountdownRemaining - 0.0001f);
            }
        }

        /// <summary>鏡頭左右緣（世界 X）。預設 960×540 的 ±480。</summary>
        public float CameraLeft { get; set; } = -480f;
        public float CameraRight { get; set; } = 480f;

        public float SpawnX => CameraRight + _layout.MobHalfWidth + _layout.separationEpsilon;
        public int HighScoreSaveCount { get; private set; }

        public event Action<GamePhase> PhaseChanged;

        /// <summary>FR-13、DEC-71。只在 Tutorial 階段有意義。</summary>
        public TutorialStep TutorialStep { get; private set; }
        /// <summary>畫面停住，等玩家做 TutorialStep 要的動作。</summary>
        public bool TutorialWaiting { get; private set; }
        public event Action TutorialChanged;
        /// <summary>FR-14、DEC-73。只通知，規則不依賴它。</summary>
        public event Action<SoundCue> SoundCued;
        // 只有燈色與小怪同色才擊殺，所以燈色就是小怪的顏色。
        private SoundCue MobKillCue => Light.Color == LightColor.Red ? SoundCue.MobKillRed : SoundCue.MobKillGreen;

        public void StartNew()
        {
            Begin(GamePhase.Playing);
        }

        public void StartTutorial()
        {
            Begin(GamePhase.Tutorial);
        }

        public void StartTakeoff(bool tutorial)
        {
            _takeoffStepsElapsed = 0;
            _tutorialAfterTakeoff = tutorial;
            Begin(GamePhase.Takeoff);
        }

        /// <summary>FR-16。起跳進度 0 到 1，含補間。只供畫面。</summary>
        public float TakeoffProgress(float alpha)
        {
            return Phase == GamePhase.Takeoff
                ? Math.Max(0f, _takeoffStepsElapsed - 1f + alpha) / GameBalance.TakeoffSimSteps
                : 0f;
        }

        /// <summary>背景由慢加速到起始速度，不累加距離。最後一步切到教學或對局。</summary>
        private float StepTakeoff()
        {
            _takeoffStepsElapsed++;
            float stepPixels = GameBalance.SpeedInitial * _takeoffStepsElapsed / GameBalance.TakeoffSimSteps;
            if (_takeoffStepsElapsed >= GameBalance.TakeoffSimSteps)
            {
                SetPhase(_tutorialAfterTakeoff ? GamePhase.Tutorial : GamePhase.Playing);
            }

            return stepPixels;
        }

        private void Begin(GamePhase phase)
        {
            Speed.Reset();
            Height.Reset();
            Light.Reset();
            Distance.Reset();
            Spawner.Reset();
            Boss.Reset();
            Collision.ResetContacts();
            QueuedBosses = 0;
            HighScoreSaveCount = 0;
            _stepsSinceSave = 0;
            Score.Reset();
            Life.Reset();
            ClearResumeCountdown();
            SetPaused(false);
            SetTutorial(TutorialStep.Red, false);
            SetPhase(phase);
        }

        /// <summary>DEC-66。離開前把破紀錄的分數留下來。開始介面、起跳與教學沒有正式的一局，不寫。</summary>
        public void SaveHighScore()
        {
            if (Phase == GamePhase.Menu || Phase == GamePhase.Takeoff || Phase == GamePhase.Tutorial)
            {
                return;
            }

            _stepsSinceSave = 0;
            _repository.SaveIfHigher(Score.Total);
            HighScoreSaveCount++;
        }

        /// <summary>DEC-57、DEC-66。先存最高分，再離開這一局回到開始介面。</summary>
        public void ReturnToMenu()
        {
            SaveHighScore();
            ClearResumeCountdown();
            SetPaused(false);
            SetPhase(GamePhase.Menu);
        }

        public void Pause()
        {
            if (Phase == GamePhase.Result || Phase == GamePhase.Menu || Phase == GamePhase.Takeoff || IsPaused)
            {
                return;
            }

            SaveHighScore();
            SetPaused(true);
        }

        public void Resume()
        {
            ClearResumeCountdown();
            SetPaused(false);
        }

        /// <summary>DEC-54。已暫停才接受。倒數結束前模擬保持停止。</summary>
        public void BeginResumeCountdown()
        {
            if (!IsPaused || Phase == GamePhase.Result || ResumeCountdownRemaining > 0f)
            {
                return;
            }

            ResumeCountdownRemaining = GameBalance.ResumeCountdownSeconds;
            ResumeCountdownChanged?.Invoke(ResumeCountdownShown);
        }

        /// <summary>用牆鐘推進倒數。歸零時解除暫停。</summary>
        public void TickResumeCountdown(float deltaSeconds)
        {
            if (ResumeCountdownRemaining <= 0f || deltaSeconds <= 0f)
            {
                return;
            }

            int before = ResumeCountdownShown;
            ResumeCountdownRemaining -= deltaSeconds;
            if (ResumeCountdownRemaining <= 0.0001f)
            {
                ResumeCountdownRemaining = 0f;
                SetPaused(false);
                if (before != 0)
                {
                    ResumeCountdownChanged?.Invoke(0);
                }

                return;
            }

            int after = ResumeCountdownShown;
            if (after != before)
            {
                ResumeCountdownChanged?.Invoke(after);
            }
        }

        private void ClearResumeCountdown()
        {
            if (ResumeCountdownRemaining <= 0f)
            {
                return;
            }

            ResumeCountdownRemaining = 0f;
            ResumeCountdownChanged?.Invoke(0);
        }

        private void SetPaused(bool paused)
        {
            if (IsPaused == paused)
            {
                return;
            }

            IsPaused = paused;
            PauseChanged?.Invoke(paused);
        }

        public void SwitchHeight()
        {
            if (Phase == GamePhase.Result || Phase == GamePhase.Menu || Phase == GamePhase.Takeoff || IsPaused)
            {
                return;
            }

            if (Phase == GamePhase.Tutorial && !AcceptTutorialInput(TutorialStep.SwitchHeight))
            {
                return;
            }

            Height.SwitchHeight();
        }

        public bool TryActivateLight(LightColor color)
        {
            if (Phase == GamePhase.Result || Phase == GamePhase.Menu || Phase == GamePhase.Takeoff || IsPaused)
            {
                return false;
            }

            if (Phase == GamePhase.Tutorial && !AcceptTutorialInput(color == LightColor.Red ? TutorialStep.Red : TutorialStep.Green))
            {
                return false;
            }

            if (!Light.TryActivateLight(color))
            {
                return false;
            }

            SoundCued?.Invoke(SoundCue.Slash);
            return true;
        }

        /// <summary>教學只收目前要求的那個鍵，收到就進下一步並繼續移動。</summary>
        private bool AcceptTutorialInput(TutorialStep input)
        {
            if (!TutorialWaiting || TutorialStep != input)
            {
                return false;
            }

            SetTutorial(input + 1, false);
            return true;
        }

        private void SetTutorial(TutorialStep step, bool waiting)
        {
            if (TutorialStep == step && TutorialWaiting == waiting)
            {
                return;
            }

            TutorialStep = step;
            TutorialWaiting = waiting;
            TutorialChanged?.Invoke();
        }

        /// <summary>FR-13。紅色小怪走下排、綠色走上排各一隻，走到該按鍵的位置就停住。</summary>
        private float StepTutorial()
        {
            Spawner.RecordPreviousPositions();
            if (TutorialWaiting)
            {
                return 0f;
            }

            if (Spawner.Alive.Count == 0)
            {
                if (TutorialStep == TutorialStep.Score)
                {
                    SetTutorial(TutorialStep.Score, true);
                    return 0f;
                }

                bool red = TutorialStep == TutorialStep.Red;
                Spawner.SpawnDefined(new MobState
                {
                    Lane = red ? Lane.Low : Lane.High,
                    Shape = red ? EnemyShape.Circle : EnemyShape.Triangle,
                    Color = red ? LightColor.Red : LightColor.Green,
                    X = SpawnX
                });
            }

            float stepPixels = Speed.CurrentSpeed;
            Spawner.MoveAll(stepPixels);
            ContactOutcome outcome = Collision.Resolve(
                _layout.playerX, _layout.PlayerHalfWidth, Height.Lane, Light.Color, Spawner, Boss, _layout, _rng);
            if (outcome.MobsKilled > 0)
            {
                Score.AddKill(outcome.MobsKilled * GameBalance.MobKillScore);
                SoundCued?.Invoke(MobKillCue);
            }

            Light.DecayOneStep();

            // 換高步驟開始時紅色小怪可能還在場，要等到綠色那隻接近才停。
            if (Spawner.Alive.Count > 0 && TutorialStep != TutorialStep.Score)
            {
                MobState mob = Spawner.Alive[0];
                LightColor expected = TutorialStep == TutorialStep.Red ? LightColor.Red : LightColor.Green;
                float gap = TutorialStep == TutorialStep.SwitchHeight
                    ? GameBalance.TutorialSwitchGapPx
                    : _layout.PlayerHalfWidth + _layout.MobHalfWidth + GameBalance.TutorialLightLeadPx;
                if (mob.Color == expected && mob.X - _layout.playerX <= gap)
                {
                    SetTutorial(TutorialStep, true);
                }
            }

            return stepPixels;
        }

        /// <summary>一個模擬步。回傳本步的世界位移像素，供地面捲動；Result 或暫停時回傳 0。</summary>
        public float Step()
        {
            if (Phase == GamePhase.Result || Phase == GamePhase.Menu || IsPaused)
            {
                return 0f;
            }

            if (Phase == GamePhase.Takeoff)
            {
                return StepTakeoff();
            }

            if (Phase == GamePhase.Tutorial)
            {
                return StepTutorial();
            }

            // 0. 記下移動前的位置，只供畫面補間（DEC-64）。
            Spawner.RecordPreviousPositions();
            Boss.RecordPreviousPosition();

            // 1. 未凍結則加速，再以新速度位移、累加距離。
            Speed.AccelerateOneStep();
            int speedQuantum = Speed.SpeedQuantum;

            // 2. 未暫停則把本步像素記入距離分餘數。
            int points = Distance.AddTravel(speedQuantum);
            Score.AddDistance(points);

            // 3. 公里閘門。
            while (Distance.TryConsumeKilometer())
            {
                OnKilometer();
            }

            // 4. 若未進 BOSS 再嘗試刷小怪。
            if (!Boss.IsActive && Distance.DistancePixels >= Spawner.MobResumeAtPixels)
            {
                Spawner.TrySpawn(Distance.DistancePixels, false, SpawnX, _rng);
            }

            // 5. 移動小怪與 BOSS 狀態。
            float stepPixels = Speed.CurrentSpeed;
            Spawner.MoveAll(stepPixels);
            Spawner.RemovePastLeftEdge(CameraLeft, _layout.MobHalfWidth); // DEC-67
            if (Boss.IsActive)
            {
                BossMotion before = Boss.Runtime.Motion;
                Boss.TickMotion(Speed.FrozenSpeed, _layout.playerX, _rng);
                if (before != BossMotion.Dash && Boss.Runtime.Motion == BossMotion.Dash)
                {
                    SoundCued?.Invoke(SoundCue.BossDash);
                }
            }

            // 6. 結算這一刻的新接觸。
            ContactOutcome outcome = Collision.Resolve(
                _layout.playerX,
                _layout.PlayerHalfWidth,
                Height.Lane,
                Light.Color,
                Spawner,
                Boss,
                _layout,
                _rng);

            for (int i = 0; i < outcome.PlayerHits; i++)
            {
                Life.LoseOne();
            }

            if (outcome.PlayerHits > 0)
            {
                SoundCued?.Invoke(Life.Lives > 0 ? SoundCue.PlayerHurt : SoundCue.PlayerDeath);
            }

            if (outcome.MobsKilled > 0)
            {
                Score.AddKill(outcome.MobsKilled * GameBalance.MobKillScore);
                Life.CountMobKills(outcome.MobsKilled);
                SoundCued?.Invoke(MobKillCue);
            }

            if (outcome.BossDefeated)
            {
                SoundCued?.Invoke(SoundCue.BossDefeat);
                OnBossDefeated();
            }
            else if (outcome.BossDamaged)
            {
                SoundCued?.Invoke(SoundCue.BossHit);
            }

            // 7. 燈號剩餘幀數 −1。
            Light.DecayOneStep();

            // 8. 生命為 0 則進入 Result 並嘗試寫最高分；還活著則每 3 秒嘗試一次。
            if (Life.Lives <= 0)
            {
                // 先寫檔再切階段，結束畫面收到 PhaseChanged 時最高分已是新值。
                SaveHighScore();
                SetPhase(GamePhase.Result);
            }
            else if (++_stepsSinceSave >= GameBalance.HighScoreSaveIntervalSteps)
            {
                // 瀏覽器直接關分頁時來不及存，所以對局中定期存（DEC-66）。
                SaveHighScore();
            }

            return stepPixels;
        }

        private void OnKilometer()
        {
            if (Boss.IsActive)
            {
                QueuedBosses++;
                return;
            }

            BeginBoss();
        }

        private void BeginBoss()
        {
            Spawner.ClearWithoutScore();
            Speed.Freeze();
            Distance.PauseDistanceScore();
            Boss.SpawnNext(_layout.bossAnchorX, _rng);
            SetPhase(GamePhase.Boss);
        }

        /// <summary>DEC-11。擊敗 BOSS 的同一點。</summary>
        private void OnBossDefeated()
        {
            Score.AddKill(GameBalance.BossKillScore);
            Speed.Unfreeze();
            Distance.ResumeDistanceScore();
            Boss.Deactivate();

            if (QueuedBosses > 0)
            {
                QueuedBosses--;
                BeginBoss();
                return;
            }

            Spawner.SetResumeAt(Distance.DistancePixels + GameBalance.PixelsBeforeMobsResume);
            SetPhase(GamePhase.Playing);
        }

        private void SetPhase(GamePhase phase)
        {
            if (Phase == phase)
            {
                return;
            }

            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }
    }

    /// <summary>
    /// C-01。唯一的 Update 進入點：套用本幀輸入後，依累加器跑零到多個模擬步，再同步視圖。
    /// 介面層只拿它當 IGameSession / IPlayerCommand / IScore / ILife。
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class GameSessionController : MonoBehaviour, IGameSession, IPlayerCommand, IScore, ILife
    {
        [SerializeField] private PlayfieldLayout layout;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private PlayerMotor player;
        [SerializeField] private MobEnemy mobPrefab;
        [SerializeField] private Transform mobRoot;
        [SerializeField] private BossView bossView;

        private readonly Dictionary<int, MobEnemy> _mobViews = new Dictionary<int, MobEnemy>();
        private readonly List<int> _staleIds = new List<int>();
        private readonly SimClock _clock = new SimClock();
        private readonly ScrollInterpolator _scroll = new ScrollInterpolator();

        private GameSimulation _sim;
        private HighScoreRepository _repository;

        public GameSimulation Simulation => _sim;
        public GamePhase Phase => _sim != null ? _sim.Phase : GamePhase.Playing;
        public bool IsPaused => _sim != null && _sim.IsPaused;
        public int Total => _sim != null ? _sim.Score.Total : 0;
        public int Lives => _sim != null ? _sim.Life.Lives : GameBalance.PlayerLives;
        public float DistancePixels => _sim != null ? _sim.Distance.DistancePixels : 0f;
        public int HighScore => _repository != null ? _repository.Load() : 0;
        public PlayfieldLayout Layout => layout;

        public event Action<int> ScoreChanged;
        public event Action<int> LivesChanged;
        public event Action Died;
        public event Action<GamePhase> PhaseChanged;
        public event Action<bool> PauseChanged;
        public event Action<int> ResumeCountdownChanged;
        public event Action TutorialChanged;
        public event Action<SoundCue> SoundCued;
        public float ResumeCountdownRemaining => _sim != null ? _sim.ResumeCountdownRemaining : 0f;
        /// <summary>FR-16。起跳進度 0 到 1，供背景的大屋頂。</summary>
        public float TakeoffProgress => _sim != null ? _sim.TakeoffProgress(_clock.Alpha) : 0f;
        /// <summary>FR-18。陣亡墜落還在演，結束畫面要等它。</summary>
        public bool PlayerFalling => player != null && player.IsFalling;
        /// <summary>目前世界速度（BOSS 期間是凍結速度），供氣流線。</summary>
        public float WorldSpeed => _sim != null ? _sim.Speed.CurrentSpeed : GameBalance.SpeedInitial;
        /// <summary>本渲染幀補間後的世界位移像素，供背景捲動（DEC-64）。</summary>
        public event Action<float> WorldScrolled;

        public void Configure(PlayfieldLayout playfield, Camera camera, PlayerMotor playerMotor, MobEnemy mobTemplate, Transform mobParent, BossView boss)
        {
            layout = playfield;
            worldCamera = camera;
            player = playerMotor;
            mobPrefab = mobTemplate;
            mobRoot = mobParent;
            bossView = boss;
        }

        private void Awake()
        {
            EnsureSimulation();
        }

        private void OnEnable()
        {
            // 播放中若重新編譯，非序列化的 _sim 會消失，而且 Awake 不會再跑。
            EnsureSimulation();
        }

        private void EnsureSimulation()
        {
            if (_sim != null)
            {
                return;
            }

            if (layout == null)
            {
                layout = ScriptableObject.CreateInstance<PlayfieldLayout>();
                Debug.LogWarning("GameSessionController: PlayfieldLayout 未指定，使用預設值。");
            }

            _repository = new HighScoreRepository();
            _sim = new GameSimulation(layout, new UnityRandomSource(), _repository);
            _sim.Score.ScoreChanged += total => ScoreChanged?.Invoke(total);
            _sim.Life.LivesChanged += lives => LivesChanged?.Invoke(lives);
            _sim.Life.Died += () => Died?.Invoke();
            _sim.Life.Healed += () =>
            {
                if (player != null) player.PlayHeal();
            };
            _sim.PhaseChanged += phase => PhaseChanged?.Invoke(phase);
            _sim.SoundCued += cue => SoundCued?.Invoke(cue);
            _sim.TutorialChanged += () => TutorialChanged?.Invoke();
            _sim.PauseChanged += paused => PauseChanged?.Invoke(paused);
            _sim.ResumeCountdownChanged += seconds => ResumeCountdownChanged?.Invoke(seconds);
            _clock.OnOverrun = message => Debug.LogWarning(message);
        }

        private void Start()
        {
            ReturnToMenu();
        }

        private void Update()
        {
            if (_sim == null)
            {
                EnsureSimulation();
            }

            if (player != null && !_sim.IsPaused)
            {
                player.Animate(Time.deltaTime);
            }

            if (_sim.ResumeCountdownRemaining > 0f)
            {
                _sim.TickResumeCountdown(Time.unscaledDeltaTime);
                return;
            }

            if (_sim.Phase == GamePhase.Result || _sim.Phase == GamePhase.Menu || _sim.IsPaused)
            {
                return;
            }

            Tick(Time.deltaTime);
        }

        public void Pause()
        {
            _sim.Pause();
        }

        public void Resume()
        {
            _sim.Resume();
        }

        public void BeginResumeCountdown()
        {
            _sim.BeginResumeCountdown();
        }

        public void ReturnToMenu()
        {
            if (_sim == null)
            {
                EnsureSimulation();
            }

            _sim.ReturnToMenu();
            ResetViews();
        }

        private void SaveHighScore()
        {
            if (_sim != null)
            {
                _sim.SaveHighScore();
            }
        }

        // DEC-66。切到別的視窗、分頁或 App，以及關閉程式時都先存。
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                SaveHighScore();
            }
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                SaveHighScore();
            }
        }

        private void OnApplicationQuit()
        {
            SaveHighScore();
        }

        /// <summary>
        /// Editor 組件在載入時指派。Application 組件不能參考 UnityEditor（DEC-49）。
        /// </summary>
        public static Action StopPlayMode;

        /// <summary>FR-10、DEC-66。先存最高分。玩家建置結束程式；Editor 停止播放。</summary>
        public void Quit()
        {
            SaveHighScore();
            if (StopPlayMode != null)
            {
                StopPlayMode();
                return;
            }

            UnityEngine.Application.Quit();
        }

        public void StartNew()
        {
            Begin(sim => sim.StartNew());
        }

        public void StartTakeoff(bool tutorial)
        {
            Begin(sim => sim.StartTakeoff(tutorial));
        }

        private void Begin(Action<GameSimulation> start)
        {
            EnsureSimulation();
            _clock.Reset();
            _scroll.Reset();
            ApplyCameraEdges();
            start(_sim);
            ResetViews();
        }

        /// <summary>清掉上一局的敵人與特效，主角回到這個階段的位置。</summary>
        private void ResetViews()
        {
            ClearMobViews();
            if (bossView != null)
            {
                bossView.Hide();
            }

            if (player != null)
            {
                player.StopEffects();
            }

            SyncPlayer();
        }

        public void Tick(float deltaTimeSeconds)
        {
            if (_sim == null)
            {
                EnsureSimulation();
            }

            if (_sim.Phase == GamePhase.Result || _sim.Phase == GamePhase.Menu || _sim.IsPaused)
            {
                return;
            }

            ApplyCameraEdges();
            _clock.Consume(deltaTimeSeconds, () =>
            {
                _scroll.AddStep(_sim.Step());
                return _sim.Phase != GamePhase.Result;
            });

            // 進入 Result 後不再有下一步，直接畫到最後結算的位置。
            float alpha = _sim.Phase == GamePhase.Result ? 1f : _clock.Alpha;
            SyncViews(alpha);
            if (_sim.Phase == GamePhase.Result && player != null)
            {
                player.PlayFall();
            }

            float scrolled = _scroll.Consume(alpha);
            if (scrolled > 0f)
            {
                WorldScrolled?.Invoke(scrolled);
            }
        }

        public void SwitchHeight()
        {
            if (_sim == null)
            {
                EnsureSimulation();
            }

            Lane before = _sim.Height.Lane;
            _sim.SwitchHeight();
            if (_sim.Height.Lane == before)
            {
                return;
            }

            SyncPlayer();
            if (player != null)
            {
                player.PlayTeleport(new Vector2(layout.playerX, layout.LaneY(before)));
            }
        }

        public bool TryActivateLight(LightColor color)
        {
            if (_sim == null)
            {
                EnsureSimulation();
            }

            bool accepted = _sim.TryActivateLight(color);
            if (accepted)
            {
                SyncPlayer();
            }

            return accepted;
        }

        private void ApplyCameraEdges()
        {
            if (worldCamera == null)
            {
                _sim.CameraLeft = -480f;
                _sim.CameraRight = 480f;
                return;
            }

            float halfWidth = worldCamera.orthographicSize * worldCamera.aspect;
            _sim.CameraLeft = worldCamera.transform.position.x - halfWidth;
            _sim.CameraRight = worldCamera.transform.position.x + halfWidth;
        }

        private void SyncViews(float alpha)
        {
            SyncPlayer();
            SyncMobs(alpha);
            SyncBoss(alpha);
        }

        private void SyncPlayer()
        {
            if (player == null)
            {
                return;
            }

            bool onRoof = _sim.Phase == GamePhase.Menu;
            float y = onRoof ? layout.roofY
                : _sim.Phase == GamePhase.Takeoff ? layout.TakeoffY(TakeoffProgress)
                : layout.LaneY(_sim.Height.Lane);
            player.Apply(new Vector2(layout.playerX, y), _sim.Light, onRoof);
        }

        private void SyncMobs(float alpha)
        {
            IReadOnlyList<MobState> alive = _sim.Spawner.Alive;
            _staleIds.Clear();
            foreach (KeyValuePair<int, MobEnemy> pair in _mobViews)
            {
                bool found = false;
                for (int i = 0; i < alive.Count; i++)
                {
                    if (alive[i].Id == pair.Key)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    _staleIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleIds.Count; i++)
            {
                MobEnemy view = _mobViews[_staleIds[i]];
                _mobViews.Remove(_staleIds[i]);
                if (view != null)
                {
                    Destroy(view.gameObject);
                }
            }

            if (mobPrefab == null)
            {
                return;
            }

            for (int i = 0; i < alive.Count; i++)
            {
                MobState state = alive[i];
                if (!_mobViews.TryGetValue(state.Id, out MobEnemy view) || view == null)
                {
                    view = Instantiate(mobPrefab, mobRoot);
                    view.name = "Mob_" + state.Id;
                    view.Bind(state);
                    _mobViews[state.Id] = view;
                }

                view.Apply(state, layout.LaneY(state.Lane), alpha);
            }
        }

        private void SyncBoss(float alpha)
        {
            if (bossView == null)
            {
                return;
            }

            if (!_sim.Boss.IsActive || _sim.Boss.Runtime == null)
            {
                bossView.Hide();
                return;
            }

            BossRuntime runtime = _sim.Boss.Runtime;
            bossView.Apply(runtime, layout.LaneY(runtime.Lane), alpha);
        }

        private void ClearMobViews()
        {
            foreach (KeyValuePair<int, MobEnemy> pair in _mobViews)
            {
                if (pair.Value != null)
                {
                    Destroy(pair.Value.gameObject);
                }
            }

            _mobViews.Clear();
        }
    }
}
