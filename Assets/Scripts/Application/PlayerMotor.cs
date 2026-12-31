using System;
using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Application
{
    /// <summary>主角的圖。顏色順序是紅、綠；動作順序同 <see cref="SlashMotion"/>。</summary>
    [Serializable]
    public sealed class PlayerArt
    {
        /// <summary>站姿 4 張。</summary>
        public Sprite[] idle;
        /// <summary>飛行姿勢 4 張。</summary>
        public Sprite[] air;
        /// <summary>顏色 × 動作 × 起手與收尾，共 12 張。</summary>
        public Sprite[] swing;
        /// <summary>顏色 × 動作 × 5 格，共 30 張。</summary>
        public Sprite[] slash;
        /// <summary>被擊落的 8 個角度，每張 45 度，往後翻。</summary>
        public Sprite[] fall;
        public Sprite[] ghost;
        public Sprite[] flash;
        /// <summary>回血光環，由腳往頭升起。</summary>
        public Sprite[] heal;

        public static int SwingIndex(LightColor color, SlashMotion motion, int frame)
        {
            return MotionIndex(color, motion) * 2 + (frame == 0 ? 0 : 1);
        }

        public static int SlashIndex(LightColor color, SlashMotion motion, int frame)
        {
            return MotionIndex(color, motion) * 5 + frame;
        }

        private static int MotionIndex(LightColor color, SlashMotion motion)
        {
            return (color == LightColor.Green ? 3 : 0) + (int)motion;
        }
    }

    /// <summary>C-05。主角的位置、姿勢、刀光與傳送特效（FR-17、DEC-77）、陣亡墜落（FR-18、DEC-78）、回血光環（FR-19、DEC-79）。不計算規則。</summary>
    public sealed class PlayerMotor : MonoBehaviour
    {
        private const float IdleFrameSeconds = 0.2f;
        private const float TeleportFrameSeconds = 0.05f;
        private const float HealFrameSeconds = 0.08f;
        private const float FallFrameSeconds = 0.08f;
        /// <summary>命中瞬間停住的時間，和閃光一樣長。</summary>
        public const float HitStopSeconds = 0.15f;
        /// <summary>墜落全長。結束時已在畫面下緣外，才出現結束畫面。</summary>
        public const float FallSeconds = 1.1f;

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer slash;
        [SerializeField] private SpriteRenderer ghost;
        [SerializeField] private SpriteRenderer flash;
        [SerializeField] private SpriteRenderer heal;
        [SerializeField] private PlayerArt art;

        private float _idleSeconds;
        private float _teleportSeconds;
        private float _healSeconds;
        private bool _onRoof;
        private bool _fallen;
        private float _fallElapsed;
        private Vector3 _fallFrom;
        private LightSignalController _light;

        public void Configure(SpriteRenderer bodyRenderer, SpriteRenderer slashRenderer, SpriteRenderer ghostRenderer, SpriteRenderer flashRenderer, SpriteRenderer healRenderer, PlayerArt playerArt)
        {
            body = bodyRenderer;
            slash = slashRenderer;
            ghost = ghostRenderer;
            flash = flashRenderer;
            heal = healRenderer;
            art = playerArt;
        }

        public void Apply(Vector2 worldPosition, LightSignalController light, bool onRoof)
        {
            transform.position = new Vector3(worldPosition.x, worldPosition.y, 0f);
            _light = light;
            _fallen = false;
            _onRoof = onRoof;
            Refresh();
        }

        /// <summary>待機與傳送是純畫面動畫，不跟模擬步。暫停時不呼叫就會停住。</summary>
        public void Animate(float deltaSeconds)
        {
            _idleSeconds += deltaSeconds;
            _teleportSeconds += deltaSeconds;
            _fallElapsed += deltaSeconds;
            _healSeconds += deltaSeconds;
            if (heal.enabled)
            {
                ShowHealFrame();
            }

            if (flash.enabled)
            {
                ShowTeleportFrame();
            }

            Refresh();
        }

        /// <summary>主角移到新高度之後呼叫。重播時直接從頭開始。</summary>
        public void PlayTeleport(Vector2 from)
        {
            Vector3 offset = body.transform.localPosition;
            ghost.transform.position = new Vector3(from.x, from.y, 0f) + offset;
            _teleportSeconds = 0f;
            ShowTeleportFrame();
        }

        /// <summary>陣亡後墜落還沒演完。</summary>
        public bool IsFalling => _fallen && _fallElapsed < FallSeconds;

        /// <summary>FR-18。從目前位置被擊落。下一次 Apply（重來或回開始介面）就恢復。</summary>
        public void PlayFall()
        {
            _fallen = true;
            _fallElapsed = 0f;
            _fallFrom = transform.position;
            heal.enabled = false;
            _teleportSeconds = 0f;
            ShowTeleportFrame();
            Refresh();
        }

        /// <summary>命中後停一下，再往後彈起並加速墜落。</summary>
        public static Vector2 FallOffset(float elapsed)
        {
            float t = Mathf.Max(0f, elapsed - HitStopSeconds);
            return new Vector2(-120f * t, 240f * t - 750f * t * t);
        }

        /// <summary>FR-19。光環是主角的子物件，換高時跟著走。重播時從頭開始。</summary>
        public void PlayHeal()
        {
            _healSeconds = 0f;
            ShowHealFrame();
        }

        private void ShowHealFrame()
        {
            int frame = (int)(_healSeconds / HealFrameSeconds);
            heal.enabled = frame < art.heal.Length;
            if (heal.enabled)
            {
                heal.sprite = art.heal[frame];
            }
        }

        public void StopEffects()
        {
            heal.enabled = false;
            ghost.enabled = false;
            flash.enabled = false;
        }

        private void ShowTeleportFrame()
        {
            int frame = (int)(_teleportSeconds / TeleportFrameSeconds);
            bool playing = frame < art.flash.Length;
            ghost.enabled = playing && !_fallen; // 被擊中只有閃光
            flash.enabled = playing;
            if (playing)
            {
                ghost.sprite = art.ghost[frame];
                flash.sprite = art.flash[frame];
            }
        }

        private void Refresh()
        {
            if (_fallen)
            {
                slash.enabled = false;
                body.enabled = IsFalling;
                transform.position = _fallFrom + (Vector3)FallOffset(_fallElapsed);
                int turn = (int)(Mathf.Max(0f, _fallElapsed - HitStopSeconds) / FallFrameSeconds);
                body.sprite = art.fall[turn % art.fall.Length];
                return;
            }

            body.enabled = true;
            bool lit = !_onRoof && _light != null && _light.Color != LightColor.None;
            slash.enabled = lit;
            if (lit)
            {
                int frame = _light.AnimationFrame;
                body.sprite = art.swing[PlayerArt.SwingIndex(_light.Color, _light.Motion, frame)];
                slash.sprite = art.slash[PlayerArt.SlashIndex(_light.Color, _light.Motion, frame)];
                return;
            }

            Sprite[] loop = _onRoof ? art.idle : art.air;
            body.sprite = loop[(int)(_idleSeconds / IdleFrameSeconds) % loop.Length];
        }
    }
}
