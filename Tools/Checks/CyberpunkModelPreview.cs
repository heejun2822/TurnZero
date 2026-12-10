// Editor-only contact-sheet inputs. Reuses the project's portrait preview lighting.
string directory = System.IO.Path.GetFullPath("../output/cyberpunk-city/2026-12-09/models");
System.IO.Directory.CreateDirectory(directory);
foreach (string name in new[] { "Wall", "Low obstacle", "Command core", "Portal entrance", "Portal exit", "Vision relay", "Craft module" })
{
    UnityEditor.PreviewRenderUtility preview = new UnityEditor.PreviewRenderUtility();
    try
    {
        UnityEngine.GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(
            TurnZero.GameDefinitions.CyberpunkArtRoot + "Models/" + name + ".prefab");
        UnityEngine.GameObject instance = UnityEngine.Object.Instantiate(prefab);
        preview.AddSingleGO(instance);
        foreach (UnityEngine.LODGroup group in instance.GetComponentsInChildren<UnityEngine.LODGroup>())
        {
            group.ForceLOD(0);
        }

        foreach (UnityEngine.Renderer renderer in instance.GetComponentsInChildren<UnityEngine.Renderer>(true))
        {
            if (renderer.name == "Team marker" || renderer.name.StartsWith("Signal"))
            {
                UnityEngine.MaterialPropertyBlock block = new UnityEngine.MaterialPropertyBlock();
                block.SetColor("_BaseColor", new UnityEngine.Color(0.12f, 0.8f, 0.76f,
                    renderer.sharedMaterial.GetColor("_BaseColor").a));
                renderer.SetPropertyBlock(block);
            }
        }
        TMPro.TMP_Text caption = instance.GetComponentInChildren<TMPro.TMP_Text>();
        if (caption != null)
        {
            caption.gameObject.SetActive(false);
        }

        UnityEngine.Bounds bounds = new UnityEngine.Bounds(instance.transform.position, UnityEngine.Vector3.zero);
        foreach (UnityEngine.Renderer renderer in instance.GetComponentsInChildren<UnityEngine.Renderer>())
        {
            if (renderer.enabled)
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        UnityEngine.Vector3 target = bounds.center;
        preview.camera.transform.position = target + new UnityEngine.Vector3(3, 2, 4);
        preview.camera.transform.LookAt(target);
        preview.camera.orthographic = true;
        preview.camera.orthographicSize = bounds.extents.magnitude * 1.05f;
        preview.camera.nearClipPlane = 0.1f;
        preview.camera.farClipPlane = 30;
        preview.camera.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
        preview.camera.backgroundColor = new UnityEngine.Color(0.035f, 0.055f, 0.075f);
        preview.ambientColor = new UnityEngine.Color(0.55f, 0.55f, 0.55f);
        preview.lights[0].intensity = 1.3f;
        preview.lights[0].transform.rotation = UnityEngine.Quaternion.Euler(35, -30, 0);
        preview.lights[1].intensity = 0.8f;
        preview.lights[1].transform.rotation = UnityEngine.Quaternion.Euler(320, 130, 0);
        preview.BeginStaticPreview(new UnityEngine.Rect(0, 0, 384, 384));
        preview.Render(true, false);
        UnityEngine.Texture2D texture = preview.EndStaticPreview();
        System.IO.File.WriteAllBytes(directory + "/" + name + ".png", texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
    }
    finally
    {
        preview.Cleanup();
    }
}
return directory;
