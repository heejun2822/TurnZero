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

        public static void RefreshMaterials()
        {
            materials.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Source + "Materials" }))
            {
                if (File.Exists(Root + "Materials/" + guid + ".mat"))
                {
                    MaterialFor(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)));
                }
            }
        }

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
            FieldDefinition sourceField = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.AssetRoot + "Data/Fields/Field-01.asset");
            GameRules rules = configuration.CreateRules(Array.IndexOf(configuration.Fields, sourceField));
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
                foreach (FieldTerrainCell source in sourceField.TerrainMap.GetComponentsInChildren<FieldTerrainCell>(true))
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
                            ? "Wall joined " + Connections(rules, sourceField.CellOf(source))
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
                field = Object.Instantiate(sourceField);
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
            EditorUtility.SetDirty(field);
            AssetDatabase.SaveAssets();
            UseAsDefault();
        }

        [MenuItem("TurnZero/Local Playtest/Use Cyberpunk as default field")]
        public static void UseAsDefault()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before changing the default field.");
            }

            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            FieldDefinition field = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.CyberpunkFieldPath);
            if (field == null)
            {
                throw new InvalidOperationException("Create the Cyberpunk comparison field first.");
            }

            configuration.Fields = new[] { field }.Concat(configuration.Fields.Where(preset => preset != field)).ToArray();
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
                LocalMechUiAuthoring.ApplyLobby(root);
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
            Texture arm = urp.HasProperty("_ARM") ? urp.GetTexture("_ARM") : null;

            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_BumpMap", normal);
            material.SetTexture("_EmissionMap", emission);
            material.SetTexture("_ArmMap", arm);
            Color tint = urp.HasProperty("_BaseColor") ? urp.GetColor("_BaseColor") :
                urp.HasProperty("_Tint") ? urp.GetColor("_Tint") : Color.white;
            tint.a = 1;
            material.SetColor("_BaseColor", tint);
            if (relative.Contains("WinGlass"))
            {
                material.SetColor("_BaseColor", new Color(0.22f, 0.33f, 0.37f));
            }

            material.SetColor("_EmissionColor", emission != null ? Color.white * 0.6f :
                relative.Contains("Emissive") ? new Color(0.3f, 0.21f, 0.09f) : Color.black);
            material.SetFloat("_Metallic", relative.Contains("Steel") || relative.Contains("Metal") ? 0.7f : 0.05f);
            material.SetFloat("_Smoothness", relative.Contains("Steel") || relative.Contains("Metal") ? 0.55f : 0.25f);
            bool concrete = relative.Contains("Concrete") || relative.Contains("Asphalt");
            float roughness = urp.HasProperty("_Roughness") ? urp.GetFloat("_Roughness") : 1;
            material.SetFloat("_Roughness", concrete ? Mathf.Max(1.4f, roughness) : roughness);
            material.SetFloat("_BumpScale", concrete ? 0.45f : 1);
            material.SetFloat("_RimStrength", 0.08f);
            if (arm != null)
            {
                material.EnableKeyword("_ARM_MAP");
            }
            else
            {
                material.DisableKeyword("_ARM_MAP");
            }
            material.SetFloat("_Cull", 0);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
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
                SteelPart(root.transform, "SM_Roof_Square_Cap", new Vector3(0, 0.15f, 0), new Vector3(2.95f, 0.3f, 2.95f));
                SteelPart(root.transform, "SM_Block_Rest_03", new Vector3(0, 0.95f, 0), new Vector3(1.4f, 1.6f, 1.4f));
                SteelPart(root.transform, "SM_Roof_Square_Cap", new Vector3(0, 1.82f, 0), new Vector3(1.75f, 0.2f, 1.75f));
                DeviceSignal(root.transform, "Team marker", PrimitiveType.Cube,
                    new Vector3(0, 2.4f, 0), new Vector3(0.55f, 1, 0.55f));
                DeviceSignal(root.transform, "Team marker", PrimitiveType.Cube,
                    new Vector3(0, 1.2f, -0.71f), new Vector3(0.85f, 0.4f, 0.035f));
                SteelPart(root.transform, "SM_Roof_Square_Cap", new Vector3(0, 2.98f, 0), new Vector3(1.15f, 0.16f, 1.15f));
                DeviceSignal(root.transform, "Team marker", PrimitiveType.Cube,
                    new Vector3(0, 3.1f, 0), new Vector3(0.9f, 0.05f, 0.9f));
                foreach (int x in new[] { -1, 1 })
                {
                    foreach (int z in new[] { -1, 1 })
                    {
                        SteelPart(root.transform, "SM_Building_Column_C", new Vector3(x * 0.41f, 2.4f, z * 0.41f), new Vector3(0.1f, 1.15f, 0.1f));
                    }
                }

                for (int side = 0; side < 4; side++)
                {
                    Quaternion rotation = Quaternion.Euler(0, side * 90, 0);
                    SteelPart(root.transform, "SM_Vent_Square_C", rotation * new Vector3(0, 0.82f, 1), new Vector3(0.6f, 1.15f, 0.62f), side * 90);
                    DeviceSignal(root.transform, "Team marker", PrimitiveType.Cube,
                        rotation * new Vector3(0, 0.36f, 1.16f), new Vector3(0.4f, 0.08f, 0.1f), side * 90);
                }
            });
        }

        private static GameObject SteelPart(Transform parent, string name, Vector3 center, Vector3 size, float yaw = 0)
        {
            GameObject part = Part(parent, name, center, size, yaw);
            Material steel = MaterialFor(AssetDatabase.LoadAssetAtPath<Material>(Source + "Materials/Instances/M_Steel_03.mat"));
            foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(material => steel).ToArray();
            }

            return part;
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
                    SteelPart(root.transform, "SM_Roof_Square_Cap", new Vector3(0, 0.05f, 0), new Vector3(1.5f, 0.1f, 1.05f));
                    GameObject body = SteelPart(root.transform, "SM_Block_Rest_03", new Vector3(0, 0.36f, 0), new Vector3(1.35f, 0.6f, 0.9f));
                    body.name = "Supply body";
                    GameObject lid = SteelPart(root.transform, "SM_DumpsterCap", new Vector3(0, 0.72f, 0), new Vector3(1.45f, 0.18f, 1));
                    lid.name = "Supply lid";
                    foreach (int side in new[] { -1, 1 })
                    {
                        SteelPart(root.transform, "SM_Building_Sup_E", new Vector3(0, 0.82f, side * 0.26f), new Vector3(1.4f, 0.07f, 0.09f));
                        SteelPart(root.transform, "SM_Building_Column_C", new Vector3(side * 0.23f, 0.94f, 0), new Vector3(0.07f, 0.15f, 0.07f));
                        DeviceSignal(ready.transform, "Signal supply stripe", PrimitiveType.Cube,
                            new Vector3(side * 0.46f, 0.41f, -0.46f), new Vector3(0.07f, 0.43f, 0.025f));
                        foreach (int end in new[] { -1, 1 })
                        {
                            SteelPart(root.transform, "SM_Building_Column_C", new Vector3(side * 0.62f, 0.4f, end * 0.4f), new Vector3(0.09f, 0.7f, 0.09f));
                        }
                    }

                    SteelPart(root.transform, "SM_Building_Sup_E", new Vector3(0, 1.03f, 0), new Vector3(0.53f, 0.07f, 0.07f));
                    DeviceSignal(ready.transform, "Signal supply latch", PrimitiveType.Cube,
                        new Vector3(0, 0.45f, -0.47f), new Vector3(0.24f, 0.22f, 0.045f));
                    height = 1.35f;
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
                                point + offset, new Vector3(0.06f, 0.035f, 0.24f), side * 90 + (entrance ? arm : -arm) * 45);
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
