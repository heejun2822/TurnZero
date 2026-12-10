// Render the actual field device prefabs with fixed lighting and runtime team colours.
string directory = System.IO.Path.GetFullPath("../output/cyberpunk-city/2026-12-09/revision-2/details");
System.IO.Directory.CreateDirectory(directory);
string[] names = { "Command core", "Command core", "Portal entrance", "Portal exit", "Craft module", "Vision relay" };
for (int panel = 0; panel < names.Length; panel++)
{
    UnityEditor.PreviewRenderUtility preview = new UnityEditor.PreviewRenderUtility();
    try
    {
        UnityEngine.GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(
            TurnZero.GameDefinitions.CyberpunkArtRoot + "Models/" + names[panel] + ".prefab");
        UnityEngine.GameObject instance = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, preview.camera.gameObject.scene);
        UnityEngine.Color team = panel == 1 ? new UnityEngine.Color(0.96f, 0.3f, 0.25f) :
            panel == 4 ? new UnityEngine.Color(0.96f, 0.72f, 0.25f) : new UnityEngine.Color(0.12f, 0.8f, 0.76f);
        foreach (UnityEngine.LODGroup group in instance.GetComponentsInChildren<UnityEngine.LODGroup>())
        {
            group.ForceLOD(0);
        }

        foreach (UnityEngine.Renderer renderer in instance.GetComponentsInChildren<UnityEngine.Renderer>(true))
        {
            if (renderer.name == "Team marker")
            {
                UnityEngine.MaterialPropertyBlock block = new UnityEngine.MaterialPropertyBlock();
                block.SetColor("_BaseColor", team);
                renderer.SetPropertyBlock(block);
            }
        }

        TurnZero.LocalWorldMarkerView marker = instance.GetComponent<TurnZero.LocalWorldMarkerView>();
        if (marker != null)
        {
            marker.Render("", team, true, true, preview.camera);
            instance.GetComponentInChildren<TMPro.TMP_Text>().gameObject.SetActive(false);
        }

        UnityEngine.Renderer[] renderers = instance.GetComponentsInChildren<UnityEngine.Renderer>();
        UnityEngine.Bounds bounds = renderers[0].bounds;
        foreach (UnityEngine.Renderer renderer in renderers)
        {
            if (renderer.enabled)
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        UnityEngine.Vector3 target = bounds.center;
        preview.camera.transform.position = target + new UnityEngine.Vector3(4, 5, -6).normalized * 15;
        preview.camera.transform.LookAt(target);
        if (panel == 2 || panel == 3)
        {
            preview.camera.transform.position = target + UnityEngine.Vector3.up * 15;
            preview.camera.transform.rotation = UnityEngine.Quaternion.Euler(90, 0, 0);
        }

        preview.camera.orthographic = true;
        preview.camera.orthographicSize = bounds.extents.magnitude * 0.94f;
        preview.camera.nearClipPlane = 0.01f;
        preview.camera.farClipPlane = 50;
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
