using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEditor;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    public static class UrbanReadabilityPreview
    {
        public static Task<object> CaptureBefore()
        {
            if (File.Exists(Path.GetFullPath("../output/urban-readability/before-state.txt")))
            {
                throw new InvalidOperationException("The pre-change baseline already exists; preserve it and use CaptureAfter.");
            }

            return Capture("before");
        }

        public static Task<object> CaptureAfter()
        {
            return Capture("after");
        }

        public static Task<object> CaptureOrganicBefore()
        {
            if (File.Exists(Path.GetFullPath("../output/organic-urban/before-state.txt")))
            {
                throw new InvalidOperationException("Preserve the existing organic review baseline.");
            }

            return Capture("before", "organic-urban", true);
        }

        public static Task<object> CaptureOrganicAfter()
        {
            return Capture("after", "organic-urban", true);
        }

        public static Task<object> CaptureGridBefore()
        {
            if (File.Exists(Path.GetFullPath("../output/grid-visibility/before-state.txt")))
            {
                throw new InvalidOperationException("Preserve the existing grid review baseline.");
            }

            return Capture("before", "grid-visibility", true);
        }

        public static Task<object> CaptureGridAfter()
        {
            return Capture("after", "grid-visibility", true);
        }

        public static object VerifyGridHiddenState()
        {
            return VerifyHiddenStateIn("grid-visibility");
        }

        public static Task<object> CaptureContourBefore()
        {
            if (File.Exists(Path.GetFullPath("../output/grid-contour/before-state.txt")))
            {
                throw new InvalidOperationException("Preserve the existing contour review baseline.");
            }

            return Capture("before", "grid-contour", true);
        }

        public static Task<object> CaptureContourAfter()
        {
            return Capture("after", "grid-contour", true);
        }

        public static object VerifyContourHiddenState()
        {
            return VerifyHiddenStateIn("grid-contour");
        }

        public static object InspectContourReadability()
        {
            return InspectGridReadabilityIn("grid-contour");
        }

        public static object VerifyContourGridContinuity()
        {
            BattleSession session = Object.FindAnyObjectByType<BattleSession>();
            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            List<(Renderer Renderer, MaterialPropertyBlock Original)> floors = new List<(Renderer, MaterialPropertyBlock)>();
            foreach (LocalTileView tile in map.Tiles)
            {
                SerializedObject serialized = new SerializedObject(tile);
                Renderer deck = (Renderer)serialized.FindProperty("deckRenderer").objectReferenceValue;
                Renderer floor = deck.enabled ? deck : (Renderer)serialized.FindProperty("surface").objectReferenceValue;
                MaterialPropertyBlock original = new MaterialPropertyBlock();
                floor.GetPropertyBlock(original);
                if (original.GetFloat("_UseFieldFog") != 1)
                {
                    throw new InvalidOperationException("Continuity check requires the shared field mask.");
                }

                floors.Add((floor, original));
            }

            string directory = Path.GetFullPath("../output/grid-contour");
            Camera camera = Camera.main;
            CaptureImage(camera, Path.Combine(directory, "grid-a.png"));
            try
            {
                MaterialPropertyBlock changed = new MaterialPropertyBlock();
                foreach ((Renderer renderer, MaterialPropertyBlock original) in floors)
                {
                    renderer.GetPropertyBlock(changed);
                    changed.SetFloat("_Observation", original.GetFloat("_Observation") > 0.75f ? 0 : 1);
                    renderer.SetPropertyBlock(changed);
                }

                CaptureImage(camera, Path.Combine(directory, "grid-b.png"));
                using (SHA256 hash = SHA256.Create())
                {
                    string first = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(Path.Combine(directory, "grid-a.png")))).Replace("-", "");
                    string second = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(Path.Combine(directory, "grid-b.png")))).Replace("-", "");
                    if (first != second)
                    {
                        throw new InvalidOperationException("Binary cell observation still changes the soft grid.");
                    }

                    return new { CheckedTileFloors = floors.Count, IdenticalFrames = true, Sha256 = first };
                }
            }
            finally
            {
                foreach ((Renderer renderer, MaterialPropertyBlock original) in floors)
                {
                    renderer.SetPropertyBlock(original);
                }
            }
        }

        public static object InspectGridReadability()
        {
            return InspectGridReadabilityIn("grid-visibility");
        }

        private static object InspectGridReadabilityIn(string reviewFolder)
        {
            BattleSession session = Object.FindAnyObjectByType<BattleSession>();
            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            MatchState state = session.Match.DebugSnapshot();
            for (int y = 0; y < 18; y++)
            {
                for (int x = 0; x < session.Rules.Width; x++)
                {
                    state.Explored[0].Add(new GridCell(x, y));
                }
            }

            BattleView view = BattleVisibility.View(state, session.Rules, 0, 0);
            RenderView(session, view);
            LocalFieldFogView fog = map.GetComponent<LocalFieldFogView>();
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            float minimumVisible = 1;
            float maximumNonVisible = 0;
            int checkedTiles = 0;
            int checkedTerrainRenderers = 0;
            foreach (LocalTileView tile in map.Tiles)
            {
                SerializedObject serialized = new SerializedObject(tile);
                Renderer deck = (Renderer)serialized.FindProperty("deckRenderer").objectReferenceValue;
                Renderer floor = deck.enabled ? deck : (Renderer)serialized.FindProperty("surface").objectReferenceValue;
                floor.GetPropertyBlock(properties);
                Sight sight = view.Sight(tile.Cell);
                float expected = sight == Sight.Visible ? 1 : sight == Sight.Explored ? 0.5f : 0;
                if (properties.GetFloat("_Observation") != expected ||
                    properties.GetVector("_FieldGrid").w != 1 ||
                    properties.GetVector("_FieldGrid").z != map.Spacing)
                {
                    throw new InvalidOperationException("Grid state differs from the authoritative sight: " + tile.Cell);
                }

                Vector3 center = map.Position(tile.Cell);
                Vector4 bounds = fog.OriginSize;
                float coverage = fog.Mask.GetPixelBilinear(
                    (center.x - bounds.x) / bounds.z, (center.z - bounds.y) / bounds.w).r;
                if ((coverage >= 0.5f) != (sight == Sight.Visible))
                {
                    throw new InvalidOperationException("Fog center disagrees with the grid state: " + tile.Cell);
                }

                if (sight == Sight.Visible)
                {
                    minimumVisible = Mathf.Min(minimumVisible, coverage);
                }
                else
                {
                    maximumNonVisible = Mathf.Max(maximumNonVisible, coverage);
                }

                GameObject terrain = (GameObject)serialized.FindProperty("terrainObject").objectReferenceValue;
                if (terrain != null)
                {
                    if (sight == Sight.Unknown && terrain.activeInHierarchy)
                    {
                        throw new InvalidOperationException("Unknown geometry is active.");
                    }

                    foreach (Renderer renderer in terrain.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.GetPropertyBlock(properties);
                        if (properties.GetVector("_FieldGrid").w != 0)
                        {
                            throw new InvalidOperationException("The floor grid appears on a terrain model.");
                        }

                        checkedTerrainRenderers++;
                    }
                }

                checkedTiles++;
            }

            Camera camera = Camera.main;
            Vector3 previousPosition = camera.transform.position;
            Quaternion previousRotation = camera.transform.rotation;
            float previousSize = camera.orthographicSize;
            string directory = Path.GetFullPath("../output/" + reviewFolder);
            try
            {
                Vector3 target = map.Position(new GridCell(10, 12));
                camera.orthographicSize = 6.8f;
                camera.transform.position = target + new Vector3(0, 26, -27);
                camera.transform.LookAt(target);
                CaptureImage(camera, Path.Combine(directory, "after-detail.png"));
                camera.orthographicSize = 24;
                target = map.Position(view.OwnBase.Cell) + Vector3.forward * 10;
                camera.transform.position = target + new Vector3(0, 35, -36.35f);
                camera.transform.LookAt(target);
                CaptureImage(camera, Path.Combine(directory, "after-zoomout.png"));
            }
            finally
            {
                camera.transform.SetPositionAndRotation(previousPosition, previousRotation);
                camera.orthographicSize = previousSize;
            }

            return new { CheckedTiles = checkedTiles, VisibleCells = view.Visible.Count,
                ExactGridStateMismatches = 0, FogCenterMismatches = 0, MinimumVisibleCenter = minimumVisible,
                MaximumNonVisibleCenter = maximumNonVisible, CheckedTerrainRenderers = checkedTerrainRenderers,
                GridOnTerrainModels = 0, RevealAll = session.RevealAll };
        }

        public static object VerifyOrganicHiddenState()
        {
            return VerifyHiddenStateIn("organic-urban");
        }

        public static object VerifyHiddenState()
        {
            return VerifyHiddenStateIn("urban-readability");
        }

        private static object VerifyHiddenStateIn(string reviewFolder)
        {
            BattleSession session = Object.FindAnyObjectByType<BattleSession>();
            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            Camera camera = Camera.main;
            MatchState state = session.Match.DebugSnapshot();
            BattleView view = BattleVisibility.View(state, session.Rules, 0, 0);
            camera.orthographicSize = 13;
            Vector3 target = map.Position(new GridCell(10, 23));
            camera.transform.position = target + new Vector3(0, 26, -27);
            camera.transform.LookAt(target);
            string directory = Path.GetFullPath("../output/" + reviewFolder);
            List<(Transform Transform, Vector3 Scale)> geometry = new List<(Transform, Vector3)>();
            foreach (LocalTileView tile in map.Tiles.Where(tile => view.Sight(tile.Cell) == Sight.Unknown))
            {
                SerializedObject serialized = new SerializedObject(tile);
                GameObject terrain = (GameObject)serialized.FindProperty("terrainObject").objectReferenceValue;
                if (terrain != null)
                {
                    geometry.Add((terrain.transform, terrain.transform.localScale));
                }
            }

            if (geometry.Count == 0)
            {
                throw new InvalidOperationException("Privacy check needs hidden geometry in the actual map.");
            }

            try
            {
                RenderView(session, view);
                CaptureImage(camera, Path.Combine(directory, "hidden-a.png"));
                foreach ((Transform transform, Vector3 scale) in geometry)
                {
                    transform.localScale = Vector3.Scale(scale, new Vector3(2, 4, 2));
                    if (transform.gameObject.activeInHierarchy ||
                        transform.GetComponentsInChildren<Renderer>(true)
                            .Any(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy))
                    {
                        throw new InvalidOperationException("Unknown terrain still enters the render passes.");
                    }
                }

                foreach (BattleUnit unit in state.Units.Where(unit => unit.Owner == 1))
                {
                    unit.Cell = new GridCell(8 + unit.Id % 4, 24 + unit.Id % 3);
                    unit.Health = 1;
                }

                state.Bases[1].Health = 1;
                BattleView changed = BattleVisibility.View(state, session.Rules, 0, 0);
                if (!changed.Visible.SetEquals(view.Visible) || changed.Units.Any(unit => unit.Owner == 1))
                {
                    throw new InvalidOperationException("The test accidentally made opponents observable.");
                }

                RenderView(session, changed);
                CaptureImage(camera, Path.Combine(directory, "hidden-b.png"));
                using (SHA256 hash = SHA256.Create())
                {
                    string first = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(Path.Combine(directory, "hidden-a.png")))).Replace("-", "");
                    string second = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(Path.Combine(directory, "hidden-b.png")))).Replace("-", "");
                    if (first != second)
                    {
                        throw new InvalidOperationException("Hidden state changed the rendered frame: " + first + " / " + second);
                    }

                    return new { IdenticalFrames = true, HiddenTerrainFragmentsChanged = geometry.Count, EnemyUnitsChanged = 5,
                        EnemyBaseHealthChanged = true, Sha256 = first };
                }
            }
            finally
            {
                foreach ((Transform transform, Vector3 scale) in geometry)
                {
                    transform.localScale = scale;
                }

                RenderView(session, session.View);
            }
        }

        private static void RenderView(BattleSession session, BattleView view)
        {
            session.GetComponentInChildren<LocalTileHighlightsView>().Render(view);
            session.GetComponentInChildren<LocalActorsView>().Render(view);
            session.GetComponentInChildren<LocalWorldMarkersView>().Render(view);
            Canvas.ForceUpdateCanvases();
        }

        private static async Task<object> Capture(string version, string reviewFolder = "urban-readability", bool focusedVision = false)
        {
            if (!EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("Enter Play mode first.");
            }

            AsyncOperation loading = SceneManager.LoadSceneAsync(GameDefinitions.LocalBattleScenePath);
            while (!loading.isDone)
            {
                await Task.Delay(25);
            }

            BattleSession session = Object.FindAnyObjectByType<BattleSession>();
            BattleConfiguration configuration = Object.Instantiate(session.Configuration);
            configuration.TurnStartSeconds = 0;
            configuration.PhaseIntroSeconds = 0;
            configuration.PlanningSeconds = 120;
            int mapIndex = Array.FindIndex(configuration.Fields, field => AssetDatabase.GetAssetPath(field) ==
                GameDefinitions.MechWorldDataRoot + "Fields/Urban.asset");
            session.Initialize(configuration, new LocalMatchSetup { MapIndex = mapIndex });
            session.Events.AutoDeploy();
            for (int attempt = 0; attempt < 100 && session.Match.Phase != BattlePhase.Planning; attempt++)
            {
                await Task.Delay(30);
            }

            if (session.Match.Phase != BattlePhase.Planning || session.RevealAll)
            {
                throw new InvalidOperationException("Expected normal player vision in Planning.");
            }

            session.Events.Pause();
            foreach (CinemachineBrain brain in Object.FindObjectsByType<CinemachineBrain>(FindObjectsSortMode.None))
            {
                brain.enabled = false;
            }

            foreach (LocalBattleCamera controller in Object.FindObjectsByType<LocalBattleCamera>(FindObjectsSortMode.None))
            {
                controller.enabled = false;
            }

            foreach (Animator animator in session.GetComponentsInChildren<Animator>(true))
            {
                if (animator.isActiveAndEnabled && animator.isInitialized && animator.layerCount > 0 &&
                    animator.HasState(0, Animator.StringToHash(GameDefinitions.ActorIdleState)))
                {
                    animator.Play(GameDefinitions.ActorIdleState, 0, 0);
                    animator.Update(0);
                }

                animator.speed = 0;
            }

            Camera camera = Camera.main;
            camera.orthographic = true;
            camera.fieldOfView = 40;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 250;
            camera.aspect = 1.6f;
            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            Vector3 home = map.Position(session.View.OwnBase.Cell);
            string directory = Path.GetFullPath("../output/" + reviewFolder);
            Directory.CreateDirectory(directory);

            camera.orthographicSize = 11.5f;
            Vector3 target = home + Vector3.forward * 5;
            camera.transform.position = target + new Vector3(0, 26, -27);
            camera.transform.LookAt(target);
            await Task.Delay(120);
            CaptureImage(camera, Path.Combine(directory, version + "-tactical.png"));
            string tactical = Signature(camera, session.View);

            // This second view uses a fixed, synthetic scouting history, never RevealAll.
            MatchState state = session.Match.DebugSnapshot();
            for (int y = 0; y < (focusedVision ? 18 : 23); y++)
            {
                for (int x = 0; x < session.Rules.Width; x++)
                {
                    state.Explored[0].Add(new GridCell(x, y));
                }
            }

            BattleView observed = BattleVisibility.View(state, session.Rules, 0, 0);
            session.GetComponentInChildren<LocalTileHighlightsView>().Render(observed);
            session.GetComponentInChildren<LocalActorsView>().Render(observed);
            session.GetComponentInChildren<LocalWorldMarkersView>().Render(observed);
            camera.orthographicSize = focusedVision ? 16 : 20;
            target = home + Vector3.forward * (focusedVision ? 10 : 13);
            camera.transform.position = target + new Vector3(0, 35, -36.35f);
            camera.transform.LookAt(target);
            await Task.Delay(120);
            CaptureImage(camera, Path.Combine(directory, version + "-vision.png"));
            string vision = Signature(camera, observed);
            string signature = tactical + "\n" + vision;
            File.WriteAllText(Path.Combine(directory, version + "-state.txt"), signature);
            if (version == "after" && signature != File.ReadAllText(Path.Combine(directory, "before-state.txt")))
            {
                throw new InvalidOperationException("Camera, units or observed cells differ from the baseline.");
            }

            Object.Destroy(configuration);
            return new { Version = version, MatchedBaseline = version == "after", VisibleCells = observed.Visible.Count,
                ExploredCells = observed.Explored.Count, Directory = directory };
        }

        private static string Signature(Camera camera, BattleView view)
        {
            return JsonUtility.ToJson(new CaptureState
            {
                Position = camera.transform.position,
                Rotation = camera.transform.rotation,
                Size = camera.orthographicSize,
                Near = camera.nearClipPlane,
                Far = camera.farClipPlane,
                Visible = string.Join(";", view.Visible.OrderBy(cell => cell.Y).ThenBy(cell => cell.X).Select(cell => cell.X + "," + cell.Y)),
                Explored = string.Join(";", view.Explored.OrderBy(cell => cell.Y).ThenBy(cell => cell.X).Select(cell => cell.X + "," + cell.Y)),
                Units = string.Join(";", view.Units.OrderBy(unit => unit.Id).Select(unit => unit.Id + ":" + unit.Cell.X + "," + unit.Cell.Y + ":" + unit.Health))
            });
        }

        [Serializable]
        private sealed class CaptureState
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public float Size;
            public float Near;
            public float Far;
            public string Visible;
            public string Explored;
            public string Units;
        }

        public static void CaptureImage(Camera camera, string path)
        {
            RenderTexture target = RenderTexture.GetTemporary(1600, 1000, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            Texture2D image = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
            try
            {
                UniversalRenderPipeline.SingleCameraRequest request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
            }
        }
    }
}
