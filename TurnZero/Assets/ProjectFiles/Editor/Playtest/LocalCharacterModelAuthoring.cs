using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TurnZero.Editor
{
    public static class LocalCharacterModelAuthoring
    {
        private const string Light = "Assets/External/Mech_Constructor_LtMed/Prefabs/";
        private const string Spider = "Assets/External/Mech_Constructor_Spiders/Prefabs/";
        private static readonly Color[] Colors =
        {
            new Color(0.15f, 0.4f, 0.95f), new Color(0.65f, 0.3f, 0.95f),
            new Color(1, 0.42f, 0.08f), new Color(0.25f, 0.85f, 0.35f), new Color(1, 0.75f, 0.15f)
        };

        [MenuItem("TurnZero/Local Playtest/Update mech characters and portraits")]
        public static void UpdateModels()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before updating mech assets.");
            }

            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            Apply(configuration);
            LocalBattleReadabilityAuthoring.Apply();
            LocalCharacterPortraitAuthoring.Apply(configuration);
        }

        internal static void Apply(BattleConfiguration configuration)
        {
            foreach (string folder in new[] { "Art/Animations/Mechs", "Art/Materials/Mechs", "Art/Models/Concepts" })
            {
                Directory.CreateDirectory(GameDefinitions.AssetRoot + folder);
            }

            AssetDatabase.Refresh();
            for (int slot = 0; slot < configuration.Characters.Length; slot++)
            {
                BuildCharacter(configuration.Characters[slot], slot);
            }

            BuildConcept();
            UpdateBattlePrefab(configuration);
            AssetDatabase.SaveAssets();
        }

        private static void BuildCharacter(CharacterDefinition character, int slot)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            GameObject root = new GameObject(character.Values.Name);
            SceneManager.MoveGameObjectToScene(root, scene);
            GameObject assembly = new GameObject("Assembly");
            assembly.transform.SetParent(root.transform, false);
            string[] legs = { Light + "Legs_Med", Light + "Legs_Lt", Spider + "Legs_Tracks_Lvl2", Spider + "Legs_Transformer_Med", Spider + "Legs_Spider_Lt" };
            string[] textureColors = { "White", "White", "Yellow", "White", "Yellow" };
            Color tint = slot == 0 ? new Color(0.3f, 0.65f, 1) : slot == 1 ? new Color(0.62f, 0.34f, 0.96f) :
                slot == 2 ? new Color(1, 0.58f, 0.22f) : slot == 3 ? new Color(0.35f, 1, 0.48f) : Color.white;

            try
            {
                GameObject chassis = Part(assembly.transform, legs[slot], textureColors[slot], tint);
                MechAnimationAuthoring.Configure(chassis.GetComponent<Animator>(), character.Values.Name + " Body", true, slot == 1);
                Transform top = Mount(chassis, "Mount_top");
                GameObject cockpit;
                switch (slot)
                {
                    case 0:
                        GameObject armor = Part(top, Light + "Shoulders_med_shield_upgrade", "White", tint);
                        cockpit = Part(Mount(armor, "Mount_cockpit"), Light + "Cockpit_tractor", "White", Color.white);
                        Weapon(Mount(armor, "Mount_Weapon_L"), Light + "Weapon_cannon_lvl3");
                        Weapon(Mount(armor, "Mount_Weapon_R"), Light + "Weapon_cannon_lvl4");
                        Part(Mount(cockpit, "Mount_backpack"), Light + "Backpack_container", "Blue", Color.white);
                        break;
                    case 1:
                        cockpit = Part(top, Light + "Cockpit_fox", "White", tint);
                        Weapon(Mount(cockpit, "Mount_Weapon_R"), Light + "Weapon_machinegun_lvl2");
                        Weapon(Mount(cockpit, "Mount_Weapon_L"), Light + "Weapon_laser_lvl1");
                        Part(Mount(cockpit, "Mount_backpack"), Light + "Backpack_jetpack_1x", "Black", Color.white);
                        break;
                    case 2:
                        GameObject shoulders = Part(top, Light + "Shoulders_lt_box", "Yellow", tint);
                        cockpit = Part(Mount(shoulders, "Mount_cockpit"), Light + "Cockpit_tractor", "Black", Color.white);
                        Weapon(Mount(shoulders, "Mount_Weapon_L"), Light + "Weapon_flamethrower_lvl4");
                        Weapon(Mount(shoulders, "Mount_Weapon_R"), Light + "Weapon_flamethrower_lvl4");
                        Part(Mount(cockpit, "Mount_backpack"), Light + "Backpack_ballons", "Yellow", tint);
                        break;
                    case 3:
                        cockpit = Part(top, Spider + "Cockpit_Gunbot", "White", tint);
                        Weapon(Mount(cockpit, "Mount_Weapon_L"), Spider + "Weapon_Shock_Rifle_lvl4");
                        Weapon(Mount(cockpit, "Mount_Weapon_R"), Spider + "Weapon_Shocker_lvl3");
                        Part(Mount(cockpit, "Mount_backpack"), Spider + "Backpack_Lt_Motor", "White", Color.white);
                        break;
                    default:
                        cockpit = Part(top, Light + "Cockpit_fox", "Yellow", Color.white);
                        Weapon(Mount(cockpit, "Mount_Weapon_R"), Spider + "Weapon_Sniper_lvl5");
                        Part(Mount(cockpit, "Mount_Weapon_L"), Spider + "Antenna_Long", "Yellow", Color.white);
                        Part(Mount(cockpit, "Mount_backpack"), Spider + "Backpack_Lt_Motor", "Black", Color.white);
                        break;
                }

                float[] heights = { 1.85f, 1.8f, 1.65f, 1.55f, 1.5f };
                Bounds bounds = Fit(assembly, heights[slot], 2.2f);
                AddTeamMarker(root, bounds.max.y);
                root.AddComponent<LocalActorAnimation>();
                if (slot == 2)
                {
                    root.AddComponent<LocalMechTracks>();
                }
                BoxCollider collider = root.AddComponent<BoxCollider>();
                collider.center = bounds.center;
                collider.size = bounds.size;
                character.Model = PrefabUtility.SaveAsPrefabAsset(root, GameDefinitions.AssetRoot + "Art/Models/" + character.Values.Name + ".prefab");
                character.Accent = Colors[slot];
                EditorUtility.SetDirty(character);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static GameObject Part(Transform parent, string path, string textureColor, Color tint)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".prefab");
            if (source == null)
            {
                throw new InvalidOperationException("Missing mech part: " + path);
            }

            GameObject part = (GameObject)PrefabUtility.InstantiatePrefab(source, parent.gameObject.scene);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = Vector3.zero;
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = Vector3.one;
            bool spider = path.StartsWith(Spider, StringComparison.Ordinal);
            foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    renderer.gameObject.SetActive(false);
                    continue;
                }

                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    bool tracks = materials[i] != null && materials[i].name.Contains("Tracks");
                    string name = parent.root.name + (spider ? " Spider " : " Light ") + textureColor + " " +
                        ColorUtility.ToHtmlStringRGB(tint) + (tracks ? " Tracks" : " Armor");
                    materials[i] = MechMaterialAuthoring.Create(name, spider, textureColor, tint, tracks);
                }

                renderer.sharedMaterials = materials;
            }

            foreach (Collider collider in part.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }

            foreach (MonoBehaviour behavior in part.GetComponentsInChildren<MonoBehaviour>(true))
            {
                behavior.enabled = false;
            }

            foreach (Animator animator in part.GetComponentsInChildren<Animator>(true))
            {
                animator.applyRootMotion = false;
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                if (animator.runtimeAnimatorController != null &&
                    !animator.runtimeAnimatorController.animationClips.Any(clip => clip.length > 0))
                {
                    animator.runtimeAnimatorController = null;
                    animator.enabled = false;
                }
            }

            return part;
        }

        private static Transform Mount(GameObject part, string name)
        {
            Transform mount = part.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => string.Equals(t.name, name, StringComparison.OrdinalIgnoreCase));
            return mount != null ? mount : throw new InvalidOperationException(part.name + " has no " + name);
        }

        private static void Weapon(Transform mount, string path)
        {
            GameObject weapon = Part(mount, path, "Black", Color.white);
            Animator animator = weapon.GetComponent<Animator>();
            bool animated = animator != null && animator.runtimeAnimatorController != null &&
                animator.runtimeAnimatorController.animationClips.Any(clip => clip.name.ToLowerInvariant().Contains("shoot"));
            if (!animated)
            {
                GameObject rig = new GameObject("Weapon rig");
                rig.transform.SetParent(mount, false);
                weapon.transform.SetParent(rig.transform, false);
                weapon.name = "Visual";
                if (animator != null)
                {
                    animator.enabled = false;
                    animator.runtimeAnimatorController = null;
                }

                animator = rig.AddComponent<Animator>();
            }

            MechAnimationAuthoring.Configure(animator, Path.GetFileName(path) + (animated ? " Fire" : " Recoil"), false);
        }

        private static Bounds Fit(GameObject assembly, float height, float width)
        {
            Renderer[] renderers = assembly.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            float scale = Mathf.Min(height / bounds.size.y, width / Mathf.Max(bounds.size.x, bounds.size.z));
            assembly.transform.localScale = Vector3.one * scale;
            assembly.transform.localPosition = Vector3.up * (-bounds.min.y * scale + 0.02f);
            return new Bounds(new Vector3(bounds.center.x * scale, bounds.extents.y * scale + 0.02f, bounds.center.z * scale), bounds.size * scale);
        }

        private static void AddTeamMarker(GameObject root, float height)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "Team marker";
            marker.transform.SetParent(root.transform, false);
            marker.transform.localPosition = new Vector3(0, height + 0.04f, 0);
            marker.transform.localScale = new Vector3(0.16f, 0.07f, 0.12f);
            UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
            Material beacon = MechMaterialAuthoring.Create("Team beacon", false, "White", Color.white);
            beacon.SetTexture("_BaseMap", null);
            beacon.SetTexture("_EmissionMap", null);
            beacon.DisableKeyword("_EMISSION");
            marker.GetComponent<Renderer>().sharedMaterial = beacon;
        }

        private static void BuildConcept()
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            GameObject root = new GameObject("Kestrel - concept only");
            SceneManager.MoveGameObjectToScene(root, scene);
            try
            {
                GameObject assembly = new GameObject("Assembly");
                assembly.transform.SetParent(root.transform, false);
                GameObject jet = Part(assembly.transform, Light + "Vehicles_Jets/Vehicles_Jet_Lvl3", "White", new Color(0.65f, 0.9f, 1));
                Part(Mount(jet, "Mount_Cockpit"), Light + "Cockpit_jet", "Black", Color.white);
                Weapon(Mount(jet, "Mount_Weapon_L"), Light + "Weapon_laser_lvl2");
                Weapon(Mount(jet, "Mount_Weapon_R"), Light + "Weapon_laser_lvl2");
                Fit(assembly, 1, 2.2f);
                assembly.transform.localPosition += Vector3.up * 0.35f;
                PrefabUtility.SaveAsPrefabAsset(root, GameDefinitions.AssetRoot + "Art/Models/Concepts/Kestrel.prefab");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void UpdateBattlePrefab(BattleConfiguration configuration)
        {
            string path = GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (LocalActorView actor in root.GetComponentsInChildren<LocalActorView>(true))
                {
                    if (actor.EntityId >= GameDefinitions.FirstBaseId)
                    {
                        continue;
                    }

                    Transform old = actor.transform.Find("Model");
                    if (old != null)
                    {
                        UnityEngine.Object.DestroyImmediate(old.gameObject);
                    }

                    GameObject prefab = configuration.Characters[(actor.EntityId - 1) % GameDefinitions.CharactersPerTeam].Model;
                    GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, actor.transform);
                    model.name = "Model";
                    LocalPlaytestBuilder.Wire(actor, ("modelRoot", model), ("modelPrefab", prefab),
                        ("modelParts", model.GetComponentsInChildren<Renderer>(true)),
                        ("teamParts", model.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "Team marker").ToArray()));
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
