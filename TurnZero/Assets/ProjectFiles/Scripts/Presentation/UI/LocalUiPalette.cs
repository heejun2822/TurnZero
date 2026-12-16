using UnityEngine;

namespace TurnZero
{
    // Shared display colours for the lobby and the compact tactical HUD.
    public static class LocalUiPalette
    {
        public static readonly Color Panel = new Color(0.055f, 0.085f, 0.115f, 1);
        public static readonly Color Inset = new Color(0.035f, 0.060f, 0.085f, 0.96f);
        public static readonly Color Raised = new Color(0.095f, 0.145f, 0.185f, 0.98f);
        public static readonly Color Edge = new Color(0.27f, 0.36f, 0.42f, 0.68f);
        public static readonly Color Frame = new Color(0.45f, 0.53f, 0.58f);
        public static readonly Color Text = new Color(0.89f, 0.94f, 0.96f);
        public static readonly Color Muted = new Color(0.54f, 0.65f, 0.71f);
        public static readonly Color Ally = new Color(0.24f, 0.78f, 0.77f);
        public static readonly Color Enemy = new Color(0.93f, 0.38f, 0.38f);
        public static readonly Color Target = new Color(0.40f, 0.88f, 0.91f);
        public static readonly Color Reserved = new Color(0.91f, 0.72f, 0.39f);
        public static readonly Color Empty = new Color(0.20f, 0.28f, 0.34f);
    }
}
