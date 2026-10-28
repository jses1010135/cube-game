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
        public MobHeading Heading = MobHeading.Left;

        /// <summary>非擊殺接觸後為真；離開主角矩形時清除（DEC-07）。</summary>
        public bool PendingReverse;

        /// <summary>已反轉過一次。為真時離開主角矩形不再反轉，往右離場回收（INV-08）。</summary>
        public bool HasReversed;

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

        public void Apply(MobState state, float laneY)
        {
            transform.position = new Vector3(state.X, laneY, 0f);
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
