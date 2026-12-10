using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    // Builds a separately selectable battlefield from the imported Cyberpunk City geometry.
    public static class CyberpunkCityAuthoring
    {
        private const string Source = "Assets/External/HIVEMIND/CyberpunkCity/HDRP(Default)/Art/";
        private const string Root = GameDefinitions.CyberpunkArtRoot;
        private static readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();

        [MenuItem("TurnZero/Local Playtest/Create Cyberpunk comparison field")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before authoring the Cyberpunk field.");
            }

            Directory.CreateDirectory(Root + "Models");
            Directory.CreateDirectory(Root + "Materials");
            Directory.CreateDirectory(Root + "Effects");
            AssetDatabase.Refresh();
            materials.Clear();
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            GameRules rules = configuration.CreateRules(0);
            BuildObstacle("Wall", true, 0);
            BuildObstacle("Low obstacle", false, 0);
            foreach (int connections in rules.Walls.Select(cell => Connections(rules, cell)).Distinct())
            {
                BuildObstacle("Wall joined " + connections, true, connections);
            }

            BuildBase();
            BuildMarker("Craft module", null);
            BuildMarker("Portal entrance", StructureKind.PortalEntrance);
            BuildMarker("Portal exit", StructureKind.PortalExit);
            BuildMarker("Vision relay", StructureKind.Beacon);
            BuildPortalEffects(configuration);
            BuildBackdrop();

            Prefab("Depot terrain", root =>
            {
                Grid grid = root.AddComponent<Grid>();
                grid.cellSize = new Vector3(3, 3, 1);
                grid.cellSwizzle = GridLayout.CellSwizzle.XZY;
                GameObject map = new GameObject("Terrain", typeof(Tilemap));
                map.transform.SetParent(root.transform, false);
                foreach (FieldTerrainCell source in configuration.Fields[0].TerrainMap.GetComponentsInChildren<FieldTerrainCell>(true))
                {
                    GameObject cell;
                    if (source.Kind == TerrainKind.Ground)
                    {
                        cell = new GameObject(source.name, typeof(FieldTerrainCell));
                        SceneManager.MoveGameObjectToScene(cell, root.scene);
                    }
                    else
                    {
                        GameObject template = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab");
                        cell = (GameObject)PrefabUtility.InstantiatePrefab(template, root.scene);
                        PrefabUtility.UnpackPrefabInstance(cell, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                        cell.name = source.name;
                        cell.AddComponent<FieldTerrainCell>();
                        LocalTileView tile = cell.GetComponent<LocalTileView>();
                        SerializedObject serialized = new SerializedObject(tile);
                        MeshFilter deck = (MeshFilter)serialized.FindProperty("deckPanel").objectReferenceValue;
                        deck.sharedMesh = AssetDatabase.LoadAssetAtPath<GameObject>(Source + "Prefabs/SM_FloorCube.prefab")
                            .GetComponentInChildren<MeshFilter>().sharedMesh;
                        ((Renderer)serialized.FindProperty("deckRenderer").objectReferenceValue).sharedMaterial =
                            MaterialFor(AssetDatabase.LoadAssetAtPath<Material>(Source + "Materials/Instances/M_Concrete_02.mat"));
                        string modelName = source.Kind == TerrainKind.Wall
                            ? "Wall joined " + Connections(rules, configuration.Fields[0].CellOf(source))
                            : "Low obstacle";
                        GameObject model = Model(modelName);
                        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.scene);
                        instance.transform.SetParent(cell.transform, false);
                        LocalPlaytestBuilder.Wire(tile, ("terrainPrefab", model), ("terrainObject", instance),
                            ("terrain", (int)source.Kind));
                    }

                    cell.transform.SetParent(map.transform, false);
                    cell.transform.localPosition = source.transform.localPosition;
                    cell.GetComponent<FieldTerrainCell>().Kind = source.Kind;
                }
            });
            FieldDefinition field = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.CyberpunkFieldPath);
            if (field == null)
            {
                field = Object.Instantiate(configuration.Fields[0]);
                AssetDatabase.CreateAsset(field, GameDefinitions.CyberpunkFieldPath);
            }

            field.DisplayName = "Cyberpunk Depot";
            field.TerrainMap = Model("Depot terrain").GetComponentInChildren<Tilemap>();
            field.Ground = new Color(0.25f, 0.28f, 0.31f);
            field.Alternate = new Color(0.26f, 0.29f, 0.32f);
            field.Appearance = new FieldAppearance
            {
                Deck = AssetDatabase.LoadAssetAtPath<GameObject>(Source + "Prefabs/SM_FloorCube.prefab")
                    .GetComponentInChildren<MeshFilter>().sharedMesh,
                DeckMaterial = MaterialFor(AssetDatabase.LoadAssetAtPath<Material>(Source + "Materials/Instances/M_Concrete_02.mat")),
                Wall = Model("Wall"),
                LowObstacle = Model("Low obstacle"),
                Backdrop = Model("Depot perimeter"),
                UsePaintedModels = true,
                BaseModel = Model("Command core"),
                Item = Model("Craft module"),
                PortalEntrance = Model("Portal entrance"),
                PortalExit = Model("Portal exit"),
                Beacon = Model("Vision relay"),
                PortalEntranceEffect = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Effects/Portal entrance planar.prefab"),
                PortalExitEffect = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Effects/Portal exit planar.prefab")
            };
            if (!configuration.Fields.Contains(field))
            {
                configuration.Fields = configuration.Fields.Concat(new[] { field }).ToArray();
            }

            EditorUtility.SetDirty(field);
            EditorUtility.SetDirty(configuration);
            AssetDatabase.SaveAssets();
            UpdateLobby(configuration);
        }

        private static void UpdateLobby(BattleConfiguration configuration)
        {
            string path = GameDefinitions.AssetRoot + "Prefabs/LocalLobby.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                LocalBattleSetupView view = root.GetComponentInChildren<LocalBattleSetupView>(true);
                SerializedObject serialized = new SerializedObject(view);
                SerializedProperty buttons = serialized.FindProperty("fieldButtons");
                List<Button> fields = Enumerable.Range(0, buttons.arraySize)
                    .Select(i => (Button)buttons.GetArrayElementAtIndex(i).objectReferenceValue).ToList();
                while (fields.Count < configuration.Fields.Length)
                {
                    GameObject copy = Object.Instantiate(fields[0].gameObject, fields[0].transform.parent, false);
                    copy.name = "Battlefield " + (fields.Count + 1);
                    fields.Add(copy.GetComponent<Button>());
                }

                for (int i = 0; i < fields.Count; i++)
                {
                    RectTransform rect = fields[i].GetComponent<RectTransform>();
                    rect.anchorMin = new Vector2(0.23f + i * 0.72f / fields.Count, 0.63f);
                    rect.anchorMax = new Vector2(0.23f + (i + 1) * 0.72f / fields.Count - 0.01f, 0.71f);
                    fields[i].GetComponentInChildren<TMP_Text>().text = configuration.Fields[i].DisplayName;
                }

                LocalPlaytestBuilder.Wire(view, ("fieldButtons", fields.ToArray()),
                    ("fieldLabels", fields.Select(button => button.GetComponentInChildren<TMP_Text>()).ToArray()));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject Model(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Models/" + name + ".prefab");
        }

        private static void Prefab(string name, Action<GameObject> build, string folder = "Models")
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            GameObject root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, scene);
            try
            {
                build(root);
                PrefabUtility.SaveAsPrefabAsset(root, Root + folder + "/" + name + ".prefab");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static GameObject Part(Transform parent, string name, Vector3 center, Vector3 size, float yaw = 0)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(Source + "Prefabs/" + name + ".prefab");
            if (source == null)
            {
                throw new InvalidOperationException("Missing Cyberpunk model: " + name);
            }

            GameObject holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent.gameObject.scene);
            model.transform.SetParent(holder.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                renderer.sharedMaterials = renderer.sharedMaterials.Select(MaterialFor).ToArray();
            }

            Vector3 scale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            model.transform.localPosition = -Vector3.Scale(bounds.center - holder.transform.position, scale);
            model.transform.localScale = scale;
            holder.transform.localPosition = center;
            holder.transform.localEulerAngles = Vector3.up * yaw;
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            foreach (MonoBehaviour behavior in model.GetComponentsInChildren<MonoBehaviour>(true))
            {
                behavior.enabled = false;
            }

            return holder;
        }

        private static Material MaterialFor(Material source)
        {
            if (materials.TryGetValue(source, out Material cached))
            {
                return cached;
            }

            string original = AssetDatabase.GetAssetPath(source);
            string relative = original.Substring(Source.Length);
            Material urp = AssetDatabase.LoadAssetAtPath<Material>(Root + "URPSource/" + relative);
            if (urp == null)
            {
                throw new InvalidOperationException("Missing extracted URP material: " + relative);
            }

            string path = Root + "Materials/" + AssetDatabase.AssetPathToGUID(original) + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("TurnZero/Readable Object"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.name = source.name + " Cyberpunk";
            Texture albedo = urp.HasProperty("_BaseMap") ? urp.GetTexture("_BaseMap") : null;
            Texture normal = urp.HasProperty("_NormalMap") ? urp.GetTexture("_NormalMap") :
                urp.HasProperty("_BumpMap") ? urp.GetTexture("_BumpMap") : null;
            Texture emission = urp.HasProperty("_EmissiveMap") ? urp.GetTexture("_EmissiveMap") :
                urp.HasProperty("_EmissionMap") ? urp.GetTexture("_EmissionMap") : null;

            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_BumpMap", normal);
            material.SetTexture("_EmissionMap", emission);
            material.SetColor("_BaseColor", urp.HasProperty("_BaseColor") ? urp.GetColor("_BaseColor") : Color.white);
            if (relative.Contains("WinGlass"))
            {
                material.SetColor("_BaseColor", new Color(0.22f, 0.33f, 0.37f));
            }

            material.SetColor("_EmissionColor", emission != null ? Color.white * 0.18f :
                relative.Contains("Emissive") ? new Color(0.3f, 0.21f, 0.09f) : Color.black);
            material.SetFloat("_Metallic", relative.Contains("Steel") || relative.Contains("Metal") ? 0.3f : 0.05f);
            material.SetFloat("_Smoothness", 0.22f);
            material.SetFloat("_RimStrength", 0.06f);
            material.SetFloat("_Cull", 0);
            material.enableInstancing = true;
            if (normal != null)
            {
                material.EnableKeyword("_NORMALMAP");
            }

            if (emission != null || relative.Contains("Emissive"))
            {
                material.EnableKeyword("_EMISSION");
            }

            materials.Add(source, material);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static int Connections(GameRules rules, GridCell cell)
        {
            GridCell[] neighbors =
            {
                new GridCell(cell.X, cell.Y + 1),
                new GridCell(cell.X + 1, cell.Y),
                new GridCell(cell.X, cell.Y - 1),
                new GridCell(cell.X - 1, cell.Y)
            };
            int mask = 0;
            for (int side = 0; side < neighbors.Length; side++)
            {
                if (rules.Contains(neighbors[side]) && rules.TerrainAt(neighbors[side]) == TerrainKind.Wall)
                {
                    mask |= 1 << side;
                }
            }

            return mask;
        }

        private static void BuildObstacle(string name, bool wall, int connections)
        {
            Prefab(name, root =>
            {
                if (!wall)
                {
                    Part(root.transform, "SM_FloorCube", new Vector3(0, 0.08f, 0), new Vector3(2.85f, 0.16f, 1.25f));
                    Part(root.transform, "SM_Roof_Wall_600", new Vector3(0, 0.43f, 0), new Vector3(0.55f, 0.7f, 2.8f), 90);
                    foreach (int end in new[] { -1, 1 })
                    {
                        Part(root.transform, "SM_Building_Column_C", new Vector3(end * 1.22f, 0.45f, 0), new Vector3(0.16f, 0.78f, 0.7f));
                    }

                    return;
                }

                Part(root.transform, "SM_FloorCube", new Vector3(0, 0.12f, 0), new Vector3(3, 0.24f, 3));
                GameObject roof = Part(root.transform, "SM_FloorCube", new Vector3(0, 2.04f, 0), new Vector3(3, 0.18f, 3));
                string path = Root + "Materials/Depot roof.mat";
                Material roofMaterial = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (roofMaterial == null)
                {
                    roofMaterial = new Material(MaterialFor(AssetDatabase.LoadAssetAtPath<Material>(Source + "Materials/Instances/M_Concrete_02.mat")));
                    AssetDatabase.CreateAsset(roofMaterial, path);
                }

                roofMaterial.color = new Color(0.32f, 0.43f, 0.47f);
                EditorUtility.SetDirty(roofMaterial);
                foreach (Renderer renderer in roof.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sharedMaterial = roofMaterial;
                }

                for (int side = 0; side < 4; side++)
                {
                    if ((connections & (1 << side)) != 0)
                    {
                        continue;
                    }

                    Quaternion rotation = Quaternion.Euler(0, side * 90, 0);
                    Vector3 outward = rotation * Vector3.forward;
                    GameObject facade = Part(root.transform, side % 2 == 0 ? "SM_Building_Wall_C" : "SM_Building_Wall_G",
                        outward * 1.39f + Vector3.up * 1.05f, new Vector3(2.98f, 1.9f, 0.2f), side * 90);
                    facade.name = "Facade " + side;
                    Part(root.transform, "SM_Roof_Wall_600", outward * 1.43f + Vector3.up * 2.17f,
                        new Vector3(0.12f, 0.22f, 3), side * 90 + 90);
                    foreach (int end in new[] { -1, 1 })
                    {
                        Part(root.transform, "SM_Building_Column_C",
                            rotation * new Vector3(end * 1.4f, 1.03f, 1.4f), new Vector3(0.18f, 2.06f, 0.18f));
                    }
                }
            });
        }

        private static void BuildBase()
        {
            Prefab("Command core", root =>
            {
                Part(root.transform, "SM_Magnet_A", new Vector3(0, 0.2f, 0), new Vector3(2.7f, 0.4f, 2.7f));
                DeviceSignal(root.transform, "Team marker", PrimitiveType.Cylinder,
                    new Vector3(0, 0.87f, 0), new Vector3(0.95f, 0.5f, 0.95f));
                Part(root.transform, "SM_Magnet_A", new Vector3(0, 1.4f, 0), new Vector3(1.7f, 0.22f, 1.7f));
                DeviceSignal(root.transform, "Team marker", PrimitiveType.Cylinder,
                    new Vector3(0, 1.535f, 0), new Vector3(0.65f, 0.02f, 0.65f));
                for (int side = 0; side < 4; side++)
                {
                    Quaternion rotation = Quaternion.Euler(0, side * 90, 0);
                    Part(root.transform, "SM_Vent_Square_A", rotation * new Vector3(0, 0.87f, 0.63f), new Vector3(0.25f, 0.95f, 0.23f), side * 90);
                    DeviceSignal(root.transform, "Team marker", PrimitiveType.Cube,
                        rotation * new Vector3(0, 0.43f, 1.03f), new Vector3(0.38f, 0.055f, 0.12f), side * 90);
                }
            });
        }

        private static void DeviceSignal(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 size, float yaw = 0)
        {
            GameObject signal = WorldAssetAuthoring.Signal(parent, name, type, position, size, Color.white, Vector3.up * yaw);
            string path = Root + "Materials/Device signal.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("TurnZero/Readable Object"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = Color.white;
            material.SetFloat("_Metallic", 0.15f);
            material.SetFloat("_Smoothness", 0.55f);
            material.SetFloat("_RimStrength", 0.15f);
            material.enableInstancing = true;
            signal.GetComponent<Renderer>().sharedMaterial = material;
            EditorUtility.SetDirty(material);
        }

        private static void BuildPortalEffects(BattleConfiguration configuration)
        {
            foreach (bool entrance in new[] { true, false })
            {
                string name = entrance ? "Portal entrance planar" : "Portal exit planar";
                GameObject source = entrance ? configuration.Effects.PortalEntrance : configuration.Effects.PortalExit;
                Prefab(name, root =>
                {
                    GameObject effect = (GameObject)PrefabUtility.InstantiatePrefab(source, root.scene);
                    effect.transform.SetParent(root.transform, false);
                    effect.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    effect.transform.localScale = Vector3.one * 0.7f;
                    foreach (ParticleSystemRenderer renderer in effect.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    {
                        if (renderer.renderMode == ParticleSystemRenderMode.None)
                        {
                            renderer.gameObject.SetActive(false);
                        }
                        else if (renderer.name.StartsWith("FX_Portal") && !renderer.name.Contains("Dots"))
                        {
                            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                            ParticleSystem.MainModule main = renderer.GetComponent<ParticleSystem>().main;
                            main.startRotation3D = false;
                        }
                    }
                }, "Effects");
            }
        }

        private static void BuildMarker(string name, StructureKind? kind)
        {
            Prefab(name, root =>
            {
                GameObject ready = new GameObject("Ready effect");
                ready.transform.SetParent(root.transform, false);
                float height;
                if (kind == null)
                {
                    GameObject tray = Part(root.transform, "SM_FloorCube", new Vector3(0, 0.07f, 0), new Vector3(1.05f, 0.14f, 0.72f));
                    foreach (Renderer renderer in tray.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.sharedMaterial = MaterialFor(AssetDatabase.LoadAssetAtPath<Material>(Source + "Materials/Instances/M_Steel_03.mat"));
                    }

                    for (int cell = -1; cell <= 1; cell++)
                    {
                        float x = cell * 0.3f;
                        Part(root.transform, "SM_Magnet_A", new Vector3(x, 0.19f, 0), new Vector3(0.29f, 0.12f, 0.29f));
                        DeviceSignal(ready.transform, "Signal resource cell", PrimitiveType.Cylinder,
                            new Vector3(x, 0.44f, 0), new Vector3(0.21f, 0.22f, 0.21f));
                        Part(root.transform, "SM_Magnet_A", new Vector3(x, 0.7f, 0), new Vector3(0.29f, 0.12f, 0.29f));
                    }

                    height = 1.05f;
                }
                else if (kind == StructureKind.Beacon)
                {
                    Part(root.transform, "SM_FloorCube", new Vector3(0, 0.09f, 0), new Vector3(0.9f, 0.18f, 0.9f));
                    Part(root.transform, "SM_Lamp_Low", new Vector3(0, 0.97f, 0), new Vector3(0.66f, 1.65f, 0.66f));
                    WorldAssetAuthoring.Signal(ready.transform, "Signal lens", PrimitiveType.Sphere,
                        new Vector3(0, 1.72f, 0), new Vector3(0.53f, 0.24f, 0.53f), Color.white);
                    height = 2.25f;
                }
                else
                {
                    bool entrance = kind == StructureKind.PortalEntrance;
                    Part(root.transform, "SM_Magnet_A", new Vector3(0, 0.12f, 0), new Vector3(2.4f, 0.24f, 2.4f));
                    DeviceSignal(ready.transform, "Signal aperture", PrimitiveType.Cylinder,
                        new Vector3(0, 0.24f, 0), new Vector3(1.15f, 0.018f, 1.15f));
                    for (int side = 0; side < 4; side++)
                    {
                        Quaternion rotation = Quaternion.Euler(0, side * 90, 0);
                        Vector3 point = rotation * new Vector3(0, 0.29f, 0.9f);
                        for (int arm = -1; arm <= 1; arm += 2)
                        {
                            Vector3 offset = rotation * new Vector3(arm * 0.075f, 0, entrance ? 0.075f : -0.075f);
                            DeviceSignal(ready.transform, entrance ? "Signal IN chevron" : "Signal OUT chevron", PrimitiveType.Cube,
                                point + offset, new Vector3(0.06f, 0.035f, 0.24f), side * 90 + (entrance ? -arm : arm) * 45);
                        }
                    }

                    height = 0.95f;
                }

                GameObject caption = new GameObject("Label", typeof(TextMeshPro));
                caption.transform.SetParent(root.transform, false);
                caption.transform.localPosition = Vector3.up * height;
                TMP_Text label = caption.GetComponent<TMP_Text>();
                label.font = TMP_Settings.defaultFontAsset;
                label.fontSize = 1.8f;
                label.alignment = TextAlignmentOptions.Center;
                label.rectTransform.sizeDelta = new Vector2(2.6f, 0.75f);
                label.raycastTarget = false;
                Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                LocalWorldMarkerView view = root.AddComponent<LocalWorldMarkerView>();
                LocalPlaytestBuilder.Wire(view, ("label", label), ("readyEffect", ready),
                    ("shells", renderers.Where(r => r.name != "Label" && !r.name.StartsWith("Signal")).ToArray()),
                    ("signals", renderers.Where(r => r.name.StartsWith("Signal")).ToArray()));
            });
        }

        private static void BuildBackdrop()
        {
            Prefab("Depot perimeter", root =>
            {
                foreach (int side in new[] { -1, 1 })
                {
                    foreach (int row in new[] { -36, -12, 12, 36 })
                    {
                        Part(root.transform, "SM_MERGED_BP_Building9", new Vector3(side * 39, 6.5f, row), new Vector3(10, 13, 17), side * 90);
                    }

                    foreach (int end in new[] { -1, 1 })
                    {
                        Part(root.transform, "SM_House_Shop_A_Front", new Vector3(side * 22, 3, end * 51), new Vector3(12, 6, 6), end > 0 ? 180 : 0);
                    }

                    Part(root.transform, "SM_Plate_01", new Vector3(side * 34, -0.12f, 0), new Vector3(8, 0.18f, 96));
                }
            });
        }
    }
}
