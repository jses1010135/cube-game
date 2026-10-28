using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Application
{
    /// <summary>C-05。主角錨點與高度的場景位置，以及方塊上的燈號格。不計算規則。</summary>
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer lampFill;

        public void Configure(SpriteRenderer lampFillRenderer)
        {
            lampFill = lampFillRenderer;
        }

        public void Apply(Vector2 worldPosition, LightColor light)
        {
            transform.position = new Vector3(worldPosition.x, worldPosition.y, 0f);
            bool lit = light != LightColor.None;
            Color color = lit ? Palette.Of(light) : Palette.PlayerFill;
            SetChildColor("Body", lit ? color : Palette.PlayerStroke);
            SetChildColor("BodyFill", color);
            SetChildColor("LampFrame", lit ? color : Palette.LampFrame);
            if (lampFill != null)
            {
                lampFill.color = color;
            }
        }

        private void SetChildColor(string childName, Color color)
        {
            Transform child = transform.Find(childName);
            if (child == null)
            {
                return;
            }

            SpriteRenderer renderer = child.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.color = color;
            }
        }
    }
}
