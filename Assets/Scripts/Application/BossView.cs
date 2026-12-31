using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Application
{
    /// <summary>BOSS 視圖。預兆與衝刺時顯示燈號色；回程與冷卻改灰色。</summary>
    public sealed class BossView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        /// <summary>外形 × 灰、紅、綠，共 9 張。顏色畫在圖裡（DEC-74）。</summary>
        [SerializeField] private Sprite[] sprites;

        public void Configure(SpriteRenderer bodyRenderer, Sprite[] shapeColorSprites)
        {
            body = bodyRenderer;
            sprites = shapeColorSprites;
        }

        public void Hide()
        {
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

            transform.position = new Vector3(runtime.RenderX(alpha), laneY, 0f);
            bool showColor = runtime.Motion == BossMotion.Telegraph || runtime.Motion == BossMotion.Dash;
            // LightColor 的順序是無、紅、綠，和圖的順序相同。
            body.sprite = sprites[(int)runtime.Shape * 3 + (showColor ? (int)runtime.TelegraphColor : 0)];
        }
    }
}
