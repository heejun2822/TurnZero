TurnZero.BattleSession session = UnityEngine.Object.FindFirstObjectByType<TurnZero.BattleSession>();
TurnZero.FieldAppearance appearance = session.Field.Appearance;
TurnZero.LocalBattleCamera rig = session.GetComponentInChildren<TurnZero.LocalBattleCamera>();
rig.enabled = false;
Camera camera = rig.Camera;
camera.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled = false;
camera.transform.position = new Vector3(0, 112, -18);
camera.transform.LookAt(new Vector3(0, 101, 0));
camera.orthographic = true;
camera.orthographicSize = 11.55f / camera.aspect;
camera.cullingMask = 1 << 31;
camera.clearFlags = CameraClearFlags.SolidColor;
camera.backgroundColor = new Color(0.018f, 0.027f, 0.043f);
foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
{
    canvas.gameObject.SetActive(false);
}

GameObject root = new GameObject("Foundry model review (runtime only)");
root.transform.position = new Vector3(0, 100, 0);
GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
floor.transform.SetParent(root.transform, false);
floor.transform.localPosition = Vector3.down * 0.08f;
floor.transform.localScale = new Vector3(24, 0.1f, 8);
UnityEngine.Object.Destroy(floor.GetComponent<Collider>());
Material floorMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
floorMaterial.SetColor("_BaseColor", new Color(0.09f, 0.13f, 0.17f));
floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;
GameObject[] models = { appearance.BaseModel, appearance.Item, appearance.Beacon, appearance.PortalEntrance, appearance.PortalExit };
string[] names = { "기지 / 지휘 원자로", "아이템 / 부품 상자", "설치 / 시야 관측기", "포탈 / 입구", "포탈 / 출구" };
for (int index = 0; index < models.Length; index++)
{
    GameObject model = UnityEngine.Object.Instantiate(models[index], root.transform);
    model.transform.localPosition = new Vector3((index - 2) * 4.3f, 0, 0);
    Color team = index == 1 ? new Color(1, 0.72f, 0.22f) : new Color(0.2f, 0.85f, 0.88f);
    TurnZero.LocalWorldMarkerView marker = model.GetComponent<TurnZero.LocalWorldMarkerView>();
    if (marker != null)
    {
        marker.Render("", team, true, true, camera);
    }

    foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
    {
        if (renderer.name == "Team marker")
        {
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", team);
            renderer.SetPropertyBlock(properties);
        }
    }

    GameObject caption = new GameObject(names[index], typeof(TMPro.TextMeshPro));
    caption.transform.SetParent(root.transform, false);
    caption.transform.localPosition = new Vector3((index - 2) * 4.3f, 0.2f, -2.5f);
    caption.transform.rotation = camera.transform.rotation;
    TMPro.TMP_Text text = caption.GetComponent<TMPro.TMP_Text>();
    text.font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/ProjectFiles/Art/Fonts/Pretendard-Medium SDF.asset");
    text.text = names[index];
    text.fontSize = 2.4f;
    text.color = new Color(0.8f, 0.9f, 0.96f);
    text.alignment = TMPro.TextAlignmentOptions.Center;
    text.rectTransform.sizeDelta = new Vector2(4.1f, 1);
}

foreach (Transform part in root.GetComponentsInChildren<Transform>(true))
{
    part.gameObject.layer = 31;
}

return "Five actual gameplay models shown at the same scale; runtime-only review stage.";
