using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TurnZero.Editor
{
    public static class MechWorldInspection
    {
        public static void ExportOwned()
        {
            MechWorldKitbashAuthoring.Export();
        }

        public static object InspectConnected()
        {
            string path = GameDefinitions.MechWorldArtRoot + "Models/UrbanGroundL3.fbx";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return source.GetComponentsInChildren<Renderer>().Select(renderer => new
            {
                renderer.name,
                Center = renderer.bounds.center.ToString(),
                Size = renderer.bounds.size.ToString()
            }).ToArray();
        }

        public static object InspectDesert()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.MechWorldArtRoot + "Prefabs/Tiles/DesertCoverDominoComplete.prefab");
            return source.GetComponentsInChildren<MeshFilter>().Select(filter => new
            {
                filter.name,
                MeshCenter = filter.sharedMesh.bounds.center.ToString(),
                MeshSize = filter.sharedMesh.bounds.size.ToString(),
                WorldCenter = filter.GetComponent<Renderer>().bounds.center.ToString(),
                WorldSize = filter.GetComponent<Renderer>().bounds.size.ToString(),
                Position = filter.transform.position.ToString(),
                Scale = filter.transform.lossyScale.ToString(),
                Matrix = filter.transform.localToWorldMatrix.ToString()
            }).ToArray();
        }

        public static object Build()
        {
            MechWorldFieldAuthoring.Build();
            return Inspect();
        }

        public static object RefreshSurfacesAndProps()
        {
            MechWorldMaterials.Build();
            MechWorldPropAuthoring.Build();
            foreach (string theme in MechWorldFieldAuthoring.Themes)
            {
                MechWorldTileAuthoring.Build(theme, TerrainKind.Ground, false);
                MechWorldTileAuthoring.Build(theme, TerrainKind.Ground, true);
                foreach (string shape in new[] { "Domino", "L3", "Plus5" })
                {
                    TerrainStampDefinition stamp = MechWorldFieldAuthoring.Stamp(theme, TerrainKind.Ground, shape);
                    for (int index = 0; index < stamp.Cells.Length; index++)
                    {
                        MechWorldTileAuthoring.Build(theme, TerrainKind.Ground, false, theme + "Ground" + shape + "Cell" + index);
                    }
                }

                FieldEnvironmentProfile profile = AssetDatabase.LoadAssetAtPath<FieldEnvironmentProfile>(GameDefinitions.MechWorldDataRoot + "Environments/" + theme + ".asset");
                MechWorldBackdropAuthoring.Build(theme, profile);
            }

            return Inspect();
        }

        public static object Inspect()
        {
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            return new
            {
                Pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null ? UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name : "Built-in",
                Quality = QualitySettings.names[QualitySettings.GetQualityLevel()],
                Shadows = QualitySettings.shadows.ToString(),
                ProfileKey = AssetDatabase.LoadAssetAtPath<FieldEnvironmentProfile>(GameDefinitions.MechWorldDataRoot + "Environments/Station.asset")?.KeyIntensity,
                Models = new[] { "StationFloor", "CommandFoundry", "HabitatBlock" }.Select(name =>
                {
                    GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.MechWorldArtRoot + "Models/" + name + ".fbx");
                    return new
                    {
                        Name = name,
                        Meshes = model.GetComponentsInChildren<MeshFilter>().Select(filter => new
                        {
                            Name = filter.name,
                            Bounds = filter.sharedMesh.bounds.size.ToString(),
                            World = filter.GetComponent<Renderer>().bounds.size.ToString(),
                            Scale = filter.transform.lossyScale.ToString()
                        }).ToArray()
                    };
                }).ToArray(),
                MechMaterials = configuration.Characters[0].Model.GetComponentsInChildren<Renderer>()
                    .SelectMany(renderer => renderer.sharedMaterials).Distinct().Select(material => new
                    {
                        Name = material.name,
                        Shader = material.shader.name,
                        Metallic = material.HasProperty("_Metallic") ? material.GetFloat("_Metallic") : -1,
                        Smoothness = material.HasProperty("_Smoothness") ? material.GetFloat("_Smoothness") : -1,
                        MetalMap = material.HasProperty("_MetallicGlossMap") && material.GetTexture("_MetallicGlossMap") != null
                            ? AssetDatabase.GetAssetPath(material.GetTexture("_MetallicGlossMap")) : "",
                        Keywords = material.shaderKeywords
                    }).ToArray()
            };
        }
    }
}
