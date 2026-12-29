using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using TurnZero;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    public static class EnemyMemoryPreview
    {
        private static string DirectoryPath = Path.GetFullPath("../output/enemy-memory");
        private static bool captureSizing;

        public static Task<object> CaptureSizeBefore()
        {
            DirectoryPath = Path.GetFullPath("../output/status-bar-size");
            captureSizing = true;
            return CaptureBefore();
        }

        public static Task<object> CaptureSizeAfter()
        {
            DirectoryPath = Path.GetFullPath("../output/status-bar-size");
            captureSizing = true;
            return CaptureAfter();
        }

        public static Task<object> CaptureBefore()
        {
            if (File.Exists(Path.Combine(DirectoryPath, "before-state.txt")))
            {
                throw new InvalidOperationException("Preserve the enemy memory baseline.");
            }

            return Capture("before");
        }

        public static Task<object> CaptureAfter()
        {
            return Capture("after");
        }

        private static async Task<object> Capture(string version)
        {
            if (!EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("Enter Play mode first.");
            }

            Application.runInBackground = true;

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
            int mapIndex = Array.FindIndex(configuration.Fields,
                field => AssetDatabase.GetAssetPath(field) == GameDefinitions.MechWorldDataRoot + "Fields/Urban.asset");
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
            session.Events.ClearSelection();
            session.enabled = false;
            foreach (CinemachineBrain brain in Object.FindObjectsByType<CinemachineBrain>(FindObjectsSortMode.None))
            {
                brain.enabled = false;
            }

            foreach (LocalBattleCamera controller in Object.FindObjectsByType<LocalBattleCamera>(FindObjectsSortMode.None))
            {
                controller.enabled = false;
            }

            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            MatchState state = session.Match.DebugSnapshot();
            state.Turn = 8;
            state.Memory[0].Clear();
            foreach (BattleUnit enemy in state.Units.Where(unit => unit.Owner == 1))
            {
                enemy.Cell = new GridCell(3 + enemy.Slot * 3, 24);
            }

            BattleView initial = BattleVisibility.View(state, session.Rules, 0, 0);
            List<GridCell> used = new List<GridCell>();
            int[] ages = { 1, 3, 7 };
            for (int index = 0; index < ages.Length; index++)
            {
                GridCell desired = new GridCell(6 + index * 4, 15);
                GridCell cell = Enumerable.Range(13, 5).SelectMany(y => Enumerable.Range(4, 13)
                    .Select(x => new GridCell(x, y)))
                    .Where(candidate => !initial.Visible.Contains(candidate) &&
                        session.Rules.TerrainAt(candidate) == TerrainKind.Ground &&
                        used.All(other => other.Distance(candidate) >= 3))
                    .OrderBy(candidate => candidate.Distance(desired)).ThenBy(candidate => candidate.Y).ThenBy(candidate => candidate.X).First();
                used.Add(cell);
                BattleUnit observed = state.Units.Single(unit => unit.Id == 6 + index).Copy();
                observed.Cell = cell;
                observed.Health = Math.Max(1, observed.Health - index * 2);
                state.Memory[0][observed.Id] = new UnitObservation { Unit = observed, Turn = state.Turn - ages[index] };
            }

            GridCell liveCell = initial.Visible.Where(cell => session.Rules.TerrainAt(cell) == TerrainKind.Ground &&
                state.Units.All(unit => unit.Owner != 0 || unit.Cell != cell))
                .OrderBy(cell => cell.Distance(new GridCell(12, 12))).ThenBy(cell => cell.X).First();
            state.Units.Single(unit => unit.Id == 10).Cell = liveCell;
            for (int y = 0; y < 19; y++)
            {
                for (int x = 0; x < session.Rules.Width; x++)
                {
                    state.Explored[0].Add(new GridCell(x, y));
                }
            }

            BattleView view = BattleVisibility.View(state, session.Rules, 0, 0);
            if (view.LastSeen.Count != 3 || view.FindUnit(10) == null || view.FindUnit(9) != null)
            {
                throw new InvalidOperationException("The comparison needs three remembered enemies, one visible enemy and one never observed enemy.");
            }

            Render(session, view);
            foreach (Animator animator in session.GetComponentsInChildren<Animator>(true))
            {
                animator.speed = 0;
            }

            Camera camera = Camera.main;
            camera.orthographic = true;
            camera.orthographicSize = 12.5f;
            camera.aspect = 1.6f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 250;
            Vector3 target = map.Position(new GridCell(10, 14));
            camera.transform.position = target + new Vector3(0, 26, -27);
            camera.transform.LookAt(target);
            await Task.Delay(160);
            Render(session, view);
            LocalActorView[] displayed = session.GetComponentsInChildren<LocalActorView>();
            if (displayed.Count(actor => actor.name.StartsWith("Last seen")) != 3 ||
                !displayed.Any(actor => actor.name == "Entity 10"))
            {
                throw new InvalidOperationException("The capture no longer displays the requested observation fixture.");
            }

            Directory.CreateDirectory(DirectoryPath);
            string signature = JsonUtility.ToJson(new CaptureState
            {
                Position = camera.transform.position, Rotation = camera.transform.rotation, Size = camera.orthographicSize,
                Units = string.Join(";", view.Units.OrderBy(unit => unit.Id).Select(unit => unit.Id + ":" + unit.Cell + ":" + unit.Health)),
                Memory = string.Join(";", view.LastSeen.OrderBy(seen => seen.Unit.Id).Select(seen => seen.Unit.Id + ":" + seen.Unit.Cell + ":" + seen.Unit.Health + ":" + seen.Turn)),
                Visible = string.Join(";", view.Visible.OrderBy(cell => cell.Y).ThenBy(cell => cell.X))
            });
            File.WriteAllText(Path.Combine(DirectoryPath, version + "-state.txt"), signature);
            if (version == "after" && signature != File.ReadAllText(Path.Combine(DirectoryPath, "before-state.txt")))
            {
                throw new InvalidOperationException("Camera or public observation differs from the baseline.");
            }

            CaptureImage(camera, version + "-tactical.png");
            if (captureSizing)
            {
                CaptureSizing(session, view, camera, version);
            }
            if (version == "after")
            {
                SetSilhouette(session, 0);
                CaptureImage(camera, "bar-only.png");
                SetSilhouette(session, 1);
                CaptureImage(camera, "bar-and-silhouette.png");
                camera.orthographicSize = 8;
                Render(session, view);
                CaptureImage(camera, "after-detail.png");
                camera.orthographicSize = 19;
                Render(session, view);
                CaptureImage(camera, "after-zoomout.png");
                camera.orthographicSize = 12.5f;
                Render(session, view);
                Locale locale = LocalizationSettings.SelectedLocale;
                try
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier("en"));
                    await Task.Delay(180);
                    Render(session, view);
                    await Task.Delay(80);
                    Render(session, view);
                    CaptureImage(camera, "after-en.png");
                }
                finally
                {
                    LocalizationSettings.SelectedLocale = locale;
                    await Task.Delay(180);
                    Render(session, view);
                }

                CaptureImage(camera, "hidden-a.png");
                foreach (BattleUnit enemy in state.Units.Where(unit => unit.Owner == 1 && unit.Id != 10))
                {
                    enemy.Cell = new GridCell(1 + enemy.Slot * 3, 27);
                    enemy.Health = 1;
                }

                BattleView changed = BattleVisibility.View(state, session.Rules, 0, 0);
                Render(session, changed);
                CaptureImage(camera, "hidden-b.png");
                using (SHA256 hash = SHA256.Create())
                {
                    byte[] first = hash.ComputeHash(File.ReadAllBytes(Path.Combine(DirectoryPath, "hidden-a.png")));
                    byte[] second = hash.ComputeHash(File.ReadAllBytes(Path.Combine(DirectoryPath, "hidden-b.png")));
                    if (!first.SequenceEqual(second))
                    {
                        throw new InvalidOperationException("Hidden enemy state changed the remembered display.");
                    }
                }

                Render(session, view);
            }

            Object.Destroy(configuration);
            return new { Version = version, MatchedBaseline = version == "after", RememberedEnemies = view.LastSeen.Count,
                VisibleEnemy = 10, NeverObservedEnemy = 9, HiddenStateFramesIdentical = version == "after", RevealAll = session.RevealAll };
        }

        private static void Render(BattleSession session, BattleView view)
        {
            session.GetComponentInChildren<LocalTileHighlightsView>().Render(view);
            session.GetComponentInChildren<LocalActorsView>().Render(view);
            session.GetComponentInChildren<LocalWorldMarkersView>().Render(view);
            foreach (LocalActorView actor in session.GetComponentsInChildren<LocalActorView>())
            {
                actor.SendMessage("LateUpdate");
            }

            foreach (LocalActorHealthView bar in session.GetComponentsInChildren<LocalActorHealthView>())
            {
                bar.SendMessage("LateUpdate");
            }

            Canvas.ForceUpdateCanvases();
            foreach (MonoBehaviour layout in session.GetComponentsInChildren<MonoBehaviour>()
                .Where(component => component.GetType().Name == "LocalActorStatusLayout"))
            {
                layout.SendMessage("LateUpdate");
            }
        }

        private static void CaptureSizing(BattleSession session, BattleView view, Camera camera, string version)
        {
            List<BarCase> cases = new List<BarCase>();
            List<BattleUnit> originalUnits = view.Units;
            List<UnitObservation> originalMemory = view.LastSeen;
            float originalSize = camera.orthographicSize;
            void Record(string name)
            {
                Render(session, view);
                CaptureImage(camera, version + "-" + name + ".png");
                List<BarMeasure> bars = new List<BarMeasure>();
                Vector3[] corners = new Vector3[4];
                foreach (LocalActorView actor in session.GetComponentsInChildren<LocalActorView>()
                    .Where(actor => actor.EntityId < GameDefinitions.FirstBaseId))
                {
                    Transform bar = actor.transform.Find("World HP");
                    if (!bar.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
                    Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
                    foreach (RectTransform rect in new[] { (RectTransform)bar, (RectTransform)bar.Find("Slot frame"),
                        (RectTransform)bar.Find("Memory state") })
                    {
                        if (rect == null || !rect.gameObject.activeInHierarchy)
                        {
                            continue;
                        }

                        rect.GetWorldCorners(corners);
                        foreach (Vector3 corner in corners)
                        {
                            Vector3 point = camera.WorldToViewportPoint(corner);
                            Vector2 pixel = new Vector2(point.x * 1600, point.y * 1000);
                            minimum = Vector2.Min(minimum, pixel);
                            maximum = Vector2.Max(maximum, pixel);
                        }
                    }

                    TMPro.TMP_Text number = bar.Find("Slot frame/Slot face/Slot number").GetComponent<TMPro.TMP_Text>();
                    TMPro.TMP_Text age = bar.Find("Memory state/Memory face/Memory age").GetComponent<TMPro.TMP_Text>();
                    float pixelsPerUnit = 1000 / (camera.orthographicSize * 2);
                    bool memory = bar.Find("Memory state").gameObject.activeInHierarchy;
                    bars.Add(new BarMeasure { Id = actor.EntityId, Memory = memory,
                        Bounds = Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y),
                        NumberPixels = number.fontSize * number.transform.lossyScale.y * pixelsPerUnit,
                        AgePixels = memory ? age.fontSize * age.transform.lossyScale.y * pixelsPerUnit : 0 });
                }

                int overlaps = 0;
                for (int first = 0; first < bars.Count; first++)
                {
                    for (int second = first + 1; second < bars.Count; second++)
                    {
                        if (bars[first].Bounds.Overlaps(bars[second].Bounds))
                        {
                            overlaps++;
                        }
                    }
                }

                cases.Add(new BarCase { Name = name, Zoom = camera.orthographicSize, Overlaps = overlaps, Bars = bars.ToArray() });
            }

            try
            {
                Record("normal");
                camera.orthographicSize = 24;
                Record("zoom24");
                camera.orthographicSize = 30;
                Record("zoom30");
                GridCell stackCell = originalMemory[1].Unit.Cell;
                view.Units = originalUnits.Where(unit => unit.Owner == view.Player).Select(unit => unit.Copy()).ToList();
                view.Units[0].Cell = stackCell;
                view.LastSeen = Enumerable.Range(6, 5).Select(id => new UnitObservation
                {
                    Unit = new BattleUnit { Id = id, Owner = 1, Slot = id - 6, Placed = true, Health = 1, Cell = stackCell },
                    Turn = view.Turn - (id - 5)
                }).ToList();
                camera.orthographicSize = 24;
                Record("memory-stack5");
                view.LastSeen = new List<UnitObservation>();
                foreach (BattleUnit unit in view.Units)
                {
                    unit.Cell = stackCell;
                }

                Record("live-stack5");
            }
            finally
            {
                view.Units = originalUnits;
                view.LastSeen = originalMemory;
                camera.orthographicSize = originalSize;
                Render(session, view);
            }

            string metrics = Newtonsoft.Json.JsonConvert.SerializeObject(new
            {
                Cases = cases.Select(sample => new
                {
                    sample.Name,
                    sample.Zoom,
                    sample.Overlaps,
                    Bars = sample.Bars.Select(bar => new
                    {
                        bar.Id,
                        bar.Memory,
                        Bounds = new { bar.Bounds.x, bar.Bounds.y, bar.Bounds.width, bar.Bounds.height },
                        bar.NumberPixels,
                        bar.AgePixels
                    }).ToArray()
                }).ToArray()
            }, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(Path.Combine(DirectoryPath, version + "-metrics.json"), metrics);
        }

        private static void SetSilhouette(BattleSession session, float value)
        {
            foreach (LocalActorView ghost in session.GetComponentsInChildren<LocalActorView>(true).Where(actor => actor.name.StartsWith("Last seen")))
            {
                foreach (Renderer renderer in ghost.transform.Find("Model").GetComponentsInChildren<Renderer>(true))
                {
                    MaterialPropertyBlock properties = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(properties);
                    properties.SetFloat("_MemorySilhouette", value);
                    renderer.SetPropertyBlock(properties);
                }
            }
        }

        private static void CaptureImage(Camera camera, string file)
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
                File.WriteAllBytes(Path.Combine(DirectoryPath, file), image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
            }
        }

        [Serializable]
        private sealed class BarMeasure
        {
            public int Id;
            public bool Memory;
            public Rect Bounds;
            public float NumberPixels;
            public float AgePixels;
        }

        [Serializable]
        private sealed class BarCase
        {
            public string Name;
            public float Zoom;
            public int Overlaps;
            public BarMeasure[] Bars;
        }

        [Serializable]
        private sealed class CaptureState
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public float Size;
            public string Units;
            public string Memory;
            public string Visible;
        }
    }
}
