// Neutral previews for choosing urban wall and lamp geometry, without changing scene assets.
string directory = System.IO.Path.GetFullPath("../output/cyberpunk-city/2026-12-09/connected/candidates");
System.IO.Directory.CreateDirectory(directory);
string source = "Assets/External/HIVEMIND/CyberpunkCity/HDRP(Default)/Art/Prefabs/";
foreach (string name in new[] { "SM_Building_Wall_C", "SM_Building_Wall_D", "SM_Building_Wall_G", "SM_Building_Column_C", "SM_Beam_Concrete_01", "SM_Roof_Wall_600", "SM_Lamp_A", "SM_Lamp_Low", "SM_Lamp_Street" })
{
    UnityEditor.PreviewRenderUtility preview = new UnityEditor.PreviewRenderUtility();
    UnityEngine.Material gray = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
    gray.color = new UnityEngine.Color(0.45f, 0.52f, 0.57f);
    try
    {
        UnityEngine.GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(source + name + ".prefab");
        UnityEngine.GameObject instance = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, preview.camera.gameObject.scene);
        foreach (UnityEngine.LODGroup group in instance.GetComponentsInChildren<UnityEngine.LODGroup>())
        {
            group.ForceLOD(0);
        }

        UnityEngine.Renderer[] renderers = instance.GetComponentsInChildren<UnityEngine.Renderer>();
        UnityEngine.Bounds bounds = renderers[0].bounds;
        foreach (UnityEngine.Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            renderer.sharedMaterials = renderer.sharedMaterials.Select(material => gray).ToArray();
        }

        UnityEngine.Vector3 target = bounds.center;
        preview.camera.transform.position = target + new UnityEngine.Vector3(5, 3, 7).normalized * bounds.size.magnitude * 2;
        preview.camera.transform.LookAt(target);
        preview.camera.orthographic = true;
        preview.camera.orthographicSize = bounds.extents.magnitude * 1.05f;
        preview.camera.nearClipPlane = 0.01f;
        preview.camera.farClipPlane = 1000;
        preview.camera.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
        preview.camera.backgroundColor = new UnityEngine.Color(0.035f, 0.055f, 0.075f);
        preview.ambientColor = new UnityEngine.Color(0.55f, 0.55f, 0.55f);
        preview.lights[0].intensity = 1.3f;
        preview.lights[0].transform.rotation = UnityEngine.Quaternion.Euler(35, -30, 0);
        preview.lights[1].intensity = 0.8f;
        preview.lights[1].transform.rotation = UnityEngine.Quaternion.Euler(320, 130, 0);
        preview.BeginStaticPreview(new UnityEngine.Rect(0, 0, 320, 320));
        preview.Render(true, false);
        UnityEngine.Texture2D texture = preview.EndStaticPreview();
        System.IO.File.WriteAllBytes(directory + "/" + name + ".png", texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
    }
    finally
    {
        preview.Cleanup();
        UnityEngine.Object.DestroyImmediate(gray);
    }
}
return directory;
