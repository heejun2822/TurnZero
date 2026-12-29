using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    public static class MechaUiPreview
    {
        private static string DirectoryPath = Path.GetFullPath("../output/mecha-ui");

        public static Task<object> CaptureReferenceBefore()
        {
            DirectoryPath = Path.GetFullPath("../output/mecha-ui-reference");
            return CaptureBefore();
        }

        public static Task<object> CaptureReferenceAfter()
        {
            DirectoryPath = Path.GetFullPath("../output/mecha-ui-reference");
            return CaptureAfter();
        }

        public static Task<object> CaptureExteriorBefore()
        {
            DirectoryPath = Path.GetFullPath("../output/mecha-ui-exterior");
            return CaptureBefore();
        }

        public static Task<object> CaptureExteriorAfter()
        {
            DirectoryPath = Path.GetFullPath("../output/mecha-ui-exterior");
            return CaptureAfter();
        }

        public static Task<object> CaptureRefinementBefore()
        {
            DirectoryPath = Path.GetFullPath("../output/mecha-ui-refinement");
            return CaptureBefore();
        }

        public static Task<object> CaptureRefinementAfter()
        {
            DirectoryPath = Path.GetFullPath("../output/mecha-ui-refinement");
            return CaptureAfter();
        }

        public static Task<object> CaptureBefore()
        {
            if (File.Exists(Path.Combine(DirectoryPath, "before-battle.png")))
            {
                throw new InvalidOperationException("Preserve the existing baseline.");
            }

            return Capture("before");
        }

        public static Task<object> CaptureAfter()
        {
            return Capture("after");
        }

        public static object ImportTargetHint()
        {
            string[] lines = File.ReadAllLines(GameDefinitions.AssetRoot + "Localization/CSV/Messages.csv");
            string csv = string.Join("\n", lines.Where((line, index) => index == 0 ||
                line.StartsWith("\"message.target_tile\",", StringComparison.Ordinal)));
            UnityEditor.Localization.StringTableCollection collection =
                UnityEditor.Localization.LocalizationEditorSettings.GetStringTableCollection("Messages");
            using (StringReader reader = new StringReader(csv))
            {
                UnityEditor.Localization.Plugins.CSV.Csv.ImportInto(reader, collection, false, null, false);
            }

            foreach (UnityEngine.Localization.Tables.StringTable table in collection.StringTables)
            {
                EditorUtility.SetDirty(table);
                AssetDatabase.SaveAssetIfDirty(table);
            }

            return new
            {
                Korean = ((UnityEngine.Localization.Tables.StringTable)collection.GetTable("ko")).GetEntry("message.target_tile").Value,
                English = ((UnityEngine.Localization.Tables.StringTable)collection.GetTable("en")).GetEntry("message.target_tile").Value
            };
        }

        public static object InspectRefinement()
        {
            LocalBattleHud hud = Object.FindAnyObjectByType<LocalBattleHud>();
            Transform[] nodes = hud.GetComponentsInChildren<Transform>(true);
            Transform Find(string name)
            {
                return nodes.Single(node => node.name == name);
            }

            Rect command = ScreenBounds((RectTransform)Find("Command panel"));
            Rect portrait = ScreenBounds((RectTransform)Find("Selected portrait frame"));
            // Measure the visible X. The transparent hit area extends past the artwork.
            Rect close = VisibleIconBounds(Find("Clear selection").Find("Close icon").GetComponent<Image>());
            Rect health = ScreenBounds((RectTransform)Find("Selected health track"));
            TMP_Text healthText = Find("Selected HP").GetComponent<TMP_Text>();
            healthText.ForceMeshUpdate();
            float inkRight = RectTransformUtility.WorldToScreenPoint(null,
                healthText.transform.TransformPoint(healthText.textBounds.max)).x;
            Rect gauge = ScreenBounds((RectTransform)Find("25 AP slots"));
            Rect divider = ScreenBounds((RectTransform)Find("Resource divider"));
            Rect inventory = ScreenBounds((RectTransform)Find("Inventory slots"));
            Rect ready = ScreenBounds((RectTransform)Find("Ready"));
            Dictionary<string, float> gaps = new Dictionary<string, float>
            {
                ["PortraitTop"] = command.yMax - portrait.yMax,
                ["CloseTop"] = command.yMax - close.yMax,
                ["CloseRight"] = command.xMax - close.xMax,
                ["CloseToHealth"] = close.yMin - health.yMax,
                ["HealthTextToBar"] = health.xMin - inkRight,
                ["GaugeToDivider"] = gauge.yMin - divider.yMax,
                ["DividerToInventory"] = divider.yMin - inventory.yMax,
                ["InventoryToReady"] = inventory.yMin - ready.yMax
            };

            Image[] backdrops = hud.GetComponentsInChildren<Image>(true)
                .Where(image => image.name == "Keycap" || image.name == "Enter keycap" ||
                    image.name == "Stat AP" || image.name == "Stat Phase" || image.name == "Stat Cooldown")
                .ToArray();
            bool backdropsClear = backdrops.Length == 9 && backdrops.All(image => image.color.a == 0) &&
                nodes.All(node => node.name != "Cost band");
            Transform[] stats = new[] { Find("Stat AP"), Find("Stat Phase"), Find("Stat Cooldown") };
            Color common = stats[0].Find("Stat value").GetComponent<TMP_Text>().color;
            bool flatStats = stats.All(stat => stat.Find("Tech frame") == null &&
                stat.Find("Stat value").GetComponent<TMP_Text>().color == common &&
                stat.Find("Stat icon").GetComponent<Image>().color == common);
            Image[] slots = Find("Inventory slots").GetComponentsInChildren<Image>(true)
                .Where(image => image.name.StartsWith("Inventory slot ", StringComparison.Ordinal)).ToArray();
            bool slotsVisible = slots.Length == 8 && slots.All(slot =>
                slot.gameObject.activeInHierarchy &&
                slot.transform.Find("DiagonalCutLayers/Frame")?.GetComponent<Image>() is Image edge &&
                edge.isActiveAndEnabled && edge.sprite.name == "DiagonalCutFrame");
            bool independentRoster = new[] { "Your roster", "Enemy intel" }.All(name =>
                Find(name).GetComponent<Image>().color.a == 0 && !Find(name).GetComponent<Image>().raycastTarget) &&
                hud.GetComponentsInChildren<LocalRosterCard>(true).All(card => card.GetComponent<Image>().color.a > 0.9f);
            bool rosterTextValid = hud.GetComponentsInChildren<LocalRosterCard>(true).All(card =>
            {
                TMP_Text text = card.transform.Find("Health").GetComponent<TMP_Text>();
                return text.textInfo.characterCount > 0 && text.GetParsedText() == text.text;
            });
            float scale = hud.GetComponentInParent<Canvas>().scaleFactor / 1.2f;
            bool spacing = gaps["PortraitTop"] >= 18 * scale && gaps["CloseTop"] >= 18 * scale &&
                Mathf.Abs(gaps["CloseRight"] - gaps["CloseTop"]) <= 1.2f * scale &&
                gaps["CloseToHealth"] >= 8 * scale && gaps["HealthTextToBar"] >= 0 &&
                gaps["HealthTextToBar"] <= 24 * scale && gaps["GaugeToDivider"] >= 12 * scale &&
                gaps["DividerToInventory"] >= 12 * scale && gaps["InventoryToReady"] >= 12 * scale;
            object result = new
            {
                Resolution = new[] { Screen.width, Screen.height },
                BackdropsClear = backdropsClear,
                FlatCommonStats = flatStats,
                EightVisibleFrameSlots = slotsVisible,
                IndependentRoster = independentRoster,
                RosterTextMatchesData = rosterTextValid,
                GapsPixels = gaps,
                SpacingPassed = spacing,
                Passed = backdropsClear && flatStats && slotsVisible && independentRoster && rosterTextValid && spacing
            };
            File.WriteAllText(Path.Combine(DirectoryPath, "after-metrics-" + Screen.width + ".json"),
                JsonConvert.SerializeObject(result, Formatting.Indented));
            if (!backdropsClear || !flatStats || !slotsVisible || !independentRoster || !rosterTextValid || !spacing)
            {
                throw new InvalidOperationException("UI refinement layout inspection failed; inspect the saved metrics and screenshot.");
            }

            return result;
        }

        private static Rect VisibleIconBounds(Image icon)
        {
            Rect rect = ScreenBounds(icon.rectTransform);
            Texture2D texture = new Texture2D(2, 2);
            try
            {
                ImageConversion.LoadImage(texture, File.ReadAllBytes(AssetDatabase.GetAssetPath(icon.sprite)));
                Color32[] pixels = texture.GetPixels32();
                int left = texture.width;
                int bottom = texture.height;
                int right = 0;
                int top = 0;
                for (int i = 0; i < pixels.Length; i++)
                {
                    if (pixels[i].a < 64)
                    {
                        continue;
                    }

                    int x = i % texture.width;
                    int y = i / texture.width;
                    left = Mathf.Min(left, x);
                    bottom = Mathf.Min(bottom, y);
                    right = Mathf.Max(right, x + 1);
                    top = Mathf.Max(top, y + 1);
                }

                if (right <= left || top <= bottom)
                {
                    throw new InvalidOperationException("Empty HUD icon: " + icon.name);
                }

                return Rect.MinMaxRect(
                    rect.xMin + rect.width * left / texture.width,
                    rect.yMin + rect.height * bottom / texture.height,
                    rect.xMin + rect.width * right / texture.width,
                    rect.yMin + rect.height * top / texture.height);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static Rect ScreenBounds(RectTransform rect)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners.Min(point => point.x), corners.Min(point => point.y),
                corners.Max(point => point.x), corners.Max(point => point.y));
        }

        private static void InspectReference()
        {
            InspectRefinement();
            LocalBattleHud hud = Object.FindAnyObjectByType<LocalBattleHud>();
            LocalRosterCard[] cards = hud.GetComponentsInChildren<LocalRosterCard>(true);
            LocalRosterCard[] own = cards.Where(card => card.name.StartsWith("Own", StringComparison.Ordinal)).OrderBy(card => card.name).ToArray();
            LocalRosterCard[] enemy = cards.Where(card => card.name.StartsWith("Enemy", StringComparison.Ordinal)).OrderBy(card => card.name).ToArray();
            Rect reference = ScreenBounds((RectTransform)enemy[0].transform);
            bool consistent = true;
            foreach (LocalRosterCard card in cards)
            {
                Rect bounds = ScreenBounds((RectTransform)card.transform);
                consistent &= Mathf.Abs(bounds.width - reference.width) < 0.1f;
                foreach (string name in new[] { "Portrait", "Health", "Health track" })
                {
                    Rect part = ScreenBounds((RectTransform)card.transform.Find(name));
                    Rect template = ScreenBounds((RectTransform)enemy[0].transform.Find(name));
                    consistent &= Vector2.Distance(part.size, template.size) < 0.1f;
                    consistent &= bounds.Contains(part.min) && bounds.Contains(part.max);
                }
                TMP_Text health = card.transform.Find("Health").GetComponent<TMP_Text>();
                health.ForceMeshUpdate();
                consistent &= health.textInfo.characterCount > 0 && health.GetParsedText() == health.text;
            }

            Rect ownBounds = ScreenBounds((RectTransform)own[0].transform);
            Rect ready = ScreenBounds((RectTransform)hud.GetComponentsInChildren<Button>(true).Single(button => button.name == "Ready").transform);
            Rect controls = ScreenBounds((RectTransform)hud.GetComponentsInChildren<Button>(true).Single(button => button.name == "Controls").transform);
            bool square = Mathf.Abs(controls.width - controls.height) < 0.1f && Mathf.Abs(controls.height - ready.height) < 0.1f;
            float[] ownGaps = own.Zip(own.Skip(1), (left, right) =>
                ScreenBounds((RectTransform)right.transform).xMin - ScreenBounds((RectTransform)left.transform).xMax).ToArray();
            float[] enemyGaps = enemy.Zip(enemy.Skip(1), (left, right) =>
                ScreenBounds((RectTransform)right.transform).xMin - ScreenBounds((RectTransform)left.transform).xMax).ToArray();
            bool spacing = ownGaps.Min() > 0 && ownGaps.Max() - ownGaps.Min() < 0.1f &&
                enemyGaps.Max() - enemyGaps.Min() < 0.1f && Mathf.Abs(ownGaps[0] - enemyGaps[0]) < 0.1f;
            bool passed = consistent && square && spacing && ownBounds.height > reference.height;
            object result = new
            {
                Resolution = new[] { Screen.width, Screen.height },
                MatchedPortraitAndHealthSizes = consistent,
                OwnCard = new[] { ownBounds.width, ownBounds.height },
                EnemyCard = new[] { reference.width, reference.height },
                SettingsButton = new[] { controls.width, controls.height },
                ReadyHeight = ready.height,
                OwnCardGaps = ownGaps,
                EnemyCardGaps = enemyGaps,
                Passed = passed
            };
            File.WriteAllText(Path.Combine(DirectoryPath, "proportions-" + Screen.width + ".json"),
                JsonConvert.SerializeObject(result, Formatting.Indented));
            if (!passed)
            {
                throw new InvalidOperationException("Reference UI proportions or readable health text failed inspection.");
            }
        }

        private static async Task<object> Capture(string version)
        {
            if (!EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("Enter Play mode first.");
            }

            Directory.CreateDirectory(DirectoryPath);
            Application.runInBackground = true;
            await LocalizationSettings.InitializationOperation.Task;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("ko");
            await Load(GameDefinitions.LocalLobbyScenePath);
            LocalLobbySession lobby = Object.FindAnyObjectByType<LocalLobbySession>();
            int urban = Array.FindIndex(lobby.Configuration.Fields,
                field => AssetDatabase.GetAssetPath(field) == GameDefinitions.MechWorldDataRoot + "Fields/Urban.asset");
            lobby.SetField(urban);
            await Resolution(1920, 1080);
            await Screenshot(version + "-lobby.png");
            await Resolution(1280, 720);
            await Screenshot(version + "-lobby-720.png");

            await Load(GameDefinitions.LocalBattleScenePath);
            BattleSession session = Object.FindAnyObjectByType<BattleSession>();
            BattleConfiguration configuration = Object.Instantiate(session.Configuration);
            configuration.TurnStartSeconds = 0;
            configuration.PhaseIntroSeconds = 0;
            configuration.PlanningSeconds = 120;
            session.Initialize(configuration, new LocalMatchSetup { MapIndex = urban });
            session.Events.AutoDeploy();
            for (int attempt = 0; attempt < 150 && session.Match.Phase != BattlePhase.Planning; attempt++)
            {
                await Task.Delay(25);
            }

            if (session.Match.Phase != BattlePhase.Planning || session.RevealAll)
            {
                throw new InvalidOperationException("Expected a normally observed planning phase.");
            }

            session.Events.Pause();
            session.enabled = false;
            foreach (CinemachineBrain brain in Object.FindObjectsByType<CinemachineBrain>(FindObjectsSortMode.None))
            {
                brain.enabled = false;
            }

            foreach (LocalBattleCamera rig in Object.FindObjectsByType<LocalBattleCamera>(FindObjectsSortMode.None))
            {
                rig.enabled = false;
            }

            MatchState state = session.Match.DebugSnapshot();
            state.Turn = 8;
            state.Memory[0].Clear();
            foreach (BattleUnit enemy in state.Units.Where(unit => unit.Owner == 1))
            {
                enemy.Cell = new GridCell(3 + enemy.Slot * 3, 24);
            }

            BattleView initial = BattleVisibility.View(state, session.Rules, 0, 0);
            for (int index = 0; index < 3; index++)
            {
                GridCell desired = new GridCell(5 + index * 4, 14);
                GridCell cell = Enumerable.Range(12, 6).SelectMany(y => Enumerable.Range(3, 15)
                    .Select(x => new GridCell(x, y)))
                    .Where(candidate => !initial.Visible.Contains(candidate) && session.Rules.TerrainAt(candidate) == TerrainKind.Ground)
                    .OrderBy(candidate => candidate.Distance(desired)).ThenBy(candidate => candidate.Y).ThenBy(candidate => candidate.X).First();
                BattleUnit observed = state.Units.Single(unit => unit.Id == 6 + index).Copy();
                observed.Cell = cell;
                state.Memory[0][observed.Id] = new UnitObservation { Unit = observed, Turn = 7 - index * 2 };
            }

            GridCell live = initial.Visible.Where(cell => session.Rules.TerrainAt(cell) == TerrainKind.Ground &&
                state.Units.All(unit => unit.Owner != 0 || unit.Cell != cell))
                .OrderBy(cell => cell.Distance(new GridCell(12, 12))).ThenBy(cell => cell.X).First();
            state.Units.Single(unit => unit.Id == 10).Cell = live;
            for (int y = 0; y < 19; y++)
            {
                for (int x = 0; x < session.Rules.Width; x++)
                {
                    state.Explored[0].Add(new GridCell(x, y));
                }
            }

            BattleView view = BattleVisibility.View(state, session.Rules, 0, 0);
            typeof(BattleSession).GetField("cachedView", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(session, view);
            session.Events.Select(1);
            session.Events.SetAction(BattleAction.Move);
            Camera camera = Camera.main;
            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            Vector3 target = map.Position(new GridCell(12, 11));
            camera.orthographic = true;
            camera.orthographicSize = 13.5f;
            camera.transform.position = target + new Vector3(0, 26, -27);
            camera.transform.LookAt(target);
            foreach (Animator animator in session.GetComponentsInChildren<Animator>(true))
            {
                if (animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
                {
                    animator.Play(0, 0, 0);
                    animator.Update(0);
                }

                animator.speed = 0;
            }

            await Resolution(1920, 1080);
            Render(session, view);
            await Task.Delay(100);
            string signature = JsonConvert.SerializeObject(new
            {
                Position = new[] { camera.transform.position.x, camera.transform.position.y, camera.transform.position.z },
                Rotation = new[] { camera.transform.eulerAngles.x, camera.transform.eulerAngles.y, camera.transform.eulerAngles.z },
                camera.orthographicSize,
                Units = string.Join(";", view.Units.Select(unit => unit.Id + ":" + unit.Cell + ":" + unit.Health)),
                Memories = string.Join(";", view.LastSeen.Select(seen => seen.Unit.Id + ":" + seen.Unit.Cell + ":" + seen.Turn)),
                Visible = string.Join(";", view.Visible.OrderBy(cell => cell.Y).ThenBy(cell => cell.X))
            });
            File.WriteAllText(Path.Combine(DirectoryPath, version + "-state.json"), signature);
            if (version == "after" && signature != File.ReadAllText(Path.Combine(DirectoryPath, "before-state.json")))
            {
                throw new InvalidOperationException("Camera or public observations differ from the baseline.");
            }

            await Screenshot(version + "-battle.png");
            if (version == "after" && DirectoryPath.EndsWith("mecha-ui-reference", StringComparison.Ordinal))
            {
                InspectReference();
            }
            if (version == "after" && DirectoryPath.EndsWith("mecha-ui-refinement", StringComparison.Ordinal))
            {
                InspectRefinement();
            }

            WorldImage(camera, version + "-world.png");
            await Resolution(1280, 720);
            Render(session, view);
            await Screenshot(version + "-battle-720.png");
            if (version == "after" && DirectoryPath.EndsWith("mecha-ui-reference", StringComparison.Ordinal))
            {
                InspectReference();
            }
            if (version == "after" && DirectoryPath.EndsWith("mecha-ui-refinement", StringComparison.Ordinal))
            {
                InspectRefinement();
            }

            await Resolution(1920, 1080);
            session.Events.ClearSelection();
            await Screenshot(version + "-unselected.png");
            session.Events.Select(1);
            session.Events.SetAction(BattleAction.Move);
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("en");
            await Task.Delay(250);
            Render(session, view);
            await Screenshot(version + "-battle-en.png");
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("ko");
            Render(session, view);
            return new { Version = version, RevealAll = session.RevealAll, Remembered = view.LastSeen.Count, Width = Screen.width, Height = Screen.height };
        }

        private static async Task Load(string path)
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(path);
            while (!operation.isDone || LocalSceneFlow.IsLoading)
            {
                await Task.Delay(25);
            }

            await Task.Delay(250);
        }

        private static async Task Resolution(int width, int height)
        {
            PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, "TurnZero UI review");
            await Task.Delay(200);
            Canvas.ForceUpdateCanvases();
            LocalHudLayout layout = Object.FindAnyObjectByType<LocalHudLayout>();
            if (layout != null)
            {
                layout.RefreshLayout();
            }
        }

        private static void Render(BattleSession session, BattleView view)
        {
            session.Events.Refresh();
            session.GetComponentInChildren<LocalBattleHud>().SendMessage("Render");
            Canvas.ForceUpdateCanvases();
        }

        private static async Task Screenshot(string name)
        {
            string path = Path.Combine(DirectoryPath, name);
            DateTime started = DateTime.UtcNow;
            ScreenCapture.CaptureScreenshot(path);
            for (int attempt = 0; attempt < 150; attempt++)
            {
                await Task.Delay(50);
                if (File.Exists(path) && File.GetLastWriteTimeUtc(path) >= started)
                {
                    return;
                }
            }

            throw new TimeoutException("GameView screenshot was not written: " + name);
        }

        private static void WorldImage(Camera camera, string name)
        {
            RenderTexture target = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            Texture2D image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(DirectoryPath, name), image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
            }
        }
    }
}
