using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TurnZero.Editor
{
    public static class LocalBattleEffectAuthoring
    {
        private const string Output = GameDefinitions.AssetRoot + "Prefabs/Effects/";

        [MenuItem("TurnZero/Local Playtest/Apply Synty battle effects")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before authoring battle effects.");
            }

            Apply(AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath));
        }

        internal static void Apply(BattleConfiguration configuration)
        {
            if (!Directory.Exists(GameDefinitions.SyntyEffectsPrefabRoot))
            {
                return;
            }

            Directory.CreateDirectory(Output);
            Directory.CreateDirectory(GameDefinitions.AssetRoot + "Art/Materials/Effects");
            AssetDatabase.Refresh();
            BattleEffectLibrary library = AssetDatabase.LoadAssetAtPath<BattleEffectLibrary>(GameDefinitions.BattleEffectsPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<BattleEffectLibrary>();
                AssetDatabase.CreateAsset(library, GameDefinitions.BattleEffectsPath);
            }

            Color blue = new Color(0.45f, 0.75f, 1);
            Color violet = new Color(0.7f, 0.5f, 1);
            Color orange = new Color(1, 0.55f, 0.18f);
            Color green = new Color(0.4f, 1, 0.55f);
            Color gold = new Color(1, 0.85f, 0.4f);
            Color neutral = new Color(0.65f, 0.75f, 0.82f);
            GameObject dust = Effect("Light footstep", "FX_Dust_Small_01", 0.32f, neutral);
            GameObject heavyDust = Effect("Heavy footstep", "FX_Dust_Small_01", 0.55f, neutral);
            GameObject tracks = Effect("Track exhaust", "FX_Trail_Dust_01", 0.3f, neutral);
            GameObject muzzle = Effect("Light muzzle", "FX_Gunshot_01", 0.65f, gold);
            GameObject heavyMuzzle = Effect("Cannon muzzle", "FX_CannonShot_01", 0.55f, blue);
            GameObject flameMuzzle = Effect("Flame muzzle", "FX_Fire_Explosion_01", 0.35f, orange);
            GameObject pulseMuzzle = Effect("Shock muzzle", "FX_Electricity_02", 0.45f, green);
            GameObject precisionMuzzle = Effect("Precision muzzle", "FX_Gunshot_01", 0.65f, gold);

            library.GenericImpact = Effect("Unobserved weapon impact", "FX_Impact_Small_01", 0.65f, neutral);
            library.MetalHit = Effect("Metal hit", "FX_Impact_Metal_01", 0.6f, gold);
            library.FireTile = Effect("Burning tile", "FX_Fire_Small_03", 1.3f, orange, true);
            library.FirePulse = Effect("Burning pulse", "FX_Fire_Small_03", 0.8f, orange);
            library.RootPending = Effect("Root pending", "FX_Hexagon_01", 1.1f, new Color(0.4f, 0.85f, 0.5f), true, ground: true);
            library.RootActive = Effect("Root active", "FX_Electricity_01", 0.8f, green, true,
                ground: true, secondary: "FX_Hexagon_01");
            library.Stealth = Effect("Cloak transition", "FX_PowerDraw_01", 0.5f, violet);
            library.PortalBuilding = Effect("Portal construction", "FX_Sparks_01", 0.25f, neutral, true);
            library.PortalEntrance = Effect("Portal entrance active", "FX_Portal_Thin_01", 0.65f, blue, true);
            library.PortalExit = Effect("Portal exit active", "FX_Portal_Round_01", 0.6f, violet, true);
            library.StructureComplete = Effect("Structure activation", "FX_Hexagon_02", 0.8f, blue);
            library.StructureDeath = Effect("Structure collapse", "FX_Explosion_01", 0.5f, orange);
            library.TeleportDeparture = Effect("Teleport departure", "FX_PowerDraw_01", 0.65f, violet);
            library.TeleportArrival = Effect("Teleport arrival", "FX_Swirl_Fast_01", 0.65f, blue);
            library.Beacon = Effect("Sensor scan", "FX_Hexagon_02", 0.65f, green, true, ground: true);
            library.BaseIdle = Effect("Base core", "FX_PowerDraw_01", 0.25f, blue, true);
            library.BaseDeath = Effect("Base destruction", "FX_Explosion_Large_Dark_01", 0.75f, Color.white);
            library.ItemIdle = Effect("Supply beacon", "FX_Sparkles_Small_01", 0.3f, gold, true);
            library.ItemSpawn = Effect("Supply arrival", "FX_Hexagon_01", 0.5f, gold);
            library.ItemPickup = Effect("Supply collected", "FX_ExperienceGain_01", 0.35f, gold);
            library.EquipmentCraft = Effect("Equipment fabrication", "FX_Sparks_01", 0.45f, gold);

            GameObject blueDeath = Effect("Vanguard shutdown", "FX_Explosion_01", 0.5f, blue);
            GameObject violetDeath = Effect("Shade shutdown", "FX_Electricity_02", 0.7f, violet);
            GameObject fireDeath = Effect("Pyre shutdown", "FX_Fire_Explosion_01", 0.65f, orange);
            GameObject shockDeath = Effect("Binder shutdown", "FX_Electricity_01", 0.8f, green);
            GameObject goldDeath = Effect("Deadeye shutdown", "FX_Impact_Metal_01", 0.6f, gold);
            GameObject revive = Effect("Mech reactivation", "FX_LevelUp_01", 0.6f, blue);
            GameObject cannon = Projectile("Cannon projectile", "FX_ArtilleryShell_01", 0.65f, blue);
            GameObject pulse = Projectile("Pulse projectile", "FX_Hexagon_01", 0.45f, violet);
            GameObject fireball = Projectile("Incendiary projectile", "FX_Fireball_01", 0.55f, orange);
            GameObject shock = Projectile("Shock projectile", "FX_Hexagon_02", 0.45f, green);
            GameObject sniper = Projectile("Precision projectile", "FX_Gunshot_Sniper_Line_01", 0.7f, gold);
            GameObject cannonHit = Effect("Cannon impact", "FX_Explosion_01", 0.5f, Color.white);
            GameObject pulseHit = Effect("Pulse impact", "FX_Impact_Small_01", 0.95f, violet, secondary: "FX_Cartoony_Rings_01");
            GameObject fireHit = Effect("Incendiary impact", "FX_Fire_Explosion_01", 0.6f, orange);
            GameObject shockHit = Effect("Shock impact", "FX_Electricity_02", 0.9f, green, secondary: "FX_Cartoony_Rings_01");
            GameObject sniperHit = Effect("Precision impact", "FX_Impact_Metal_01", 0.9f, gold, secondary: "FX_Cartoony_Rings_01");
            GameObject heavyShell = Projectile("Heavy cannon projectile", "FX_ArtilleryShell_01", 0.7f, blue);
            GameObject heavyHit = Effect("Heavy cannon impact", "FX_Explosion_01", 0.75f, Color.white);
            GameObject rootOrb = Projectile("Lockdown projectile", "FX_Fireball_01", 0.55f, green);
            GameObject rootHit = Effect("Lockdown discharge", "FX_Electricity_01", 1.2f, green, secondary: "FX_Cartoony_Rings_01");
            GameObject rail = Projectile("Rail projectile", "FX_Gunshot_Sniper_Line_01", 0.65f, new Color(1, 0.95f, 0.75f));
            GameObject railHit = Effect("Rail impact", "FX_Impact_Large_01", 0.4f, gold, secondary: "FX_Cartoony_Rings_01");

            library.Characters = new[]
            {
                Set(heavyDust, heavyMuzzle, cannon, cannonHit, heavyMuzzle, heavyShell, heavyHit, blueDeath, revive),
                Set(dust, muzzle, pulse, pulseHit, library.Stealth, null, library.Stealth, violetDeath, revive),
                Set(tracks, flameMuzzle, fireball, fireHit, flameMuzzle, fireball, fireHit, fireDeath, revive),
                Set(dust, pulseMuzzle, shock, shockHit, pulseMuzzle, rootOrb, rootHit, shockDeath, revive),
                Set(dust, precisionMuzzle, sniper, sniperHit, precisionMuzzle, rail, railHit, goldDeath, revive)
            };
            configuration.Effects = library;
            EditorUtility.SetDirty(library);
            EditorUtility.SetDirty(configuration);
            AssetDatabase.SaveAssets();
        }

        private static CharacterBattleEffects Set(
            GameObject movement, GameObject muzzle, GameObject projectile, GameObject impact,
            GameObject skillMuzzle, GameObject skillProjectile, GameObject skillImpact, GameObject death, GameObject revive)
        {
            return new CharacterBattleEffects
            {
                Movement = movement,
                Muzzle = muzzle,
                Projectile = projectile,
                Impact = impact,
                SkillMuzzle = skillMuzzle,
                SkillProjectile = skillProjectile,
                SkillImpact = skillImpact,
                Death = death,
                Revive = revive
            };
        }

        private static GameObject Projectile(string name, string source, float scale, Color tint)
        {
            return Effect(name, source, scale, tint, true, true);
        }

        private static GameObject Effect(
            string name, string source, float scale, Color tint,
            bool loop = false, bool projectile = false, bool ground = false, string secondary = null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.SyntyEffectsPrefabRoot + source + ".prefab");
            if (prefab == null)
            {
                throw new InvalidOperationException("Missing Synty effect: " + source);
            }

            Scene scene = EditorSceneManager.NewPreviewScene();
            GameObject root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, scene);
            try
            {
                GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localScale = Vector3.one * scale;
                if (ground)
                {
                    visual.transform.localRotation = Quaternion.Euler(90, 0, 0);
                }

                if (secondary != null)
                {
                    GameObject overlay = (GameObject)PrefabUtility.InstantiatePrefab(
                        AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.SyntyEffectsPrefabRoot + secondary + ".prefab"), root.transform);
                    overlay.transform.localPosition = Vector3.zero;
                    overlay.transform.localScale = Vector3.one * scale * 1.2f;
                    overlay.transform.localRotation = Quaternion.Euler(90, 0, 0);
                }

                foreach (ParticleSystem system in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (projectile && system.gameObject != visual &&
                        (system.name.Contains("Explosion") || system.name.Contains("Impact") ||
                        system.name.Contains("Strike") || system.name.Contains("Flash")))
                    {
                        system.gameObject.SetActive(false);
                        continue;
                    }

                    system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ParticleSystem.MainModule main = system.main;
                    main.loop = loop;
                    main.playOnAwake = true;
                    main.prewarm = false;
                    main.stopAction = ParticleSystemStopAction.None;
                    main.useUnscaledTime = true;
                    main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.maxParticles = Mathf.Min(main.maxParticles, loop ? 64 : 256);
                    main.duration = loop ? 1.4f : 0.9f;
                    main.startDelay = 0;
                    main.startLifetimeMultiplier = Mathf.Clamp(main.startLifetimeMultiplier,
                        projectile ? 0.3f : 0.5f, projectile ? 0.5f : loop ? 1.4f : 1.1f);
                    if (name == "Burning tile" || name == "Burning pulse")
                    {
                        // The native flame mesh is only 0.12 x 0.21 units before particle sizing.
                        main.startSizeMultiplier *= 30;
                    }
                    if (tint != Color.white)
                    {
                        main.startColor = name == "Burning tile" || name == "Burning pulse"
                            ? new Color(tint.r, tint.g, tint.b, 0.55f) : tint;
                    }

                    ParticleSystem.CollisionModule collision = system.collision;
                    collision.enabled = false;
                    ParticleSystem.SubEmittersModule subEmitters = system.subEmitters;
                    subEmitters.enabled = false;
                    ParticleSystem.LightsModule lights = system.lights;
                    lights.enabled = false;
                    if (projectile)
                    {
                        main.simulationSpace = ParticleSystemSimulationSpace.Local;
                        main.startSpeed = 0;
                        main.gravityModifier = 0;
                        ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
                        velocity.enabled = false;
                        ParticleSystem.ForceOverLifetimeModule force = system.forceOverLifetime;
                        force.enabled = false;
                        ParticleSystem.EmissionModule emission = system.emission;
                        emission.rateOverTime = 40;
                        if (system.gameObject == visual)
                        {
                            ParticleSystemRenderer body = system.GetComponent<ParticleSystemRenderer>();
                            Vector3 mesh = body.renderMode == ParticleSystemRenderMode.Mesh && body.mesh != null
                                ? body.mesh.bounds.size : Vector3.one;
                            float extent = Mathf.Max(mesh.x, Mathf.Max(mesh.y, mesh.z));
                            main.startSize3D = false;
                            main.startSizeMultiplier = Mathf.Max(main.startSizeMultiplier, 0.55f / (scale * Mathf.Max(0.05f, extent)));
                        }
                    }

                    ParticleSystem.EmissionModule visibleEmission = system.emission;
                    visibleEmission.enabled = true;
                    if (name == "Burning tile" || name == "Burning pulse")
                    {
                        visibleEmission.rateOverTime = 4;
                    }
                    if (loop && ground)
                    {
                        visibleEmission.rateOverTime = Mathf.Max(4, visibleEmission.rateOverTime.constantMax);
                        main.startLifetimeMultiplier = Mathf.Max(0.5f, main.startLifetimeMultiplier);
                    }

                    for (int i = 0; i < visibleEmission.burstCount; i++)
                    {
                        ParticleSystem.Burst burst = visibleEmission.GetBurst(i);
                        burst.time = Mathf.Min(burst.time, 0.2f);
                        visibleEmission.SetBurst(i, burst);
                    }

                    if (!loop && visibleEmission.burstCount == 0)
                    {
                        visibleEmission.SetBursts(new[] { new ParticleSystem.Burst(0, 4) });
                    }

                    ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    if (ground)
                    {
                        renderer.alignment = ParticleSystemRenderSpace.Local;
                    }
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materials[i] = BattleParticleMaterialAuthoring.Observed(materials[i]);
                    }

                    renderer.sharedMaterials = materials;
                    if (renderer.trailMaterial != null)
                    {
                        renderer.trailMaterial = BattleParticleMaterialAuthoring.Observed(renderer.trailMaterial);
                    }
                }

                foreach (Light light in root.GetComponentsInChildren<Light>(true))
                {
                    light.enabled = false;
                }

                if (projectile)
                {
                    TrailRenderer trail = root.AddComponent<TrailRenderer>();
                    trail.sharedMaterial = BattleParticleMaterialAuthoring.Observed(
                        AssetDatabase.LoadAssetAtPath<Material>("Assets/External/Synty/PolygonParticleFX/Materials/FX_Additive_Soft_01.mat"));
                    trail.time = 0.22f;
                    trail.minVertexDistance = 0.02f;
                    trail.widthMultiplier = Mathf.Max(0.16f, scale * 0.28f);
                    trail.startColor = Color.Lerp(tint, Color.white, 0.35f);
                    trail.endColor = new Color(tint.r, tint.g, tint.b, 0);
                    trail.shadowCastingMode = ShadowCastingMode.Off;
                    trail.receiveShadows = false;
                }

                if (name == "Burning tile" || name == "Root pending" || name == "Root active")
                {
                    GroundMarker(root, name, tint, name == "Burning tile" ? 2.75f : 2.1f);
                }

                return PrefabUtility.SaveAsPrefabAsset(root, Output + name.Replace(' ', '-') + ".prefab");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void GroundMarker(GameObject root, string name, Color tint, float size)
        {
            string path = GameDefinitions.AssetRoot + "Art/Materials/Effects/" + name.Replace(' ', '-') + "-ground.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("TurnZero/Observed Particle"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", new Color(tint.r, tint.g, tint.b, 0.7f));
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            EditorUtility.SetDirty(material);
            GameObject border = new GameObject("Persistent state boundary", typeof(LineRenderer));
            border.transform.SetParent(root.transform, false);
            border.transform.localRotation = Quaternion.Euler(90, 0, 0);
            LineRenderer line = border.GetComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = false;
            line.alignment = LineAlignment.TransformZ;
            line.widthMultiplier = 0.09f;
            line.loop = true;
            line.positionCount = 4;
            float radius = size * 0.5f;
            line.SetPositions(new[]
            {
                new Vector3(-radius, -radius, 0), new Vector3(-radius, radius, 0),
                new Vector3(radius, radius, 0), new Vector3(radius, -radius, 0)
            });
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
        }
    }
}
