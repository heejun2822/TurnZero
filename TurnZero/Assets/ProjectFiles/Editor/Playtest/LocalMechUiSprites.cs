using System.IO;
using UnityEditor;
using UnityEngine;

namespace TurnZero.Editor
{
    // These sprites are also used directly by stateful portrait and action views.
    public static class LocalMechUiSprites
    {
        public static Sprite BottomRightCutFrame { get; private set; }
        public static Sprite BottomRightCutSurface { get; private set; }
        public static Sprite RoundBadge { get; private set; }

        public static void Ensure()
        {
            BottomRightCutFrame = Load("Frames/BottomRightCutFrame");
            BottomRightCutSurface = Load("Frames/BottomRightCutSurface");
            RoundBadge = Load("Decorations/RoundBadge");
        }

        private static Sprite Load(string name)
        {
            string path = GameDefinitions.AssetRoot + "Art/UI/" + name + ".png";
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new FileNotFoundException("Missing UI sprite", path);
        }
    }
}
