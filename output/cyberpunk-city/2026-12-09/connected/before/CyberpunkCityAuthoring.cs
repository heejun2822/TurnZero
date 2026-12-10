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
            AssetDatabase.Refresh();
            materials.Clear();
            BuildObstacle("Wall", true);
            BuildObstacle("Low obstacle", false);
            BuildBase();
            BuildMarker("Craft module", null);
            BuildMarker("Portal entrance", StructureKind.PortalEntrance);
            BuildMarker("Portal exit", StructureKind.PortalExit);
            BuildMarker("Vision relay", StructureKind.Beacon);
            BuildBackdrop();

            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            Prefab("Depot terrain", root =>
            {
                Grid grid = root.AddComponent<Grid>();
                grid.cellSize = new Vector3(3, 3, 1);
                grid.cellSwizzle = GridLayout.CellSwizzle.XZY;
                GameObject map = new GameObject("Terrain", typeof(Tilemap));
                map.transform.SetParent(root.transform, false);
                foreach (FieldTerrainCell source in configuration.Fields[0].TerrainMap.GetComponentsInChildren<FieldTerrainCell>(true))
                {
                    GameObject cell = new GameObject(source.name, typeof(FieldTerrainCell));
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
                UsePaintedModels = false,
                BaseModel = Model("Command core"),
                Item = Model("Craft module"),
                PortalEntrance = Model("Portal entrance"),
                PortalExit = Model("Portal exit"),
                Beacon = Model("Vision relay")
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

        private static void Prefab(string name, Action<GameObject> build)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            GameObject root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, scene);
            try
            {
                build(root);
                PrefabUtility.SaveAsPrefabAsset(root, Root + "Models/" + name + ".prefab");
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

        private static void BuildObstacle(string name, bool wall)
        {
            Prefab(name, root =>
            {
                Part(root.transform, wall ? "SM_Cond_B" : "SM_Cond_A",
                    new Vector3(0, wall ? 1.05f : 0.35f, 0),
                    wall ? new Vector3(2.5f, 2.1f, 2.5f) : new Vector3(2.15f, 0.7f, 1.45f));
            });
        }

        private static void BuildBase()
        {
            Prefab("Command core", root =>
            {
                Part(root.transform, "SM_Plate_01", new Vector3(0, 0.09f, 0), new Vector3(2.6f, 0.18f, 2.6f));
                Part(root.transform, "SM_Cond_B", new Vector3(0, 1, 0), new Vector3(1.4f, 1.8f, 1.6f));
                foreach (int side in new[] { -1, 1 })
                {
                    Part(root.transform, "SM_Vent_Round_A", new Vector3(side * 0.96f, 1.05f, 0.2f), new Vector3(0.38f, 1.85f, 0.38f));
                }

                WorldAssetAuthoring.Signal(root.transform, "Team marker", PrimitiveType.Cube,
                    new Vector3(0, 1.98f, 0), new Vector3(1.3f, 0.12f, 1.45f), Color.white);
                root.transform.localScale = new Vector3(1, 0.7f, 1);
            });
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
                    Part(root.transform, "SM_Cond_A", new Vector3(0, 0.3f, 0), new Vector3(0.75f, 0.6f, 0.75f));
                    height = 1;
                }
                else if (kind == StructureKind.Beacon)
                {
                    Part(root.transform, "SM_Cond_A", new Vector3(0, 0.25f, 0), new Vector3(0.9f, 0.5f, 0.9f));
                    Part(root.transform, "SM_Vent_Round_A", new Vector3(0, 1.1f, 0), new Vector3(0.25f, 1.5f, 0.25f));
                    Part(root.transform, "SM_Lamp_A", new Vector3(0, 1.85f, 0), new Vector3(0.7f, 0.3f, 0.7f));
                    height = 2.3f;
                }
                else
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        Part(root.transform, "SM_Beam_Concrete_01", new Vector3(side * 0.9f, 1, 0), new Vector3(0.3f, 2, 0.5f));
                    }

                    Part(root.transform, "SM_Beam_Concrete_01", new Vector3(0, 2, 0), new Vector3(2.1f, 0.25f, 0.5f));
                    WorldAssetAuthoring.Signal(ready.transform, "Signal aperture", PrimitiveType.Quad,
                        new Vector3(0, 1, 0), new Vector3(1.5f, 1.7f, 1), new Color(1, 1, 1, 0.14f));
                    Material concrete = MaterialFor(AssetDatabase.LoadAssetAtPath<Material>(Source + "Materials/Instances/M_Concrete_03.mat"));
                    foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true).Where(r => !r.name.StartsWith("Signal")))
                    {
                        renderer.sharedMaterials = renderer.sharedMaterials.Select(material => concrete).ToArray();
                    }

                    root.transform.localRotation = Quaternion.Euler(0, kind == StructureKind.PortalExit ? 90 : 0, 0);
                    height = 2.5f;
                }

                WorldAssetAuthoring.Signal(ready.transform, "Signal status", PrimitiveType.Cube,
                    new Vector3(0, height - 0.35f, 0), new Vector3(0.55f, 0.08f, 0.35f), Color.white);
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
