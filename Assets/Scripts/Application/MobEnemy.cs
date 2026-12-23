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

        public void FlipHeading()
        {
            Heading = Heading == MobHeading.Left ? MobHeading.Right : MobHeading.Left;
        }
    }

    /// <summary>C-07。小怪視圖：外形、顏色、朝向。不計算規則。</summary>
    public sealed class MobEnemy : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer outline;
        [SerializeField] private SpriteRenderer fill;
        [SerializeField] private Sprite triangleSprite;
        [SerializeField] private Sprite circleSprite;
        [SerializeField] private Sprite rectSprite;

        public int BoundId { get; private set; }

        public void Configure(SpriteRenderer outlineRenderer, SpriteRenderer fillRenderer, Sprite triangle, Sprite circle, Sprite rect)
        {
            outline = outlineRenderer;
            fill = fillRenderer;
            triangleSprite = triangle;
            circleSprite = circle;
            rectSprite = rect;
        }

        public void Bind(MobState state)
        {
            BoundId = state.Id;
            Sprite sprite = SpriteFor(state.Shape);
            if (outline != null)
            {
                outline.sprite = sprite;
                outline.color = Palette.Of(state.Color);
            }

            if (fill != null)
            {
                fill.sprite = sprite;
                fill.color = Palette.Of(state.Color);
            }
        }

        public void Apply(MobState state, float laneY, float alpha)
        {
            transform.position = new Vector3(state.RenderX(alpha), laneY, 0f);
            // 三角貼圖的尖端預設朝左（朝主角）。朝右走時水平翻轉。
            bool faceRight = state.Heading == MobHeading.Right;
            if (outline != null)
            {
                outline.flipX = faceRight;
            }

            if (fill != null)
            {
                fill.flipX = faceRight;
            }
        }

        private Sprite SpriteFor(EnemyShape shape)
        {
            switch (shape)
            {
                case EnemyShape.Triangle:
                    return triangleSprite;
                case EnemyShape.Circle:
                    return circleSprite;
                default:
                    return rectSprite;
            }
        }
    }
}
