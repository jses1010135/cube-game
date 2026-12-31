using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Application
{
    /// <summary>X-05。一隻小怪的規則狀態。只在記憶體。</summary>
    public sealed class MobState
    {
        public int Id;
        public EnemyShape Shape;
        public LightColor Color;
        public int Hp = GameBalance.MobHp;
        public Lane Lane;
        public float X;
        /// <summary>上一個模擬步結束時的 X。只供畫面補間，規則不讀（DEC-64）。</summary>
        public float PreviousX;
        public MobHeading Heading = MobHeading.Left;

        /// <summary>補間後的畫面 X。alpha 0 是上一步、1 是最新一步。</summary>
        public float RenderX(float alpha)
        {
            return PreviousX + (X - PreviousX) * alpha;
        }

        public void Move(float stepPixels)
        {
            float delta = stepPixels * GameBalance.MobSpeedMultiplier;
            X += Heading == MobHeading.Left ? -delta : delta;
        }
    }

    /// <summary>C-07。小怪視圖：外形、顏色、朝向。不計算規則。</summary>
    public sealed class MobEnemy : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        /// <summary>外形 × 紅綠，共 6 張。顏色畫在圖裡（DEC-74）。</summary>
        [SerializeField] private Sprite[] sprites;

        public int BoundId { get; private set; }

        public void Configure(SpriteRenderer bodyRenderer, Sprite[] shapeColorSprites)
        {
            body = bodyRenderer;
            sprites = shapeColorSprites;
        }

        public void Bind(MobState state)
        {
            BoundId = state.Id;
            body.sprite = sprites[(int)state.Shape * 2 + (state.Color == LightColor.Green ? 1 : 0)];
        }

        public void Apply(MobState state, float laneY, float alpha)
        {
            transform.position = new Vector3(state.RenderX(alpha), laneY, 0f);
            // 圖預設朝左（朝主角）。朝右走時水平翻轉。
            body.flipX = state.Heading == MobHeading.Right;
        }
    }
}
