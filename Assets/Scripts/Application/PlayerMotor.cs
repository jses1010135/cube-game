using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Application
{
    /// <summary>C-05。主角錨點與高度的場景位置，以及刀光（燈號）。不計算規則。</summary>
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer blade;
        [SerializeField] private SpriteRenderer slash;

        public void Configure(SpriteRenderer bladeRenderer, SpriteRenderer slashRenderer)
        {
            blade = bladeRenderer;
            slash = slashRenderer;
        }

        public void Apply(Vector2 worldPosition, LightColor light)
        {
            transform.position = new Vector3(worldPosition.x, worldPosition.y, 0f);
            bool lit = light != LightColor.None;
            Color color = lit ? Palette.Of(light) : Palette.PlayerFill;
            if (blade != null)
            {
                blade.color = color;
            }

            if (slash != null)
            {
                slash.enabled = lit;
                slash.color = color;
            }
        }
    }
}
