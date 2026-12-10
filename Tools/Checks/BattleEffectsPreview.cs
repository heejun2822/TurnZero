TurnZero.BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<TurnZero.BattleConfiguration>(TurnZero.GameDefinitions.BattleConfigurationPath);
TurnZero.BattleEffectLibrary library = configuration.Effects;
UnityEngine.SceneManagement.Scene scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
GameObject root = new GameObject("Battle effects contact sheet");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
RenderTexture target = new RenderTexture(1800, 1200, 24);
Texture2D capture = new Texture2D(1800, 1200, TextureFormat.RGB24, false);
System.Collections.Generic.List<string> counts = new System.Collections.Generic.List<string>();
try
{
    Camera camera = new GameObject("Effect preview camera", typeof(Camera)).GetComponent<Camera>();
    camera.transform.SetParent(root.transform, false);
    camera.transform.rotation = Quaternion.Euler(56, 0, 0);
    camera.transform.position = new Vector3(0, 0, 1) - camera.transform.forward * 38;
    camera.orthographic = true;
    camera.orthographicSize = 12.8f;
    camera.backgroundColor = new Color(0.018f, 0.026f, 0.04f);
    camera.clearFlags = CameraClearFlags.SolidColor;
    camera.cullingMask = 1 << 31;
    camera.scene = scene;
    camera.overrideSceneCullingMask = UnityEditor.SceneManagement.EditorSceneManager.GetSceneCullingMask(scene);
    camera.targetTexture = target;
    Light light = new GameObject("Preview key", typeof(Light)).GetComponent<Light>();
    light.transform.SetParent(root.transform, false);
    light.type = LightType.Directional;
    light.intensity = 2.2f;
    light.transform.rotation = Quaternion.Euler(45, -25, 0);
    light.cullingMask = 1 << 31;
    Light fill = new GameObject("Preview fill", typeof(Light)).GetComponent<Light>();
    fill.transform.SetParent(root.transform, false);
    fill.type = LightType.Directional;
    fill.intensity = 0.6f;
    fill.transform.rotation = Quaternion.Euler(35, 160, 0);
    fill.cullingMask = 1 << 31;
    Material floor = new Material(Shader.Find("Universal Render Pipeline/Lit"));
    floor.color = new Color(0.08f, 0.12f, 0.17f);
    TMPro.TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/External/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
    void Label(string text, Vector3 position, float size = 3.5f)
    {
        TMPro.TextMeshPro label = new GameObject(text, typeof(TMPro.TextMeshPro)).GetComponent<TMPro.TextMeshPro>();
        label.transform.SetParent(root.transform, false);
        label.transform.position = position;
        label.transform.rotation = camera.transform.rotation;
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(6, 1);
        label.color = new Color(0.85f, 0.92f, 1);
    }
    void Effect(GameObject prefab, Vector3 point)
    {
        if (prefab == null)
        {
            return;
        }
        GameObject effect = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
        effect.transform.position = point;
        TrailRenderer trail = effect.GetComponent<TrailRenderer>();
        if (trail != null)
        {
            trail.AddPositions(new[] { point + new Vector3(-1, 0, -0.4f), point });
        }
        int count = 0;
        foreach (ParticleSystem system in effect.GetComponentsInChildren<ParticleSystem>())
        {
            system.Simulate(system.main.loop ? 0.8f : 0.14f, false, true, true);
            count += system.particleCount;
        }
        counts.Add(prefab.name + ": " + count);
    }
    for (int column = 0; column < 5; column++)
    {
        float x = (column - 2) * 6.1f;
        GameObject mech = (GameObject)PrefabUtility.InstantiatePrefab(configuration.Characters[column].Model, root.transform);
        mech.transform.position = new Vector3(x, 0, 8);
        mech.transform.rotation = Quaternion.Euler(0, 155, 0);
        Label(configuration.Characters[column].Values.Name.ToUpperInvariant(), new Vector3(x, 0.3f, 11), 3);
        Effect(library.Characters[column].Movement, new Vector3(x, 0.1f, 8));
        Effect(library.Characters[column].Projectile, new Vector3(x - 1, 0.6f, 3));
        Effect(library.Characters[column].Impact, new Vector3(x + 1, 0.2f, 3));
        Effect(column == 1 ? library.Stealth : library.Characters[column].SkillImpact, new Vector3(x, 0.3f, -2));
        Label(column == 1 ? "CLOAK" : "SKILL IMPACT", new Vector3(x, 0.1f, -3.8f), 2.8f);
        GameObject common = column == 0 ? library.PortalEntrance : column == 1 ? library.PortalExit :
            column == 2 ? library.FireTile : column == 3 ? library.RootActive : library.Characters[4].Revive;
        Effect(common, new Vector3(x, 0.4f, -7));
        Label(new[] { "PORTAL IN", "PORTAL OUT", "BURNING TILE", "ROOT ACTIVE", "REVIVE" }[column], new Vector3(x, 0.1f, -9), 2.8f);
        for (int row = 0; row < 4; row++)
        {
            GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tile.transform.SetParent(root.transform, false);
            tile.transform.position = new Vector3(x, -0.12f, 8 - row * 5);
            tile.transform.localScale = new Vector3(5.7f, 0.15f, 4.6f);
            tile.GetComponent<Renderer>().sharedMaterial = floor;
        }
    }
    foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
    {
        child.gameObject.layer = 31;
    }
    camera.Render();
    RenderTexture previous = RenderTexture.active;
    RenderTexture.active = target;
    capture.ReadPixels(new Rect(0, 0, 1800, 1200), 0, 0);
    capture.Apply();
    RenderTexture.active = previous;
    string output = System.IO.Path.GetFullPath("../output/battle-effects/2026-12-05/effect-contact-sheet.png");
    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
    System.IO.File.WriteAllBytes(output, capture.EncodeToPNG());
    UnityEngine.Object.DestroyImmediate(floor);
    return new { output, particles = counts.ToArray() };
}
finally
{
    UnityEngine.Object.DestroyImmediate(target);
    UnityEngine.Object.DestroyImmediate(capture);
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
}
