using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TurnZero.Editor
{
    // Creates shared indicator assets and applies them to product-owned tile/actor prefabs.
    public static class LocalFieldIndicatorAuthoring
    {
        [MenuItem("TurnZero/Local Playtest/Apply field indicator design")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before updating field indicators.");
            }

            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            CreateAssets(configuration);
            // Update the source tile first, then only migrate remaining instance overrides.
            UpdatePrefab(GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab");
            List<string> prefabs = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { GameDefinitions.AssetRoot.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/Prototype/") || path == GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab")
                {
                    continue;
                }

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab.GetComponentInChildren<LocalTileView>(true) != null ||
                    prefab.GetComponentInChildren<LocalActorView>(true) != null ||
                    prefab.GetComponentInChildren<LocalPathView>(true) != null)
                {
                    prefabs.Add(path);
                }
            }

            prefabs.Sort((first, second) =>
            {
                int firstCount = AssetDatabase.LoadAssetAtPath<GameObject>(first).GetComponentsInChildren<LocalTileView>(true).Length;
                int secondCount = AssetDatabase.LoadAssetAtPath<GameObject>(second).GetComponentsInChildren<LocalTileView>(true).Length;
                return firstCount.CompareTo(secondCount);
            });
            foreach (string path in prefabs)
            {
                UpdatePrefab(path);
            }

            AssetDatabase.SaveAssets();
        }

        internal static void CreateAssets(BattleConfiguration configuration)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(GameDefinitions.FieldIndicatorMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("TurnZero/Field Indicator"));
                AssetDatabase.CreateAsset(material, GameDefinitions.FieldIndicatorMaterialPath);
            }
            material.SetColor("_ReservedColor", LocalFieldIndicatorStyle.Reserved);
            material.SetColor("_FocusColor", LocalFieldIndicatorStyle.Focus);
            EditorUtility.SetDirty(material);

            Mesh quad = AssetDatabase.LoadAssetAtPath<Mesh>(GameDefinitions.FieldIndicatorQuadPath);
            if (quad == null)
            {
                quad = new Mesh { name = "Field indicator quad" };
                quad.vertices = new[]
                {
                    new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f),
                    new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f)
                };
                quad.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
                quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                quad.RecalculateBounds();
                AssetDatabase.CreateAsset(quad, GameDefinitions.FieldIndicatorQuadPath);
            }

            configuration.FieldIndicators = material;
            EditorUtility.SetDirty(configuration);
        }

        internal static void Configure(Transform marker)
        {
            MeshFilter filter = marker.GetComponent<MeshFilter>();
            Mesh quad = AssetDatabase.LoadAssetAtPath<Mesh>(GameDefinitions.FieldIndicatorQuadPath);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(GameDefinitions.FieldIndicatorMaterialPath);
            if (filter.sharedMesh != quad)
            {
                filter.sharedMesh = quad;
            }

            MeshRenderer renderer = marker.GetComponent<MeshRenderer>();
            if (renderer.sharedMaterial != material)
            {
                renderer.sharedMaterial = material;
            }

            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            marker.localRotation = Quaternion.identity;
            Vector3 position = marker.localPosition;
            position.y = 0.06f;
            marker.localPosition = position;
            RemoveInheritedOverrides(marker);
        }

        private static void RemoveInheritedOverrides(Transform marker)
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(marker))
            {
                return;
            }

            Transform source = PrefabUtility.GetCorrespondingObjectFromSource(marker);
            MeshFilter filter = marker.GetComponent<MeshFilter>();
            MeshFilter sourceFilter = source.GetComponent<MeshFilter>();
            MeshRenderer renderer = marker.GetComponent<MeshRenderer>();
            MeshRenderer sourceRenderer = source.GetComponent<MeshRenderer>();
            RevertMatchingProperty(filter, "m_Mesh", filter.sharedMesh == sourceFilter.sharedMesh);
            RevertMatchingProperty(renderer, "m_Materials.Array.data[0]", renderer.sharedMaterial == sourceRenderer.sharedMaterial);
            RevertMatchingProperty(renderer, "m_ReceiveShadows", renderer.receiveShadows == sourceRenderer.receiveShadows);
            RevertMatchingProperty(marker, "m_LocalPosition.y", Mathf.Approximately(marker.localPosition.y, source.localPosition.y));
        }

        private static void RevertMatchingProperty(UnityEngine.Object target, string path, bool matches)
        {
            if (!matches)
            {
                return;
            }

            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property.prefabOverride)
            {
                PrefabUtility.RevertPropertyOverride(property, InteractionMode.AutomatedAction);
            }
        }

        private static void UpdatePrefab(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (LocalTileView tile in root.GetComponentsInChildren<LocalTileView>(true))
                {
                    Configure(tile.transform.Find("Range outline"));
                }

                foreach (LocalActorView actor in root.GetComponentsInChildren<LocalActorView>(true))
                {
                    Transform marker = actor.transform.Find("Selection");
                    Configure(marker);
                    marker.localScale = new Vector3(2.1f, 1, 2.1f);
                }

                foreach (LocalPathView pathView in root.GetComponentsInChildren<LocalPathView>(true))
                {
                    LineRenderer line = pathView.GetComponent<LineRenderer>();
                    line.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(GameDefinitions.FieldIndicatorMaterialPath);
                    LocalFieldIndicatorStyle.Track(line, 3, 3);
                    line.widthCurve = AnimationCurve.Constant(0, 1, 1);
                    line.widthMultiplier = 0.84f;
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
