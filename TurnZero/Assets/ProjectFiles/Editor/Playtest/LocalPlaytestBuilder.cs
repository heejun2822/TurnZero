using System.Collections.Generic;
using System.Linq;
using System;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEditor;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using UnityEngine;

namespace TurnZero.Editor
{
    internal sealed class LocalPlaytestBuilder
    {
        private readonly Color cyan = new Color(0.15f, 0.82f, 0.75f);
        private readonly Color amber = new Color(0.96f, 0.7f, 0.32f);
        private BattleConfiguration configuration;
        private GameRules rules;
        private GameObject root;
        private BattleSession session;
        private TMP_FontAsset font;

        internal void Build()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            configuration = LocalGameContent.Create();
            LocalFieldIndicatorAuthoring.CreateAssets(configuration);
            LocalCharacterModelAuthoring.Apply(configuration);
            LocalCharacterPortraitAuthoring.Apply(configuration);
            LocalWorldPropAuthoring.Apply(configuration);
            LocalBattleEffectAuthoring.Apply(configuration);
            rules = configuration.CreateRules();

            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/External/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.6f, 0.67f, 0.75f);

            root = new GameObject("Local Battle");
            session = root.AddComponent<BattleSession>();

            LocalBattleWorld world = BuildWorld();
            GameObject cameraObject = new GameObject("Battle Camera", typeof(Camera), typeof(AudioListener), typeof(LocalBattleCamera));

            cameraObject.transform.SetParent(root.transform, false);

            Camera camera = cameraObject.GetComponent<Camera>();

            camera.tag = "MainCamera";
            camera.fieldOfView = 36;
            camera.nearClipPlane = 0.1f;

            camera.backgroundColor = new Color(0.015f, 0.025f, 0.04f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.farClipPlane = 200;

            camera.transform.rotation = Quaternion.Euler(configuration.CameraPitch, 0, 0);
            camera.transform.position = -camera.transform.forward * 48;

            LocalBattleCamera rig = cameraObject.GetComponent<LocalBattleCamera>();

            LocalBattleCameraAuthoring.Configure(rig);

            LocalBattleHud hud = new LocalHudBuilder(root, configuration, rules, font).Build();

            GameObject inputObject = new GameObject("Battle Input", typeof(BattleInput), typeof(EventSystem), typeof(InputSystemUIInputModule));

            inputObject.transform.SetParent(root.transform, false);

            InputSystemUIInputModule module = inputObject.GetComponent<InputSystemUIInputModule>();

            module.AssignDefaultActions();
            module.submit = null;
            module.cancel = null;
            module.move = null;

            GameObject audioObject = new GameObject("Battle Audio", typeof(BattleAudio));

            audioObject.transform.SetParent(root.transform, false);

            LocalBattleAudioAuthoring.Configure(root);

            GameObject sunObject = new GameObject("Soft Key Light", typeof(Light));

            sunObject.transform.SetParent(root.transform, false);

            sunObject.transform.rotation = Quaternion.Euler(48, -34, 0);
            Light light = sunObject.GetComponent<Light>();

            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;

            BattleBootstrap bootstrap = root.AddComponent<BattleBootstrap>();
            BattleConfiguration storedConfiguration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.AssetRoot + "Data/LocalBattleConfiguration.asset");

            Wire(
                bootstrap,
                ("configuration", storedConfiguration),
                ("session", session),
                ("world", world),
                ("hud", hud),
                ("cameraRig", rig),
                ("input", inputObject.GetComponent<BattleInput>()),
                ("audioPlayer", audioObject.GetComponent<BattleAudio>()));

            Canvas.ForceUpdateCanvases();
            AssetDatabase.SaveAssets();

            LocalLocalizationAuthoring.Apply(root);
            LocalMechUiAuthoring.ApplyBattle(root.GetComponentInChildren<LocalBattleHud>(true));
            LocalBattleAudioAuthoring.Configure(root);
            PrefabUtility.SaveAsPrefabAssetAndConnect(
                root,
                GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab",
                InteractionMode.AutomatedAction);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), GameDefinitions.LocalBattleScenePath);

            LocalSceneAuthoring.BuildLobby(configuration);
            LocalBattleReadabilityAuthoring.Apply();
            AssetDatabase.SaveAssets();
        }

        private LocalBattleWorld BuildWorld()
        {
            GameObject worldObject = new GameObject("World", typeof(LocalBattleWorld));

            worldObject.transform.SetParent(root.transform, false);

            GameObject board = new GameObject($"Field / {rules.Width} x {rules.Height}", typeof(LocalFieldMap));

            board.transform.SetParent(worldObject.transform, false);

            string tilePath = GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab";
            GameObject tilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(tilePath);

            if (tilePrefab == null)
            {
                tilePrefab = CreateTilePrefab(tilePath, configuration.Fields[0].TileSpacing);
            }

            LocalFieldMap map = LocalFieldMapBuilder.Build(board, tilePrefab, configuration.Fields[0], rules);

            foreach (int row in new[] { rules.HomeHeight, rules.HomeHeight + rules.NeutralHeight })
            {
                GameObject boundary = Shape(
                    "Field boundary",
                    board.transform,
                    PrimitiveType.Cube,
                    new Vector3(0, 0.01f, (row - rules.Height * 0.5f) * configuration.Fields[0].TileSpacing),
                    new Vector3(rules.Width * configuration.Fields[0].TileSpacing, 0.025f, 0.045f),
                    amber,
                    false);
                LocalBattleReadabilityAuthoring.ConfigureBoundary(boundary);
            }

            GameObject actorRoot = new GameObject("Characters and bases");

            actorRoot.transform.SetParent(worldObject.transform, false);

            List<LocalActorView> actors = new List<LocalActorView>();
            List<LocalActorView> ghosts = new List<LocalActorView>();

            for (int owner = 0; owner < GameDefinitions.PlayerCount; owner++)
            {
                for (int slot = 0; slot < GameDefinitions.CharactersPerTeam; slot++)
                {
                    actors.Add(Actor(
                        actorRoot.transform,
                        owner * GameDefinitions.CharactersPerTeam + slot + 1,
                        configuration.Characters[slot].Model,
                        false));
                    ghosts.Add(Actor(
                        actorRoot.transform,
                        owner * GameDefinitions.CharactersPerTeam + slot + 1,
                        configuration.Characters[slot].Model,
                        true));
                }

                actors.Add(Actor(actorRoot.transform, GameDefinitions.FirstBaseId + owner, configuration.BaseModel, false));
            }

            GameObject dynamic = new GameObject("Items, structures and effects");

            dynamic.transform.SetParent(worldObject.transform, false);

            GameObject path = new GameObject("Planned path", typeof(LineRenderer));

            path.transform.SetParent(worldObject.transform, false);

            LineRenderer lineRenderer = path.GetComponent<LineRenderer>();

            lineRenderer.sharedMaterial = configuration.FieldIndicators;
            lineRenderer.widthCurve = AnimationCurve.Constant(0, 1, 1);
            lineRenderer.widthMultiplier = 0.84f;
            LocalFieldIndicatorStyle.Track(lineRenderer, 3, 3);
            lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
            lineRenderer.receiveShadows = false;
            path.SetActive(false);

            LocalBattleWorld world = worldObject.GetComponent<LocalBattleWorld>();

            WireWorldViews(
                world,
                ("map", map),
                ("actors", actors.ToArray()),
                ("ghosts", ghosts.ToArray()),
                ("pathLine", lineRenderer),
                ("dynamicRoot", dynamic.transform),
                ("itemPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.ItemPrefabPath)),
                ("structurePrefab", AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.PortalEntrancePrefabPath)),
                ("portalExitPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.PortalExitPrefabPath)),
                ("beaconPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.BeaconPrefabPath)),
                ("impactPrefab", MarkerPrefab(
                    "Impact",
                    PrimitiveType.Cylinder,
                    new Vector3(0.62f, 0.025f, 0.62f),
                    new Color(1, 0.42f, 0.16f),
                    false)));

            return world;
        }

        internal static void UpdateActorOverlays(LocalActorView actor)
        {
            AttachHealthBar(actor);

            if (actor.EntityId >= GameDefinitions.FirstBaseId)
            {
                return;
            }

            TMP_Text label = actor.transform.Find("Unit label").GetComponent<TMP_Text>();
            bool ghost = new SerializedObject(actor).FindProperty("ghostModel").boolValue;
            label.transform.localPosition = Vector3.up * (ghost ? 2.65f : 3.15f);
            label.fontSize = ghost ? 4.4f : 3.6f;
            label.rectTransform.sizeDelta = new Vector2(5.6f, 1.5f);
            label.gameObject.SetActive(ghost);
        }

        internal static void AttachHealthBar(LocalActorView actor)
        {
            Transform existing = actor.transform.Find("World HP");
            GameObject root = existing == null
                ? new GameObject("World HP", typeof(RectTransform), typeof(Canvas), typeof(Image), typeof(LocalActorHealthView))
                : existing.gameObject;
            root.transform.SetParent(actor.transform, false);
            root.transform.localPosition = Vector3.up * 2.05f;
            root.transform.localScale = Vector3.one * 0.01f;
            RectTransform trackRect = root.GetComponent<RectTransform>();
            trackRect.sizeDelta = new Vector2(216, 44);
            // Centre the bar together with its 44px badge and 4px gap.
            trackRect.pivot = new Vector2(84f / 216, 0.5f);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 5;
            Image track = root.GetComponent<Image>();
            track.color = new Color(0.025f, 0.045f, 0.06f, 0.95f);
            track.raycastTarget = false;
            Transform existingFill = root.transform.Find("HP fill");
            GameObject fillObject = existingFill == null
                ? new GameObject("HP fill", typeof(RectTransform), typeof(Image))
                : existingFill.gameObject;
            fillObject.transform.SetParent(root.transform, false);
            Image fill = fillObject.GetComponent<Image>();
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(0, 2);
            fill.rectTransform.offsetMax = new Vector2(0, -2);
            fill.raycastTarget = false;
            fill.color = new Color(0.1f, 0.83f, 0.83f);

            Transform existingTicks = root.transform.Find("HP ticks");
            GameObject ticksObject = existingTicks == null
                ? new GameObject("HP ticks", typeof(RectTransform), typeof(LocalHealthBarTicks))
                : existingTicks.gameObject;
            ticksObject.transform.SetParent(root.transform, false);
            ticksObject.transform.SetAsLastSibling();
            if (ticksObject.GetComponent<CanvasRenderer>() == null)
            {
                ticksObject.AddComponent<CanvasRenderer>();
            }

            LocalHealthBarTicks ticks = ticksObject.GetComponent<LocalHealthBarTicks>();
            ticks.rectTransform.anchorMin = Vector2.zero;
            ticks.rectTransform.anchorMax = Vector2.one;
            ticks.rectTransform.offsetMin = new Vector2(0, 2);
            ticks.rectTransform.offsetMax = new Vector2(0, -2);
            ticks.raycastTarget = false;
            ticks.color = new Color(0.075f, 0.12f, 0.15f);
            Transform existingSlot = root.transform.Find("Slot frame");
            GameObject slotObject = existingSlot == null
                ? new GameObject("Slot frame", typeof(RectTransform), typeof(Image))
                : existingSlot.gameObject;
            slotObject.transform.SetParent(root.transform, false);
            Image slotFrame = slotObject.GetComponent<Image>();
            slotFrame.rectTransform.anchorMin = new Vector2(0, 0.5f);
            slotFrame.rectTransform.anchorMax = new Vector2(0, 0.5f);
            slotFrame.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            slotFrame.rectTransform.anchoredPosition = new Vector2(-26, 0);
            slotFrame.rectTransform.sizeDelta = new Vector2(44, 44);
            slotFrame.raycastTarget = false;

            Transform existingFace = slotObject.transform.Find("Slot face");
            GameObject faceObject = existingFace == null
                ? new GameObject("Slot face", typeof(RectTransform), typeof(Image))
                : existingFace.gameObject;
            faceObject.transform.SetParent(slotObject.transform, false);
            Image face = faceObject.GetComponent<Image>();
            face.rectTransform.anchorMin = Vector2.zero;
            face.rectTransform.anchorMax = Vector2.one;
            face.rectTransform.offsetMin = Vector2.one * 2;
            face.rectTransform.offsetMax = Vector2.one * -2;
            face.color = track.color;
            face.raycastTarget = false;

            Transform existingNumber = faceObject.transform.Find("Slot number");
            GameObject numberObject = existingNumber == null
                ? new GameObject("Slot number", typeof(RectTransform), typeof(TextMeshProUGUI))
                : existingNumber.gameObject;
            numberObject.transform.SetParent(faceObject.transform, false);
            TextMeshProUGUI number = numberObject.GetComponent<TextMeshProUGUI>();
            number.rectTransform.anchorMin = Vector2.zero;
            number.rectTransform.anchorMax = Vector2.one;
            number.rectTransform.offsetMin = Vector2.zero;
            number.rectTransform.offsetMax = Vector2.zero;
            number.font = TMP_Settings.defaultFontAsset;
            number.fontSize = 40;
            number.fontStyle = FontStyles.Bold;
            number.alignment = TextAlignmentOptions.Center;
            number.color = Color.white;
            number.text = ((actor.EntityId - 1) % GameDefinitions.CharactersPerTeam + 1).ToString();
            number.raycastTarget = false;
            slotObject.SetActive(actor.EntityId < GameDefinitions.FirstBaseId);
            Wire(root.GetComponent<LocalActorHealthView>(), ("healthBar", LocalCompactHudAuthoring.HealthBar(trackRect, fill, true)),
                ("slotFrame", slotFrame), ("slotLabel", number));
            Wire(actor, ("healthBar", root.GetComponent<LocalActorHealthView>()));
            LocalActorMemoryAuthoring.Configure(root.GetComponent<LocalActorHealthView>());
            root.SetActive(false);
        }

        internal static void WireWorldViews(LocalBattleWorld world, params (string, object)[] references)
        {
            Dictionary<string, object> fields = references.ToDictionary(pair => pair.Item1, pair => pair.Item2);
            LocalFieldMap map = (LocalFieldMap)fields["map"];
            Array actorReferences = (Array)fields["actors"];
            LocalActorView first = (LocalActorView)actorReferences.GetValue(0);
            LineRenderer line = (LineRenderer)fields["pathLine"];
            Transform dynamicRoot = (Transform)fields["dynamicRoot"];

            T Attach<T>(GameObject owner, params (string, object)[] values) where T : Component
            {
                T component = owner.GetComponent<T>();

                if (component == null)
                {
                    component = owner.AddComponent<T>();
                }

                Wire(component, values);

                return component;
            }

            GameObject Child(string name)
            {
                Transform child = dynamicRoot.Find(name);

                if (child != null)
                {
                    return child.gameObject;
                }

                GameObject owner = new GameObject(name);

                owner.transform.SetParent(dynamicRoot, false);

                return owner;
            }

            LocalTileHighlightsView highlights = Attach<LocalTileHighlightsView>(
                map.gameObject,
                ("map", map));
            LocalActorsView actors = Attach<LocalActorsView>(
                first.transform.parent.gameObject,
                ("map", map),
                ("actors", fields["actors"]),
                ("ghosts", fields["ghosts"]));
            LocalWorldMarkersView markers = Attach<LocalWorldMarkersView>(
                Child("Field markers"),
                ("map", map),
                ("itemPrefab", fields["itemPrefab"]),
                ("structurePrefab", fields["structurePrefab"]),
                ("portalExitPrefab", fields["portalExitPrefab"]),
                ("beaconPrefab", fields["beaconPrefab"]),
                ("impactPrefab", fields["impactPrefab"]));
            LocalPathView path = Attach<LocalPathView>(
                line.gameObject,
                ("map", map),
                ("pathLine", line));
            LocalBattleEffectsView effects = Attach<LocalBattleEffectsView>(
                Child("Battle effects"),
                ("map", map));

            Wire(
                world,
                ("map", map),
                ("highlights", highlights),
                ("actors", actors),
                ("markers", markers),
                ("path", path),
                ("effects", effects));
        }

        private LocalActorView Actor(Transform parent, int id, GameObject modelPrefab, bool ghost)
        {
            GameObject actorObject = new GameObject($"{(ghost ? "Last seen" : "Entity")} {id}", typeof(LocalActorView));

            actorObject.transform.SetParent(parent, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, actorObject.transform);

            model.name = "Model";

            model.transform.localRotation = Quaternion.Euler(
                0,
                id >= GameDefinitions.FirstBaseId
                ? (id - GameDefinitions.FirstBaseId) * 180
                : id <= GameDefinitions.CharactersPerTeam ? 150 : -30,
                0);

            if (ghost)
            {
                foreach (Collider collider in model.GetComponentsInChildren<Collider>())
                {
                    collider.enabled = false;
                }
            }

            GameObject selection = Shape(
                "Selection",
                actorObject.transform,
                PrimitiveType.Cylinder,
                new Vector3(0, 0.035f, 0),
                new Vector3(0.6f, 0.015f, 0.6f),
                cyan,
                false);

            LocalFieldIndicatorAuthoring.Configure(selection.transform);
            selection.transform.localScale = new Vector3(2.1f, 1, 2.1f);
            selection.SetActive(false);

            GameObject labelObject = new GameObject("Unit label", typeof(TextMeshPro));

            labelObject.transform.SetParent(actorObject.transform, false);
            labelObject.transform.localPosition = Vector3.up * (id >= GameDefinitions.FirstBaseId ? 1.9f : 2.35f);

            TextMeshPro label = labelObject.GetComponent<TextMeshPro>();

            label.font = font;
            label.fontSize = ghost ? 2.2f : 3;
            label.alignment = TextAlignmentOptions.Center;

            label.rectTransform.sizeDelta = new Vector2(2.8f, 0.75f);
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.transform.rotation = Quaternion.Euler(56, 0, 0);
            if (id >= GameDefinitions.FirstBaseId)
            {
                LocalBattleReadabilityAuthoring.ConfigureBaseLabel(label);
            }

            LocalActorView actor = actorObject.GetComponent<LocalActorView>();
            Wire(
                actor,
                ("entityId", id),
                ("label", label),
                ("selection", selection.GetComponent<Renderer>()),
                ("modelRoot", model),
                ("modelPrefab", modelPrefab),
                ("ghostModel", ghost),
                ("modelParts", model.GetComponentsInChildren<Renderer>(true)),
                ("teamParts", model.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.name == "Team marker" || r.name.Contains("Scarf") || r.name.Contains("Banner"))
                .ToArray()));
            UpdateActorOverlays(actor);
            int owner = id >= GameDefinitions.FirstBaseId
                ? id - GameDefinitions.FirstBaseId
                : (id - 1) / GameDefinitions.CharactersPerTeam;
            int slot = (id - 1) % GameDefinitions.CharactersPerTeam;
            GridCell cell = new GridCell(rules.Width / 2 + (id >= GameDefinitions.FirstBaseId ? 0 : slot % 3 - 1), owner == 0
                ? rules.HomeHeight - 3 + (id >= GameDefinitions.FirstBaseId ? 0 : slot / 3 + 1)
                : rules.HomeHeight + rules.NeutralHeight + 2 - (id >= GameDefinitions.FirstBaseId ? 0 : slot / 3 + 1));

            actor.Render(
                !ghost,
                cell,
                Position(cell),
                id >= GameDefinitions.FirstBaseId
                ? "30 / 30"
                : $"{slot + 1}  {configuration.Characters[slot].Values.Health} HP",
                LocalBattleWorld.Team(owner),
                false);

            return actor;
        }

        private GameObject MarkerPrefab(string name, PrimitiveType type, Vector3 scale, Color color, bool label)
        {
            string path = GameDefinitions.AssetRoot + $"Prefabs/World/{name.Replace(" ", "")}.prefab";

            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (existing != null)
            {
                return existing;
            }

            GameObject marker = new GameObject(name);

            Shape("Visual", marker.transform, type, Vector3.up * scale.y, scale, color, false);

            if (label)
            {
                GameObject textObject = new GameObject("Label", typeof(TextMeshPro));

                textObject.transform.SetParent(marker.transform, false);
                textObject.transform.localPosition = Vector3.up * (scale.y * 2 + 0.45f);

                TextMeshPro text = textObject.GetComponent<TextMeshPro>();

                text.font = font;
                text.fontSize = 2;
                text.alignment = TextAlignmentOptions.Center;
                text.rectTransform.sizeDelta = new Vector2(2.5f, 1);
                text.raycastTarget = false;
            }

            existing = PrefabUtility.SaveAsPrefabAsset(marker, path);
            UnityEngine.Object.DestroyImmediate(marker);

            return existing;
        }

        private Vector3 Position(GridCell cell)
        {
            return new Vector3(
                (cell.X - (rules.Width - 1) * 0.5f) * configuration.Fields[0].TileSpacing,
                0,
                (cell.Y - (rules.Height - 1) * 0.5f) * configuration.Fields[0].TileSpacing);
        }

        private GameObject CreateTilePrefab(string path, float spacing)
        {
            GameObject template = new GameObject("Battle tile", typeof(LocalTileView));

            try
            {
                GameObject floor = Shape(
                    "Surface",
                    template.transform,
                    PrimitiveType.Cube,
                    new Vector3(0, -0.08f, 0),
                    new Vector3(spacing - 0.2f, 0.16f, spacing - 0.2f),
                    Color.white,
                    true);

                GameObject outline = Shape(
                    "Range outline",
                    template.transform,
                    PrimitiveType.Cube,
                    new Vector3(0, -0.10f, 0),
                    new Vector3(spacing - 0.06f, 0.08f, spacing - 0.06f),
                    cyan,
                    false);

                LocalFieldIndicatorAuthoring.Configure(outline.transform);
                outline.SetActive(false);
                Wire(
                    template.GetComponent<LocalTileView>(),
                    ("surface", floor.GetComponent<Renderer>()),
                    ("outline", outline.GetComponent<Renderer>()));

                return PrefabUtility.SaveAsPrefabAsset(template, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(template);
            }
        }

        private GameObject Shape(
            string name,
            Transform parent,
            PrimitiveType type,
            Vector3 position,
            Vector3 scale,
            Color color,
            bool collider)
        {
            GameObject shape = GameObject.CreatePrimitive(type);

            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;

            shape.GetComponent<Renderer>().sharedMaterial = Material(color);

            if (!collider)
            {
                UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>());
            }

            return shape;
        }

        private Material Material(Color color, bool unlit = false)
        {
            string path = GameDefinitions.AssetRoot + $"Art/Materials/{(unlit ? "Unlit" : "Surface")}-{ColorUtility.ToHtmlStringRGBA(color)}.mat";

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material != null)
            {
                return material;
            }

            material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);

            AssetDatabase.CreateAsset(material, path);

            return material;
        }

        internal static void Wire(UnityEngine.Object target, params (string, object)[] values)
        {
            SerializedObject serialized = new SerializedObject(target);

            foreach ((string name, object value) in values)
            {
                SerializedProperty property = serialized.FindProperty(name);

                if (property == null)
                {
                    throw new InvalidOperationException($"Missing serialized field {target.GetType().Name}.{name}");
                }

                if (value is Array array)
                {
                    property.arraySize = array.Length;

                    for (int i = 0; i < array.Length; i++)
                    {
                        property.GetArrayElementAtIndex(i).objectReferenceValue = (UnityEngine.Object)array.GetValue(i);
                    }
                }
                else if (value is int number)
                {
                    property.intValue = number;
                }
                else if (value is bool boolean)
                {
                    property.boolValue = boolean;
                }
                else
                {
                    UnityEngine.Object reference = (UnityEngine.Object)value;

                    if (reference == null)
                    {
                        throw new InvalidOperationException($"Cannot wire a missing object: {target.GetType().Name}.{name}");
                    }

                    property.objectReferenceValue = reference;
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
