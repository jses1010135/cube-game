using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Application
{
    /// <summary>
    /// X-01。場景常數：錨點、跑道、碰撞矩形（DEC-04）。
    /// 世界單位 = 版面像素；版面 (canvasX, canvasY) → 世界 (canvasX - 480, 270 - canvasY)。
    /// 預設值與 docs/implement/04-介面版面對照.md 第 2 節相同。
    /// </summary>
    [CreateAssetMenu(menuName = "Cube Rhythm/Playfield Layout", fileName = "PlayfieldLayout")]
    public sealed class PlayfieldLayout : ScriptableObject
    {
        public float playerX = -230f;
        public float highY = 50f;
        public float lowY = -90f;
        public float bossAnchorX = -50f;
        public Vector2 playerSize = new Vector2(52f, 52f);
        public Vector2 mobSize = new Vector2(44f, 44f);
        public Vector2 bossSize = new Vector2(104f, 104f);
        public float separationEpsilon = 1f;
        public Vector2 zoneMin = new Vector2(-348f, -146f);
        public Vector2 zoneMax = new Vector2(348f, 142f);

        public float PlayerHalfWidth => playerSize.x * 0.5f;
        public float MobHalfWidth => mobSize.x * 0.5f;
        public float BossHalfWidth => bossSize.x * 0.5f;

        public float LaneY(Lane lane)
        {
            return lane == Lane.High ? highY : lowY;
        }
    }

    /// <summary>第一版配色（版面對照第 8 節）。不是平衡常數。</summary>
    public static class Palette
    {
        public static readonly Color Red = new Color32(226, 59, 59, 255);
        public static readonly Color Green = new Color32(46, 155, 74, 255);
        public static readonly Color PlayerFill = new Color32(230, 230, 230, 255);
        public static readonly Color PlayerStroke = new Color32(17, 17, 17, 255);
        public static readonly Color LampFrame = new Color32(136, 136, 136, 255);
        public static readonly Color NeutralStroke = new Color32(136, 136, 136, 255);
        public static readonly Color EnemyFill = new Color32(208, 208, 208, 255);
        public static readonly Color HudBackground = new Color32(30, 30, 30, 255);
        public static readonly Color HudText = new Color32(245, 245, 245, 255);
        public static readonly Color HudMuted = new Color32(170, 170, 170, 255);
        public static readonly Color RestartButton = new Color32(70, 110, 220, 255);
        public static readonly Color RestartText = new Color32(255, 255, 255, 255);
        public static readonly Color Ground = new Color32(48, 52, 58, 255);
        public static readonly Color GroundStripe = new Color32(66, 72, 80, 255);
        public static readonly Color CameraClear = new Color32(24, 24, 28, 255);
        public static readonly Color PadFill = new Color32(40, 40, 46, 220);
        public static readonly Color PadStroke = new Color32(200, 200, 200, 255);

        public static Color Of(LightColor color)
        {
            switch (color)
            {
                case LightColor.Red:
                    return Red;
                case LightColor.Green:
                    return Green;
                default:
                    return NeutralStroke;
            }
        }
    }
}
