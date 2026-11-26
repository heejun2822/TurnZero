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
                preview.camera.backgroundColor = new Color(0.035f, 0.065f, 0.09f);
                preview.ambientColor = new Color(0.55f, 0.55f, 0.55f);
                preview.lights[0].intensity = 1.3f;
                preview.lights[0].transform.rotation = Quaternion.Euler(35, -30, 0);
                preview.lights[1].intensity = 0.8f;
                preview.lights[1].transform.rotation = Quaternion.Euler(320, 130, 0);
                preview.BeginStaticPreview(new Rect(0, 0, 256, 256));
                preview.Render(true, false);
                Texture2D image = preview.EndStaticPreview();

                try
                {
                    File.WriteAllBytes(path, image.EncodeToPNG());
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(image);
                }
            }
            finally
            {
                preview.Cleanup();
            }
        }
    }
}
