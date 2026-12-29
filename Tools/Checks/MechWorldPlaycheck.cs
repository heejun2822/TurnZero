using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    public static class MechWorldPlaycheck
    {
        public static void FocusGameView()
        {
            PlayModeWindow.SetCustomRenderingResolution(1600, 1000, "Mech World review");
            EditorWindow view = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView, UnityEditor"));
            view.Show();
            view.Focus();
        }

        public static async Task ShowLobby()
        {
            AsyncOperation loading = SceneManager.LoadSceneAsync(GameDefinitions.LocalLobbyScenePath);
            while (!loading.isDone)
            {
                await Task.Delay(30);
            }

            FocusGameView();
        }

        public static async Task<object> Run()
        {
            if (!EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("Enter Play mode before this check.");
            }

            List<object> results = new List<object>();
            string output = Path.GetFullPath("../output/mech-world");
            foreach (string theme in MechWorldFieldAuthoring.Themes)
            {
                AsyncOperation loading = SceneManager.LoadSceneAsync(GameDefinitions.LocalBattleScenePath);
                while (!loading.isDone)
                {
                    await Task.Delay(30);
                }

                BattleSession session = Object.FindAnyObjectByType<BattleSession>();
                BattleConfiguration configuration = Object.Instantiate(session.Configuration);
                configuration.TurnStartSeconds = 0;
                configuration.PhaseIntroSeconds = 0;
                configuration.PlanningSeconds = 120;
                int index = Array.FindIndex(configuration.Fields, field =>
                    AssetDatabase.GetAssetPath(field) == GameDefinitions.MechWorldDataRoot + "Fields/" + theme + ".asset");
                session.Initialize(configuration, new LocalMatchSetup { MapIndex = index });
                session.Events.AutoDeploy();
                await Task.Delay(500);
                session.Events.Pause();
                LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
                FieldEnvironmentLighting lighting = session.GetComponentInChildren<FieldEnvironmentLighting>();
                if (session.Match.Phase != BattlePhase.Planning || map.Tiles.Length != 600 ||
                    session.Match.DebugSnapshot().Units.Count != 10 || lighting == null ||
                    lighting.Key.shadows != LightShadows.Soft || RenderSettings.customReflectionTexture != lighting.Profile.Reflection)
                {
                    throw new InvalidOperationException(theme + " failed deployment, terrain, or lighting checks.");
                }

                Camera camera = Camera.main;
                LocalActorView home = session.GetComponentInChildren<LocalActorsView>().FindActor(GameDefinitions.FirstBaseId);
                Vector3 screen = camera.WorldToScreenPoint(home.transform.position + Vector3.up * 2.2f);
                Physics.SyncTransforms();
                if (!session.GetComponentInChildren<LocalBattleWorld>().TryCell(camera, screen, out GridCell picked) || picked != home.Cell)
                {
                    throw new InvalidOperationException(theme + " base geometry does not pick its owning cell.");
                }

                Capture(camera, Path.Combine(output, theme + "-game.png"));
                results.Add(new
                {
                    Theme = theme,
                    Phase = session.Match.Phase.ToString(),
                    Tiles = map.Tiles.Length,
                    Units = session.Match.DebugSnapshot().Units.Count,
                    Environment = lighting.Profile.name,
                    KeyIntensity = lighting.Key.intensity,
                    CameraPostProcessing = camera.GetUniversalAdditionalCameraData().renderPostProcessing,
                    BasePicking = true,
                    ActiveRenderers = session.GetComponentsInChildren<Renderer>().Count(renderer => renderer.enabled)
                });
                Object.Destroy(configuration);
            }

            return results;
        }

        private static void Capture(Camera camera, string path)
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
