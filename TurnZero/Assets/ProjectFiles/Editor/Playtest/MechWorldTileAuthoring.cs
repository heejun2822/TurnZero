using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    public static class MechWorldTileAuthoring
    {
        public static GameObject Build(string theme, TerrainKind kind, bool alternate, string fragment = null)
        {
            string root = GameDefinitions.MechWorldArtRoot;
            Directory.CreateDirectory(root + "Prefabs/Tiles");
            Directory.CreateDirectory(root + "Meshes");
            string suffix = alternate ? "B" : "";
            string floorName = kind == TerrainKind.Ground && fragment != null ? fragment : theme + "Floor" + suffix;
            GameObject floor = AssetDatabase.LoadAssetAtPath<GameObject>(root + "Models/" + floorName + ".fbx");
            MeshFilter sourceMesh = floor.GetComponentInChildren<MeshFilter>();
            string meshPath = root + "Meshes/" + floorName + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }

            mesh.Clear();
            Matrix4x4 alignment = fragment != null && kind == TerrainKind.Ground
                ? Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)) : Matrix4x4.identity;
            mesh.CombineMeshes(new[] { new CombineInstance { mesh = sourceMesh.sharedMesh, transform = alignment * sourceMesh.transform.localToWorldMatrix } });
            mesh.name = floorName;
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject template = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab");
                GameObject cell = (GameObject)PrefabUtility.InstantiatePrefab(template, scene);
                PrefabUtility.UnpackPrefabInstance(cell, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                LocalTileView view = cell.GetComponent<LocalTileView>();
                SerializedObject serialized = new SerializedObject(view);
                MeshFilter deck = (MeshFilter)serialized.FindProperty("deckPanel").objectReferenceValue;
                Renderer floorRenderer = (Renderer)serialized.FindProperty("deckRenderer").objectReferenceValue;
                Renderer surface = (Renderer)serialized.FindProperty("surface").objectReferenceValue;
                GameObject previous = (GameObject)serialized.FindProperty("terrainObject").objectReferenceValue;
                if (previous != null)
                {
                    Object.DestroyImmediate(previous);
                }

                string materialName = theme == "Station" ? "Armor" : theme == "Urban" ? "Asphalt" : theme == "Desert" ? "Sand" : "Mud";
                deck.sharedMesh = mesh;
                floorRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(root + "Materials/" + materialName + ".mat");
                floorRenderer.enabled = true;
                surface.enabled = false;
                Bounds bounds = mesh.bounds;
                Vector3 scale = new Vector3(3 / bounds.size.x, 0.55f, 3 / bounds.size.z);
                deck.transform.localScale = scale;
                deck.transform.localPosition = -Vector3.Scale(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z), scale) + Vector3.up * 0.01f;
                string terrainName = fragment ?? theme + (kind == TerrainKind.Wall ? "Wall" : "Cover") + suffix;
                GameObject terrain = kind == TerrainKind.Ground ? null : MechWorldMaterials.Instantiate(terrainName, cell.transform, fragment != null);
                GameObject terrainPrefab = null;
                if (terrain != null)
                {
                    string terrainPath = root + "Prefabs/Tiles/" + terrainName + "Model.prefab";
                    terrainPrefab = PrefabUtility.SaveAsPrefabAsset(terrain, terrainPath);
                }

                serialized.Update();
                serialized.FindProperty("terrainPrefab").objectReferenceValue = terrainPrefab;
                serialized.FindProperty("terrainObject").objectReferenceValue = terrain;
                serialized.FindProperty("terrain").intValue = (int)kind;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                FieldTerrainCell marker = cell.GetComponent<FieldTerrainCell>();
                if (marker == null)
                {
                    marker = cell.AddComponent<FieldTerrainCell>();
                }

                marker.Kind = kind;
                string cellName = fragment ?? theme + kind + suffix;
                return PrefabUtility.SaveAsPrefabAsset(cell, root + "Prefabs/Tiles/" + cellName + ".prefab");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
