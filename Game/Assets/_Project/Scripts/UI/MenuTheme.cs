using UnityEngine;

namespace Sora.UI
{
    /// <summary>
    /// The only place menu colours, type sizes and timing values live.
    /// Every value is taken from docs/art/PALETTE.md; adding a colour here is a palette bug.
    /// </summary>
    public static class MenuTheme
    {
        // Ramp A — neutral / interface
        public static readonly Color32 A1 = new Color32(0x12, 0x13, 0x16, 0xFF);
        public static readonly Color32 A2 = new Color32(0x23, 0x26, 0x2B, 0xFF);
        public static readonly Color32 A3 = new Color32(0x3E, 0x43, 0x48, 0xFF);
        public static readonly Color32 A4 = new Color32(0x6B, 0x70, 0x75, 0xFF);
        public static readonly Color32 A5 = new Color32(0xA9, 0xAD, 0xA8, 0xFF);
        public static readonly Color32 A6 = new Color32(0xF2, 0xEE, 0xE8, 0xFF);

        // Ramp B — signature red
        public static readonly Color32 B1 = new Color32(0x50, 0x00, 0x18, 0xFF);
        public static readonly Color32 B2 = new Color32(0x70, 0x28, 0x38, 0xFF);
        public static readonly Color32 B3 = new Color32(0x98, 0x38, 0x48, 0xFF);
        public static readonly Color32 B4 = new Color32(0xC8, 0x60, 0x70, 0xFF);

        // Ramp C — skin
        public static readonly Color32 C1 = new Color32(0xB0, 0x78, 0x68, 0xFF);
        public static readonly Color32 C2 = new Color32(0xE8, 0xC0, 0xB0, 0xFF);
        public static readonly Color32 C3 = new Color32(0xF0, 0xD0, 0xC0, 0xFF);

        // Ramp D — leather / dark brown
        public static readonly Color32 D1 = new Color32(0x4A, 0x3A, 0x32, 0xFF);
        public static readonly Color32 D2 = new Color32(0x60, 0x48, 0x40, 0xFF);
        public static readonly Color32 D3 = new Color32(0x98, 0x78, 0x60, 0xFF);

        // Ramp E — canvas / metal / trim
        public static readonly Color32 E1 = new Color32(0xD8, 0xC4, 0xA8, 0xFF);
        public static readonly Color32 E2 = new Color32(0xC8, 0xB8, 0xB8, 0xFF);
        public static readonly Color32 E3 = new Color32(0x8A, 0x90, 0x98, 0xFF);
        public static readonly Color32 E4 = new Color32(0xC0, 0xC8, 0xCC, 0xFF);

        // Ramp F — sandstone strata (world)
        public static readonly Color32 F1 = new Color32(0x4A, 0x2A, 0x26, 0xFF);
        public static readonly Color32 F2 = new Color32(0x6E, 0x3A, 0x30, 0xFF);
        public static readonly Color32 F3 = new Color32(0x98, 0x50, 0x3C, 0xFF);
        public static readonly Color32 F4 = new Color32(0xB8, 0x70, 0x50, 0xFF);
        public static readonly Color32 F5 = new Color32(0xD8, 0x9A, 0x6C, 0xFF);
        public static readonly Color32 F6 = new Color32(0xF0, 0xC0, 0x90, 0xFF);

        // Ramp G — atmosphere
        public static readonly Color32 G1 = new Color32(0xE8, 0xD8, 0xC0, 0xFF);
        public static readonly Color32 G2 = new Color32(0x88, 0x98, 0xB0, 0xFF);
        public static readonly Color32 G3 = new Color32(0x5A, 0x6C, 0x88, 0xFF);

        // Shared / signal
        public static readonly Color32 S1 = new Color32(0xA8, 0x50, 0x60, 0xFF);
        public static readonly Color32 S2 = new Color32(0xF0, 0xC8, 0x38, 0xFF);
        public static readonly Color32 S3 = new Color32(0xFF, 0xFF, 0xFF, 0xFF);

        // Signal red — UI-only editorial token (recorded in docs/UI_DIRECTION.md).
        // Measured from the owner's Canyon Heat reference; hotter than the PSX ramp's B4.
        public static readonly Color32 R1 = new Color32(0xD1, 0x39, 0x4F, 0xFF);
        public static readonly Color32 R2 = new Color32(0x8E, 0x22, 0x31, 0xFF);

        // Emissive signals (never on a diffuse material)
        public static readonly Color32 X1 = new Color32(0x40, 0xD8, 0xE0, 0xFF);
        public static readonly Color32 X2 = new Color32(0xF0, 0xA0, 0x20, 0xFF);
        public static readonly Color32 X3 = new Color32(0xE0, 0x48, 0xC0, 0xFF);

        // Type scale
        public const float TypeDisplay = 132f;
        public const float TypeH1 = 64f;
        public const float TypeH2 = 40f;
        public const float TypeH3 = 26f;
        public const float TypeBody = 17f;
        public const float TypeSmall = 13f;
        public const float TypeMicro = 10f;

        // Layout
        public const float Margin = 72f;
        public const float TopMargin = 64f;
        public const float BottomMargin = 64f;
        public const float TransitionSeconds = 0.1f;
        public const float FocusSeconds = 0.09f;
        public const float HoverSeconds = 0.08f;

        public static Color Alpha(Color32 c, float alpha)
        {
            return new Color(c.r / 255f, c.g / 255f, c.b / 255f, alpha);
        }

        public static Color Solid(Color32 c)
        {
            return new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
        }
    }
}
