using UnityEngine;

namespace UIGame
{
    /// <summary>
    /// The web version's two-tone pencil palette: graphite on light grey paper (the real world) and
    /// light graphite on dark paper (the mirror world). The UI uses the same greys.
    /// </summary>
    public static class Palette
    {
        // The two papers (and each world's pencil is the other world's paper)
        public static readonly Color LightPaper = Hex(0xBEBEBE);
        public static readonly Color DarkPaper = Hex(0x323232);

        // Player (the original sprite is white and tinted)
        public static readonly Color RealPlayer = DarkPaper;
        public static readonly Color MirrorPlayer = LightPaper;

        // Particles: graphite crumbs
        public static readonly Color RealDust = new Color(0.20f, 0.20f, 0.20f, 0.65f);
        public static readonly Color MirrorDust = new Color(0.80f, 0.80f, 0.80f, 0.6f);
        public static readonly Color RealMotes = new Color(0.20f, 0.20f, 0.20f, 0.30f);
        public static readonly Color MirrorMotes = new Color(0.80f, 0.80f, 0.80f, 0.28f);

        /// <summary>Sparkles when stepping through the mirror.</summary>
        public static readonly Color MirrorGlow = Hex(0xE8E8E8);
        /// <summary>The green exit door of the original.</summary>
        public static readonly Color ExitGlow = Hex(0x62CA75);

        // UI: pencil on the black HUD bands and on the dark menu cards
        public static readonly Color Chalk = Hex(0xE6E6E6);
        public static readonly Color Graphite = LightPaper;
        public static readonly Color FadedGraphite = Hex(0x8A8A8A);
        public static readonly Color Danger = Hex(0xC0433F);

        /// <summary>Key i and door i share a colour: coloured pencils that read on both papers.</summary>
        public static readonly Color[] Keys =
        {
            Hex(0xC0433F), // red, as the original key and doors
            Hex(0x4A86C5), // blue
            Hex(0xD19A2E), // ochre
            Hex(0x4FA35E), // green
            Hex(0x9667C2), // violet
        };

        public static Color KeyColor(int index) => Keys[((index % Keys.Length) + Keys.Length) % Keys.Length];

        public static Color Hex(int rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
    }
}
