// Real generated prefabs in fixed preview lighting; the game scene is not modified.
string directory = System.IO.Path.GetFullPath("../output/cyberpunk-city/2026-12-09/connected/details");
System.IO.Directory.CreateDirectory(directory);
for (int panel = 0; panel < 6; panel++)
{
    UnityEditor.PreviewRenderUtility preview = new UnityEditor.PreviewRenderUtility();
    try
    {
        UnityEngine.GameObject root = new UnityEngine.GameObject("Urban design preview");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, preview.camera.gameObject.scene);
        string[] names;
        UnityEngine.Vector3[] positions;
        if (panel == 0)
        {
            names = new[] { "Wall joined 1", "Wall joined 5", "Wall joined 4" };
            positions = new[] { UnityEngine.Vector3.back * 3, UnityEngine.Vector3.zero, UnityEngine.Vector3.forward * 3 };
            root.transform.rotation = UnityEngine.Quaternion.Euler(0, 90, 0);
        }
        else if (panel == 1)
        {
            names = new[] { "Wall joined 3", "Wall joined 4", "Wall joined 8" };
            positions = new[] { UnityEngine.Vector3.zero, UnityEngine.Vector3.forward * 3, UnityEngine.Vector3.right * 3 };
        }
        else
        {
            names = new[] { panel == 2 ? "Low obstacle" : "Vision relay" };
            positions = new[] { UnityEngine.Vector3.zero };
        }

        for (int part = 0; part < names.Length; part++)
        {
            UnityEngine.GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(
                TurnZero.GameDefinitions.CyberpunkArtRoot + "Models/" + names[part] + ".prefab");
            UnityEngine.GameObject instance = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, preview.camera.gameObject.scene);
            instance.transform.SetParent(root.transform, false);
            instance.transform.localPosition = positions[part];
            foreach (UnityEngine.LODGroup group in instance.GetComponentsInChildren<UnityEngine.LODGroup>())
            {
                group.ForceLOD(0);
            }

            TurnZero.LocalWorldMarkerView marker = instance.GetComponent<TurnZero.LocalWorldMarkerView>();
            if (marker != null)
            {
                UnityEngine.Color team = panel == 4 ? new UnityEngine.Color(0.96f, 0.3f, 0.25f) : new UnityEngine.Color(0.12f, 0.8f, 0.76f);
                marker.Render("", team, panel != 5, true, preview.camera);
                instance.GetComponentInChildren<TMPro.TMP_Text>().gameObject.SetActive(false);
            }
        }

        UnityEngine.Renderer[] renderers = root.GetComponentsInChildren<UnityEngine.Renderer>();
        UnityEngine.Bounds bounds = renderers[0].bounds;
        foreach (UnityEngine.Renderer renderer in renderers)
        {
            if (renderer.enabled)
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        UnityEngine.Vector3 target = bounds.center;
        preview.camera.transform.position = target + new UnityEngine.Vector3(5, 3.8f, 7).normalized * 25;
        preview.camera.transform.LookAt(target);
        preview.camera.orthographic = true;
        preview.camera.orthographicSize = bounds.extents.magnitude * 0.94f;
        preview.camera.nearClipPlane = 0.01f;
        preview.camera.farClipPlane = 100;
        preview.camera.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
        preview.camera.backgroundColor = new UnityEngine.Color(0.035f, 0.055f, 0.075f);
        preview.ambientColor = new UnityEngine.Color(0.55f, 0.55f, 0.55f);
        preview.lights[0].intensity = 1.3f;
        preview.lights[0].transform.rotation = UnityEngine.Quaternion.Euler(35, -30, 0);
        preview.lights[1].intensity = 0.8f;
        preview.lights[1].transform.rotation = UnityEngine.Quaternion.Euler(320, 130, 0);
        preview.BeginStaticPreview(new UnityEngine.Rect(0, 0, 540, 480));
        preview.Render(true, false);
        UnityEngine.Texture2D texture = preview.EndStaticPreview();
        System.IO.File.WriteAllBytes(directory + "/" + panel + ".png", texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
    }
    finally
    {
        preview.Cleanup();
    }
}
return directory;
