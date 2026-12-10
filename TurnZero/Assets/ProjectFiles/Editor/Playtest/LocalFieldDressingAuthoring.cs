using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TurnZero.Editor
{
    internal static class LocalFieldDressingAuthoring
    {
        private const string City = GameDefinitions.SyntyCityPrefabRoot;
        private const string Mech = GameDefinitions.MechSpiderPrefabRoot;

        internal static void Apply(BattleConfiguration configuration)
        {
            Color[] colors = { new Color(0.4f, 0.8f, 0.95f), new Color(0.45f, 0.9f, 0.6f), new Color(0.7f, 0.6f, 1) };
            FieldDefinition[] fields = configuration.Fields
                .Where(field => AssetDatabase.GetAssetPath(field) != GameDefinitions.CyberpunkFieldPath).Take(colors.Length).ToArray();
            for (int index = 0; index < fields.Length; index++)
            {
                string path = AssetDatabase.GetAssetPath(fields[index].Appearance.Backdrop);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Transform previous = root.transform.Find("Asset perimeter dressing");
                    if (previous != null)
                    {
                        Object.DestroyImmediate(previous.gameObject);
                    }

                    foreach (Transform terminal in root.GetComponentsInChildren<Transform>(true).Where(t =>
                        t.name == "Neutral boundary terminal" || t.name == "Neutral boundary indicator").ToArray())
                    {
                        Object.DestroyImmediate(terminal.gameObject);
                    }

                    GameObject dressing = new GameObject("Asset perimeter dressing");
                    dressing.transform.SetParent(root.transform, false);
                    foreach (int side in new[] { -1, 1 })
                    {
                        foreach (int end in new[] { -1, 1 })
                        {
                            WorldAssetAuthoring.Part(dressing.transform, City + "Environments/SM_Env_Ground_Tile_Floating_Platform_01",
                                new Vector3(side * 34.4f, -0.3f, end * 23.5f), new Vector3(7.8f, 0.6f, 33));
                            WorldAssetAuthoring.Part(dressing.transform, City + "Environments/SM_Env_Floor_01",
                                new Vector3(side * 34.4f, -0.02f, end * 23.5f), new Vector3(7.3f, 0.1f, 32.5f));
                            WorldAssetAuthoring.Part(dressing.transform, City + "Props/SM_Prop_ControlPanel_02",
                                new Vector3(side * 30.8f, 0.4f, end * 9), new Vector3(0.5f, 0.8f, 0.5f), new Vector3(0, side * 90, 0));
                            WorldAssetAuthoring.Signal(dressing.transform, "Signal neutral terminal", PrimitiveType.Cube,
                                new Vector3(side * 31, 0.85f, end * 9), new Vector3(0.4f, 0.04f, 0.45f), colors[index]);
                            if (index == 0)
                            {
                                WorldAssetAuthoring.Part(dressing.transform, Mech + "Tanks/Chassis_Carrier_Lvl1",
                                    new Vector3(side * 35.5f, 1.1f, end * 31), new Vector3(4, 2.2f, 5), new Vector3(0, end * 90, 0));
                                WorldAssetAuthoring.Part(dressing.transform, City + "Props/SM_Prop_Crate_Large_01",
                                    new Vector3(side * 34, 0.6f, end * 18), new Vector3(2.4f, 1.2f, 1.7f));
                                WorldAssetAuthoring.Part(dressing.transform, City + "Props/SM_Prop_Crate_Military_03",
                                    new Vector3(side * 34, 1.55f, end * 18), new Vector3(1.6f, 0.7f, 1.3f));
                            }
                            else if (index == 1)
                            {
                                WorldAssetAuthoring.Part(dressing.transform, City + "Buildings/SM_Bld_Power_02",
                                    new Vector3(side * 36, 1.5f, end * 29), new Vector3(4, 3, 4));
                                WorldAssetAuthoring.Part(dressing.transform, City + "Props/SM_Prop_Pipes_03",
                                    new Vector3(side * 34, 0.5f, end * 17), new Vector3(2, 1, 4));
                            }
                            else
                            {
                                WorldAssetAuthoring.Part(dressing.transform, City + "Props/SM_Prop_Barrier_03",
                                    new Vector3(side * 34, 0.65f, end * 19), new Vector3(3.2f, 1.3f, 1.5f), new Vector3(0, 90, 0));
                                WorldAssetAuthoring.Part(dressing.transform, City + "Props/SM_Prop_Crate_Military_03",
                                    new Vector3(side * 34, 0.5f, end * 34), new Vector3(2.2f, 1, 1.5f));
                                WorldAssetAuthoring.Part(dressing.transform, City + "Props/SM_Prop_Antenna",
                                    new Vector3(side * 35.5f, 1.5f, end * 10), new Vector3(0.8f, 3, 0.8f));
                            }
                        }

                        foreach (int end in new[] { -1, 1 })
                        {
                            WorldAssetAuthoring.Part(dressing.transform, City + "Environments/SM_Env_Ground_Tile_Floating_Platform_01",
                                new Vector3(side * 24, -0.3f, end * 49.4f), new Vector3(8, 0.6f, 8));
                            WorldAssetAuthoring.Part(dressing.transform, City + "Environments/SM_Env_Floor_01",
                                new Vector3(side * 24, -0.02f, end * 49.4f), new Vector3(7.5f, 0.1f, 7.5f));
                        }

                        WorldAssetAuthoring.Part(dressing.transform, index == 1 ? City + "Buildings/SM_Bld_Power_04" : City + "Props/SM_Prop_Crate_Large_01",
                            new Vector3(side * 24, index == 1 ? 1.8f : 0.7f, 51), index == 1 ? new Vector3(1.4f, 3.6f, 1.4f) : new Vector3(3, 1.4f, 2));
                        WorldAssetAuthoring.Part(dressing.transform, City + "Props/SM_Prop_Crate_Military_01",
                            new Vector3(side * 24, 0.4f, -50), new Vector3(2.5f, 0.8f, 1.5f));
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
}
