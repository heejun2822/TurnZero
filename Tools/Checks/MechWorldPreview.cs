using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    public static class MechWorldPreview
    {
        public static Task CapturePropsOnly()
        {
            return CaptureProps(Path.GetFullPath("../output/mech-world"));
        }

        public static Task CaptureOrganicProps()
        {
            return CaptureProps(Path.GetFullPath("../output/organic-urban"));
        }

        public static Task CaptureOrganicStamps()
        {
            return CaptureStamps("Urban", Path.GetFullPath("../output/organic-urban"));
        }

        public static async Task<object> CaptureAll()
        {
            string directory = Path.GetFullPath("../output/mech-world");
            Directory.CreateDirectory(directory);
            foreach (string theme in MechWorldFieldAuthoring.Themes)
            {
                await Capture(theme, false, directory);
                await Capture(theme, true, directory);
                await CaptureStamps(theme, directory);
            }

            await CaptureProps(directory);
            InstallThumbnails();
            return new { Directory = directory, Images = Directory.GetFiles(directory, "*.png") };
        }

        private static async Task CaptureStamps(string theme, string directory)
        {
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = Application.isPlaying ? SceneManager.CreateScene(theme + " connected stamp review") :
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            FieldEnvironmentLighting lighting = null;
            try
            {
                GameObject root = new GameObject("Connected stamp review");
                GameObject backdrop = (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.MechWorldArtRoot + "Prefabs/Backdrops/" + theme + ".prefab"), root.transform);
                lighting = backdrop.GetComponent<FieldEnvironmentLighting>();
                string[] shapes = { "Domino", "L3", "Plus5" };
                for (int index = 0; index < shapes.Length; index++)
                {
                    foreach (TerrainKind kind in new[] { TerrainKind.Wall, TerrainKind.LowObstacle })
                    {
                        TerrainStampDefinition stamp = MechWorldFieldAuthoring.Stamp(theme, kind, shapes[index]);
                        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(stamp.CompleteModel, root.transform);
                        Vector2 center = Vector2.zero;
                        foreach (Vector2Int cell in stamp.Cells)
                        {
                            center += cell;
                        }

                        center /= stamp.Cells.Length;
                        model.transform.localPosition = new Vector3((index - 1) * 11 - center.x * 3, 0,
                            (kind == TerrainKind.Wall ? 4 : -6) - center.y * 3);
                    }
                }

                BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
                GameObject actor = (GameObject)PrefabUtility.InstantiatePrefab(configuration.Characters[0].Model, root.transform);
                actor.transform.localPosition = new Vector3(3, 0, -1);
                Prepare(root);
                lighting.Apply();
                Camera camera = Camera(root.transform, scene);
                camera.orthographic = true;
                camera.orthographicSize = 15;
                camera.transform.position = new Vector3(17, 25, -32);
                camera.transform.LookAt(Vector3.zero);
                await Task.Delay(250);
                Render(camera, Path.Combine(directory, theme + "-stamps.png"));
            }
            finally
            {
                if (lighting != null)
                {
                    lighting.Restore();
                }

                SceneManager.SetActiveScene(previous);
                if (Application.isPlaying)
                {
                    AsyncOperation unloading = SceneManager.UnloadSceneAsync(scene);
                    while (!unloading.isDone)
                    {
                        await Task.Delay(30);
                    }
                }
                else
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        public static void InstallThumbnails()
        {
            string directory = Path.GetFullPath("../output/mech-world");
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            foreach (string theme in MechWorldFieldAuthoring.Themes)
            {
                int index = Array.FindIndex(configuration.Fields, field => AssetDatabase.GetAssetPath(field) ==
                    GameDefinitions.MechWorldDataRoot + "Fields/" + theme + ".asset");
                string thumbnail = GameDefinitions.AssetRoot + "Art/UI/FieldPreviews/Field-" + (index + 1) + ".png";
                File.Copy(Path.Combine(directory, theme + "-overview.png"), thumbnail, true);
                AssetDatabase.ImportAsset(thumbnail);
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(thumbnail);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.maxTextureSize = 512;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            LocalSceneAuthoring.UpdateLobbyFields(configuration);
        }

        private static async Task Capture(string theme, bool detail, string directory)
        {
            Scene previousScene = SceneManager.GetActiveScene();
            Scene scene = Application.isPlaying ? SceneManager.CreateScene("Mech world review") :
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            FieldEnvironmentLighting lighting = null;
            try
            {
                GameObject root = new GameObject("Mech world review");
                SceneManager.MoveGameObjectToScene(root, scene);
                FieldDefinition field = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.MechWorldDataRoot + "Fields/" + theme + ".asset");
                GameObject terrain = (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.MechWorldArtRoot + "Prefabs/" + theme + "Terrain.prefab"), root.transform);
                terrain.transform.localPosition = new Vector3(-field.Width * field.TileSpacing / 2, 0,
                    -(field.HomeHeight * 2 + field.NeutralHeight) * field.TileSpacing / 2);
                foreach (LocalTileView tile in terrain.GetComponentsInChildren<LocalTileView>(true))
                {
                    TerrainKind kind = tile.GetComponent<FieldTerrainCell>().Kind;
                    tile.Render(field.Ground, Sight.Visible, null, kind, field.Appearance.Deck,
                        kind == TerrainKind.Wall ? field.Appearance.Wall : field.Appearance.LowObstacle, field.Appearance.DeckMaterial);
                }

                GameObject backdrop = (GameObject)PrefabUtility.InstantiatePrefab(field.Appearance.Backdrop, root.transform);
                lighting = backdrop.GetComponent<FieldEnvironmentLighting>();
                BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
                for (int index = 0; index < configuration.Characters.Length; index++)
                {
                    GameObject actor = (GameObject)PrefabUtility.InstantiatePrefab(configuration.Characters[index].Model, root.transform);
                    actor.transform.localPosition = new Vector3(-4.5f + index * 3, 0, -4.5f);
                    actor.transform.localRotation = Quaternion.Euler(0, 180, 0);
                }

                string[] props = { "CommandFoundry", "PortalEntrance", "SensorMast", "SalvageCrate", "ReactorModule" };
                for (int index = 0; index < props.Length; index++)
                {
                    GameObject prop = (GameObject)PrefabUtility.InstantiatePrefab(MechWorldPropAuthoring.Load(props[index]), root.transform);
                    prop.transform.localPosition = new Vector3(-7.5f + index * 4.5f, 0, 1.5f);
                }

                Prepare(root);
                lighting.Apply();
                Camera camera = Camera(root.transform, scene);
                camera.orthographic = true;
                camera.orthographicSize = detail ? 14 : 66;
                camera.transform.position = detail ? new Vector3(17, 18, -25) : new Vector3(76, 105, -105);
                camera.transform.LookAt(detail ? new Vector3(1, 0.7f, -1) : Vector3.zero);
                Markers(root, camera);
                await Task.Delay(150);
                Render(camera, Path.Combine(directory, theme + (detail ? "-detail.png" : "-overview.png")));
            }
            finally
            {
                if (lighting != null)
                {
                    lighting.Restore();
                }

                SceneManager.SetActiveScene(previousScene);
                if (Application.isPlaying)
                {
                    AsyncOperation unloading = SceneManager.UnloadSceneAsync(scene);
                    while (!unloading.isDone)
                    {
                        await Task.Delay(30);
                    }
                }
                else
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        public static async Task CaptureProps(string directory)
        {
            Scene previousScene = SceneManager.GetActiveScene();
            Scene scene = Application.isPlaying ? SceneManager.CreateScene("Props review") :
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            FieldEnvironmentLighting lighting = null;
            try
            {
                GameObject root = new GameObject("Props review");
                SceneManager.MoveGameObjectToScene(root, scene);
                GameObject backdrop = (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.MechWorldArtRoot + "Prefabs/Backdrops/Station.prefab"), root.transform);
                lighting = backdrop.GetComponent<FieldEnvironmentLighting>();
                for (int x = -4; x <= 4; x++)
                {
                    for (int y = -2; y <= 2; y++)
                    {
                        GameObject floor = (GameObject)PrefabUtility.InstantiatePrefab(MechWorldFieldAuthoring.Cell("Station", TerrainKind.Ground, false), root.transform);
                        floor.transform.localPosition = new Vector3(x * 3, 0, y * 3);
                    }
                }

                string[] names = { "CommandFoundry", "PortalEntrance", "SensorMast", "SalvageCrate", "ReactorModule" };
                for (int index = 0; index < names.Length; index++)
                {
                    GameObject prop = (GameObject)PrefabUtility.InstantiatePrefab(MechWorldPropAuthoring.Load(names[index]), root.transform);
                    prop.transform.localPosition = new Vector3((index - 2) * 3.4f, 0, 0);
                }

                BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
                GameObject actor = (GameObject)PrefabUtility.InstantiatePrefab(configuration.Characters[0].Model, root.transform);
                actor.transform.localPosition = new Vector3(-2.5f, 0, -3.2f);
                actor.transform.localRotation = Quaternion.Euler(0, 170, 0);
                Prepare(root);
                lighting.Apply();
                Camera camera = Camera(root.transform, scene);
                camera.orthographic = true;
                camera.orthographicSize = 6.7f;
                camera.transform.position = new Vector3(7, 11, -17);
                camera.transform.LookAt(new Vector3(0, 0.7f, 0));
                Markers(root, camera);
                await Task.Delay(150);
                Render(camera, Path.Combine(directory, "Props.png"));
            }
            finally
            {
                if (lighting != null)
                {
                    lighting.Restore();
                }

                SceneManager.SetActiveScene(previousScene);
                if (Application.isPlaying)
                {
                    AsyncOperation unloading = SceneManager.UnloadSceneAsync(scene);
                    while (!unloading.isDone)
                    {
                        await Task.Delay(30);
                    }
                }
                else
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void Prepare(GameObject root)
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                item.gameObject.layer = 30;
            }

            foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                label.gameObject.SetActive(false);
            }

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                MaterialPropertyBlock properties = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(properties);
                properties.SetFloat("_UseFieldFog", 0);
                properties.SetFloat("_Observation", 1);
                properties.SetFloat("_Readability", 1);
                properties.SetFloat("_Visibility", 1);
                properties.SetFloat("_Cloak", 0);
                renderer.SetPropertyBlock(properties);
            }

            foreach (Light light in root.GetComponentsInChildren<Light>(true))
            {
                light.cullingMask = 1 << 30;
            }
        }

        private static void Markers(GameObject root, Camera camera)
        {
            foreach (LocalWorldMarkerView marker in root.GetComponentsInChildren<LocalWorldMarkerView>(true))
            {
                marker.Render("", new Color(0.12f, 0.66f, 0.9f), true, true, camera);
            }

            foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                label.gameObject.SetActive(false);
            }
        }

        private static Camera Camera(Transform parent, Scene scene)
        {
            GameObject holder = new GameObject("Review camera", typeof(Camera));
            holder.transform.SetParent(parent, false);
            Camera camera = holder.GetComponent<Camera>();
            camera.enabled = false;
            camera.cullingMask = 1 << 30;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.045f, 0.055f, 0.065f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 500;
            camera.allowHDR = true;
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            data.volumeLayerMask = 1 << 30;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            return camera;
        }

        private static void Render(Camera camera, string path)
        {
            RenderTexture target = RenderTexture.GetTemporary(1600, 1000, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            Texture2D image = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
            try
            {
                camera.aspect = 1.6f;
                Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                File.WriteAllText(path + ".lighting.txt", string.Join("\n", lights.Select(light =>
                    light.name + " enabled=" + light.enabled + " active=" + light.gameObject.activeInHierarchy +
                    " intensity=" + light.intensity + " type=" + light.type + " shadows=" + light.shadows +
                    " bake=" + light.lightmapBakeType + " layer=" + light.cullingMask)));
                UniversalRenderPipeline.SingleCameraRequest request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0);
                image.Apply();
                if (!image.GetPixels32().Any(pixel => pixel.r > 32 || pixel.g > 32 || pixel.b > 32))
                {
                    throw new InvalidOperationException("The model review camera produced an empty frame: " + path);
                }
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
            }
        }
    }
}
