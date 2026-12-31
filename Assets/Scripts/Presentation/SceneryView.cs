using System;
using System.Collections.Generic;
using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Presentation
{
    /// <summary>日夜（DEC-75）。Value 0 是白天、1 是黑夜。</summary>
    public sealed class DayNight
    {
        public const float ToNightSeconds = 0.5f;
        public const float ToDaySeconds = 0.8f;

        private float _target;

        public float Value { get; private set; }

        public void Tick(GamePhase phase, bool paused, float deltaSeconds)
        {
            switch (phase)
            {
                case GamePhase.Boss:
                    _target = 1f;
                    break;
                case GamePhase.Playing:
                    _target = 0f;
                    break;
                case GamePhase.Result:
                    break; // 目標不變：BOSS 期間死亡就維持黑夜。
                default:
                    _target = 0f;
                    Value = 0f;
                    break;
            }

            if (!paused)
            {
                Value = Mathf.MoveTowards(Value, _target, deltaSeconds / (_target > Value ? ToNightSeconds : ToDaySeconds));
            }
        }
    }

    /// <summary>
    /// C-27、DEC-75。天守閣上空的分層背景、日夜、氣流線、起跳用的大屋頂與開始介面的調暗。
    /// 只讀對局狀態，不影響規則。
    /// </summary>
    public sealed class SceneryView : MonoBehaviour
    {
        public const int MaxWindLines = 24;
        private const float WindFactor = 2f;
        private const float WindAlpha = 0.6f;
        private const float MenuDriftPerSecond = 12f;

        /// <summary>一層背景：同一張圖每隔 period 重複一次。只有一邊的圖時直接淡入淡出。</summary>
        [Serializable]
        public sealed class Layer
        {
            public string name;
            public Sprite day;
            public Sprite night;
            public Vector2 position;
            public float factor;
            public float period;
            public int order;
            public bool driftsInMenu;

            [NonSerialized] public float Offset;
            [NonSerialized] public List<SpriteRenderer> Days;
            [NonSerialized] public List<SpriteRenderer> Nights;
        }

        [SerializeField] private GameSessionController session;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Layer[] layers;
        [SerializeField] private SpriteRenderer roof;
        [SerializeField] private SpriteRenderer dim;
        [SerializeField] private Sprite whiteSprite;

        private static readonly Color WindDay = Color.white;
        private static readonly Color WindNight = new Color32(150, 190, 255, 255);

        private readonly DayNight _dayNight = new DayNight();
        private readonly SpriteRenderer[] _wind = new SpriteRenderer[MaxWindLines];
        private readonly float[] _windLeft = new float[MaxWindLines];
        private Vector3 _roofRest;
        private float _scrolled;

        public void Configure(GameSessionController controller, Camera camera, Layer[] sceneryLayers, SpriteRenderer roofRenderer, SpriteRenderer dimRenderer, Sprite white)
        {
            session = controller;
            worldCamera = camera;
            layers = sceneryLayers;
            roof = roofRenderer;
            dim = dimRenderer;
            whiteSprite = white;
        }

        // ---------- 計算（Edit Mode 直接測） ----------

        public static float WindStrength(float speed)
        {
            return Mathf.Clamp01((speed - GameBalance.SpeedInitial) / (GameBalance.SpeedMax - GameBalance.SpeedInitial));
        }

        public static int WindCount(float speed)
        {
            return Mathf.RoundToInt(10f + 14f * WindStrength(speed));
        }

        public static float WindLength(float speed)
        {
            return 96f + 144f * WindStrength(speed);
        }

        /// <summary>要幾張才能在任何捲動位置都蓋滿畫面。</summary>
        public static int CopyCount(float viewWidth, float period)
        {
            return Mathf.CeilToInt(viewWidth / period) + 1;
        }

        /// <summary>第 index 張的左緣。start 是沒捲動時的左緣。</summary>
        public static float CopyLeft(int index, float start, float offset, float period, float viewLeft)
        {
            return viewLeft - period + Mathf.Repeat(start - offset - viewLeft, period) + index * period;
        }

        // ---------- 畫面 ----------

        private void OnEnable()
        {
            if (session != null)
            {
                session.WorldScrolled += OnScrolled;
            }
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.WorldScrolled -= OnScrolled;
            }
        }

        private void OnScrolled(float pixels)
        {
            _scrolled += pixels;
        }

        private void Start()
        {
            _roofRest = roof.transform.position;
            float width = ViewWidth;
            for (int i = 0; i < MaxWindLines; i++)
            {
                _wind[i] = AddRenderer("Wind", whiteSprite, -30);
                PlaceWind(i, ViewLeft + UnityEngine.Random.value * width);
                // 超過起始數量的先停在右緣外，速度上來才進場。
                _wind[i].enabled = i < WindCount(GameBalance.SpeedInitial);
            }
        }

        private float ViewWidth => worldCamera.orthographicSize * worldCamera.aspect * 2f;
        private float ViewLeft => worldCamera.transform.position.x - ViewWidth * 0.5f;

        // 在 GameSessionController.Update 之後，捲動與起跳進度都是這一幀的。
        private void LateUpdate()
        {
            GamePhase phase = session.Phase;
            _dayNight.Tick(phase, session.IsPaused, Time.deltaTime);
            float night = _dayNight.Value;
            float drift = phase == GamePhase.Menu ? MenuDriftPerSecond * Time.deltaTime : 0f;

            foreach (Layer layer in layers)
            {
                layer.Offset = Mathf.Repeat(layer.Offset + _scrolled * layer.factor + (layer.driftsInMenu ? drift : 0f), layer.period);
                DrawLayer(layer, night);
            }

            MoveWind(_scrolled * WindFactor, phase, night);
            _scrolled = 0f;

            float progress = session.TakeoffProgress;
            roof.enabled = phase == GamePhase.Menu || phase == GamePhase.Takeoff;
            roof.transform.position = _roofRest + new Vector3(-420f, -240f, 0f) * (progress * progress);
            dim.enabled = phase == GamePhase.Menu;
            if (dim.enabled)
            {
                dim.transform.localScale = new Vector3(ViewWidth / dim.sprite.bounds.size.x, 540f / dim.sprite.bounds.size.y, 1f);
            }
        }

        private void DrawLayer(Layer layer, float night)
        {
            layer.Days = layer.Days ?? new List<SpriteRenderer>();
            layer.Nights = layer.Nights ?? new List<SpriteRenderer>();
            // 視窗可能變寬，所以每幀檢查數量；平常不會新增。
            int count = CopyCount(ViewWidth, layer.period);
            // 有黑夜圖就疊上去，白天圖保持不透明；全黑夜時才關掉。
            float dayAlpha = layer.night != null && night < 1f ? 1f : 1f - night;
            DrawCopies(layer, layer.day, layer.Days, layer.order, count, dayAlpha);
            DrawCopies(layer, layer.night, layer.Nights, layer.order + 1, count, night);
        }

        private void DrawCopies(Layer layer, Sprite sprite, List<SpriteRenderer> copies, int order, int count, float alpha)
        {
            if (sprite == null)
            {
                return;
            }

            while (copies.Count < count)
            {
                copies.Add(AddRenderer(layer.name, sprite, order));
            }

            float half = sprite.bounds.size.x * 0.5f;
            for (int i = 0; i < copies.Count; i++)
            {
                SpriteRenderer copy = copies[i];
                copy.enabled = alpha > 0f;
                copy.color = new Color(1f, 1f, 1f, alpha);
                float left = CopyLeft(i, layer.position.x - half, layer.Offset, layer.period, ViewLeft);
                copy.transform.position = new Vector3(left + half, layer.position.y, 0f);
            }
        }

        private void MoveWind(float pixels, GamePhase phase, float night)
        {
            float speed = session.WorldSpeed;
            float length = WindLength(speed);
            int count = WindCount(speed);
            Color color = Color.Lerp(WindDay, WindNight, night);
            // 開始介面沒有移動，不畫；起跳時跟著加速淡入。
            color.a = phase == GamePhase.Menu ? 0f : phase == GamePhase.Takeoff ? WindAlpha * session.TakeoffProgress : WindAlpha;
            for (int i = 0; i < MaxWindLines; i++)
            {
                SpriteRenderer line = _wind[i];
                if (!line.enabled && i < count)
                {
                    PlaceWind(i, ViewLeft + ViewWidth + UnityEngine.Random.value * 200f);
                    line.enabled = true;
                }

                if (line.enabled)
                {
                    _windLeft[i] -= pixels;
                    if (_windLeft[i] + length < ViewLeft)
                    {
                        PlaceWind(i, ViewLeft + ViewWidth + UnityEngine.Random.value * 200f);
                        line.enabled = i < count;
                    }
                }

                line.color = color;
                line.transform.position = new Vector3(_windLeft[i] + length * 0.5f, line.transform.position.y, 0f);
                line.transform.localScale = new Vector3(length / whiteSprite.bounds.size.x, 1f, 1f);
            }
        }

        /// <summary>canvas y 68～448，對齊 2 的倍數。</summary>
        private void PlaceWind(int index, float left)
        {
            _windLeft[index] = left;
            _wind[index].transform.position = new Vector3(left, 270f - UnityEngine.Random.Range(34, 225) * 2f, 0f);
        }

        private SpriteRenderer AddRenderer(string objectName, Sprite sprite, int order)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            var added = go.AddComponent<SpriteRenderer>();
            added.sprite = sprite;
            added.sortingOrder = order;
            return added;
        }
    }
}
