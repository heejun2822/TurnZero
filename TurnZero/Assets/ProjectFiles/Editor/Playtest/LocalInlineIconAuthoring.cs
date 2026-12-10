using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

namespace TurnZero.Editor
{
    // Packs the canonical HUD PNGs for TextMesh Pro without changing their sprite import settings.
    public static class LocalInlineIconAuthoring
    {
        public static TMP_SpriteAsset Build(LocalHudIcons icons)
        {
            const int tileSize = 256;
            const int columns = 4;
            const int atlasSize = tileSize * columns;
            string texturePath = GameDefinitions.AssetRoot + "Art/UI/Icons/inline-icons.png";
            Texture2D atlas = new Texture2D(atlasSize, atlasSize, TextureFormat.RGBA32, false);
            atlas.SetPixels32(new Color32[atlasSize * atlasSize]);
            foreach (HudIcon icon in Enum.GetValues(typeof(HudIcon)))
            {
                Texture2D source = new Texture2D(2, 2);
                try
                {
                    ImageConversion.LoadImage(source, File.ReadAllBytes(AssetDatabase.GetAssetPath(icons.Get(icon))));
                    int x = (int)icon % columns * tileSize;
                    int y = atlasSize - ((int)icon / columns + 1) * tileSize;
                    atlas.SetPixels32(x, y, tileSize, tileSize, source.GetPixels32());
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(source);
                }
            }

            File.WriteAllBytes(texturePath, atlas.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(atlas);
            AssetDatabase.ImportAsset(texturePath);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = atlasSize;
            importer.SaveAndReimport();

            string path = GameDefinitions.AssetRoot + "Data/LocalInlineIcons.asset";
            TMP_SpriteAsset asset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                asset.name = "LocalInlineIcons";
                AssetDatabase.CreateAsset(asset, path);
                asset.material = new Material(Shader.Find("TextMeshPro/Sprite")) { name = "LocalInlineIcons Material" };
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            SerializedObject serialized = new SerializedObject(asset);
            serialized.FindProperty("m_Version").stringValue = "1.1.0";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            asset.spriteSheet = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            asset.material.mainTexture = asset.spriteSheet;
            asset.spriteGlyphTable.Clear();
            asset.spriteCharacterTable.Clear();
            foreach (HudIcon icon in Enum.GetValues(typeof(HudIcon)))
            {
                int index = (int)icon;
                GlyphRect rect = new GlyphRect(index % columns * tileSize, atlasSize - (index / columns + 1) * tileSize, tileSize, tileSize);
                TMP_SpriteGlyph glyph = new TMP_SpriteGlyph((uint)index, new GlyphMetrics(tileSize, tileSize, 0, 224, tileSize), rect, 1, 0);
                TMP_SpriteCharacter character = new TMP_SpriteCharacter((uint)(0xE000 + index), asset, glyph) { name = icon.ToString(), scale = 1 };
                asset.spriteGlyphTable.Add(glyph);
                asset.spriteCharacterTable.Add(character);
            }

            asset.UpdateLookupTables();
            EditorUtility.SetDirty(asset.material);
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
