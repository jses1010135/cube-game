using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Application
{
    /// <summary>BOSS 視圖。預兆與衝刺時顯示燈號色；回程與冷卻改中性並隱藏內燈。</summary>
    public sealed class BossView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer outline;
        [SerializeField] private SpriteRenderer fill;
        [SerializeField] private SpriteRenderer lamp;
        [SerializeField] private Sprite triangleSprite;
        [SerializeField] private Sprite circleSprite;
        [SerializeField] private Sprite rectSprite;

        private int _boundId = -1;

        public void Configure(SpriteRenderer outlineRenderer, SpriteRenderer fillRenderer, SpriteRenderer lampRenderer, Sprite triangle, Sprite circle, Sprite rect)
        {
            outline = outlineRenderer;
            fill = fillRenderer;
            lamp = lampRenderer;
            triangleSprite = triangle;
            circleSprite = circle;
            rectSprite = rect;
        }

        public void Hide()
        {
            _boundId = -1;
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        public void Apply(BossRuntime runtime, float laneY, float alpha)
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            if (_boundId != runtime.Id)
            {
                _boundId = runtime.Id;
                Sprite sprite = SpriteFor(runtime.Shape);
                if (outline != null) outline.sprite = sprite;
                if (fill != null) fill.sprite = sprite;
            }

            transform.position = new Vector3(runtime.RenderX(alpha), laneY, 0f);
            bool showColor = runtime.Motion == BossMotion.Telegraph || runtime.Motion == BossMotion.Dash;
            Color color = Palette.Of(runtime.TelegraphColor);
            if (outline != null)
            {
                outline.color = showColor ? color : Palette.NeutralStroke;
                outline.flipX = false;
            }

            if (fill != null)
            {
                fill.color = showColor ? color : Palette.EnemyFill;
                fill.flipX = false;
            }

            if (lamp != null)
            {
                lamp.enabled = showColor;
                lamp.color = color;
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
