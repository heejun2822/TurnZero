// Run with Unity CLI script eval_file during Play mode after selecting an action.
TurnZero.BattleSession session = UnityEngine.Object.FindFirstObjectByType<TurnZero.BattleSession>();
TurnZero.LocalActionDetailsView details = UnityEngine.Object.FindFirstObjectByType<TurnZero.LocalActionDetailsView>();
TMPro.TMP_Text body = details.GetComponentInChildren<TurnZero.LocalActionTextTooltip>(true).GetComponent<TMPro.TMP_Text>();
UnityEngine.UI.ScrollRect scroll = details.GetComponentInChildren<UnityEngine.UI.ScrollRect>(true);
UnityEngine.Canvas.ForceUpdateCanvases();
body.ForceMeshUpdate();
int sprites = 0;
for (int index = 0; index < body.textInfo.characterCount; index++)
{
    if (body.textInfo.characterInfo[index].elementType == TMPro.TMP_TextElementType.Sprite)
    {
        sprites++;
    }
}

return new
{
    selected = session.SelectedId,
    action = session.Action.ToString(),
    title = details.transform.Find("Action title").GetComponent<TMPro.TMP_Text>().text,
    text = body.text,
    parsed = body.GetParsedText(),
    fontSize = body.fontSize,
    autoSize = body.enableAutoSizing,
    width = body.rectTransform.rect.width,
    height = body.rectTransform.rect.height,
    preferredHeight = body.preferredHeight,
    viewportHeight = scroll.viewport.rect.height,
    scroll = scroll.verticalNormalizedPosition,
    sprites,
    links = body.textInfo.linkCount,
    inlineAtlas = body.spriteAsset.name,
    availability = details.transform.Find("Action availability").GetComponent<TMPro.TMP_Text>().text,
    scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
    screen = UnityEngine.Screen.width + "x" + UnityEngine.Screen.height
};
