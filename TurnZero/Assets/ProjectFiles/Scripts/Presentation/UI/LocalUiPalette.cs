using UnityEngine;

namespace TurnZero
{
    // Shared display colours for the lobby and the compact tactical HUD.
    public static class LocalUiPalette
    {
        public static readonly Color Panel = new Color(0.065f, 0.075f, 0.09f, 1);
        public static readonly Color Inset = new Color(0.035f, 0.043f, 0.055f, 0.96f);
        public static readonly Color Raised = new Color(0.12f, 0.135f, 0.15f, 0.98f);
        public static readonly Color Edge = new Color(0.32f, 0.35f, 0.39f, 0.68f);
        public static readonly Color Frame = new Color(0.54f, 0.58f, 0.62f);
        public static readonly Color Primary = new Color(0.82f, 0.85f, 0.88f);
        public static readonly Color SlotSurface = new Color(0.09f, 0.15f, 0.18f);
        public static readonly Color Command = new Color(0.035f, 0.16f, 0.18f);
        public static readonly Color ConsoleFrame = new Color(0.34f, 0.49f, 0.53f, 0.92f);
        public static readonly Color Focus = new Color(0.96f, 0.97f, 0.98f);
        public static readonly Color Text = new Color(0.89f, 0.94f, 0.96f);
        public static readonly Color Muted = new Color(0.60f, 0.63f, 0.67f);
        public static readonly Color Status = new Color(173 / 255f, 143 / 255f, 230 / 255f);
        public static readonly Color Timing = new Color(143 / 255f, 182 / 255f, 1);
        public static readonly Color Ally = new Color(0.24f, 0.78f, 0.77f);
        public static readonly Color Enemy = new Color(0.93f, 0.38f, 0.38f);
        public static readonly Color Target = new Color(0.40f, 0.88f, 0.91f);
        public static readonly Color Reserved = new Color(0.91f, 0.72f, 0.39f);
        public static readonly Color Empty = new Color(0.20f, 0.28f, 0.34f);
    }
}
