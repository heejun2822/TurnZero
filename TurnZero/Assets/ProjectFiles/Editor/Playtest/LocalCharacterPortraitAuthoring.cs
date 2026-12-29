using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TurnZero.Editor
{
    public static class LocalCharacterPortraitAuthoring
    {
        [MenuItem("TurnZero/Local Playtest/Update character portraits")]
        public static void UpdatePortraits()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before updating character portraits.");
            }

            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            Apply(configuration);
        }

        internal static void Apply(BattleConfiguration configuration)
        {
            string folder = GameDefinitions.AssetRoot + "Art/UI/Portraits";
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();

            foreach (CharacterDefinition character in configuration.Characters)
            {
                string path = folder + "/" + character.Values.Id + ".png";
                Capture(character.Model, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
                character.Portrait = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                EditorUtility.SetDirty(character);
            }

            AssetDatabase.SaveAssets();
        }

        private static void Capture(GameObject model, string path)
        {
            PreviewRenderUtility preview = new PreviewRenderUtility();

            try
            {
                GameObject instance = UnityEngine.Object.Instantiate(model);
                preview.AddSingleGO(instance);
                Bounds bounds = new Bounds(instance.transform.position, Vector3.zero);

                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    if (renderer.enabled)
                    {
                        bounds.Encapsulate(renderer.bounds);
                    }
                }

                Vector3 target = bounds.center + Vector3.up * 0.1f;
                preview.camera.transform.position = target + new Vector3(2, 0.9f, 4);
                preview.camera.transform.LookAt(target);
                preview.camera.orthographic = true;
                Vector3 right = preview.camera.transform.right;
                Vector3 up = preview.camera.transform.up;
                float horizontal = Mathf.Abs(right.x) * bounds.extents.x + Mathf.Abs(right.y) * bounds.extents.y + Mathf.Abs(right.z) * bounds.extents.z;
                float vertical = Mathf.Abs(up.x) * bounds.extents.x + Mathf.Abs(up.y) * bounds.extents.y + Mathf.Abs(up.z) * bounds.extents.z;
                preview.camera.orthographicSize = Mathf.Max(horizontal, vertical) + 0.12f;
                preview.camera.nearClipPlane = 0.1f;
                preview.camera.farClipPlane = 30;
                preview.camera.clearFlags = CameraClearFlags.SolidColor;
                preview.camera.backgroundColor = Color.clear;
                preview.ambientColor = new Color(0.55f, 0.55f, 0.55f);
                preview.lights[0].intensity = 1.3f;
                preview.lights[0].transform.rotation = Quaternion.Euler(35, -30, 0);
                preview.lights[1].intensity = 0.8f;
                preview.lights[1].transform.rotation = Quaternion.Euler(320, 130, 0);
                Texture2D black = null;
                Texture2D white = null;
                Texture2D transparent = null;

                try
                {
                    black = RenderPortrait(preview, Color.black);
                    white = RenderPortrait(preview, Color.white);
                    transparent = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                    // The preview's RGB output omits alpha; two background renders recover coverage in linear space.
                    Color[] pixels = black.GetPixels();
                    Color[] lightPixels = white.GetPixels();
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        Color dark = pixels[i].linear;
                        Color light = lightPixels[i].linear;
                        float coverage = 1 - Mathf.Clamp01(Mathf.Max(light.r - dark.r, light.g - dark.g, light.b - dark.b));
                        Color color = coverage > 1 / 255f ? (dark / coverage).gamma : Color.clear;
                        color.a = coverage;
                        pixels[i] = color;
                    }
                    transparent.SetPixels(pixels);
                    transparent.Apply();
                    File.WriteAllBytes(path, transparent.EncodeToPNG());
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(black);
                    UnityEngine.Object.DestroyImmediate(white);
                    UnityEngine.Object.DestroyImmediate(transparent);
                }
            }
            finally
            {
                preview.Cleanup();
            }
        }

        private static Texture2D RenderPortrait(PreviewRenderUtility preview, Color background)
        {
            preview.BeginStaticPreview(new Rect(0, 0, 256, 256));
            preview.camera.backgroundColor = background;
            preview.Render(true, false);
            return preview.EndStaticPreview();
        }
    }
}
