// Run with Unity script_eval_file in a Playing, localized LocalBattle scene.
// Uses a runtime configuration and one diagnostic enemy position; saves no scene/assets.
TurnZero.BattleSession session = UnityEngine.Object.FindAnyObjectByType<TurnZero.BattleSession>();
TurnZero.BattleConfiguration configuration = UnityEngine.Object.Instantiate(session.Configuration);
configuration.name = "Health bar capture runtime";
configuration.hideFlags = UnityEngine.HideFlags.DontSave;
configuration.TurnStartSeconds = 0;
configuration.PlanningSeconds = 120;
configuration.PhaseIntroSeconds = 0.2f;
configuration.ActionLeadSeconds = 0.6f;
configuration.ActionSeconds = 1.6f;
configuration.ResultHoldSeconds = 0.9f;
session.Initialize(configuration, new TurnZero.LocalMatchSetup
{
    MapIndex = session.MapIndex,
    Mode = TurnZero.LocalBattleMode.TwoPlayers
});
session.Events.AutoDeploy();

System.Collections.IEnumerator Capture()
{
    while (session.Match.Phase != TurnZero.BattlePhase.Planning)
    {
        yield return null;
    }
    if (!session.Paused)
    {
        session.Events.Pause();
    }
    System.Reflection.FieldInfo stateField = typeof(TurnZero.LocalBattleMatch).GetField("state",
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    TurnZero.MatchState state = (TurnZero.MatchState)stateField.GetValue(session.Match);
    TurnZero.GridCell target = state.Units.Find(unit => unit.Id == 1).Cell;
    state.Units.Find(unit => unit.Id == 6).Cell = new TurnZero.GridCell(target.X, target.Y + 2);
    TurnZero.BattleVisibility.Observe(state, session.Rules);
    typeof(TurnZero.LocalBattleMatch).GetProperty("Revision").SetValue(session.Match, session.Match.Revision + 1);
    session.Events.Refresh();
    session.Events.Switch();
    session.Events.Select(6);
    session.Events.SetAction(TurnZero.BattleAction.Attack);
    session.Events.Tile(target);
    if (session.View.FindOrder(6) == null)
    {
        throw new System.InvalidOperationException(session.Message);
    }
    session.Events.Switch();
    session.Events.Select(1);
    yield return null;
    yield return null;
    UnityEngine.Canvas.ForceUpdateCanvases();

    TurnZero.LocalActorHealthView world = session.GetComponentInChildren<TurnZero.LocalActorsView>()
        .FindActor(1).GetComponentInChildren<TurnZero.LocalActorHealthView>(true);
    TurnZero.LocalSelectionView selection = session.GetComponentInChildren<TurnZero.LocalSelectionView>(true);
    UnityEngine.Transform details = selection.transform.Find("Selected health track");
    TurnZero.LocalHealthBarTicks worldTicks = world.GetComponentInChildren<TurnZero.LocalHealthBarTicks>(true);
    TurnZero.LocalHealthBarTicks detailTicks = details.GetComponentInChildren<TurnZero.LocalHealthBarTicks>(true);
    UnityEngine.UI.Image worldFill = world.transform.Find("HP fill").GetComponent<UnityEngine.UI.Image>();
    UnityEngine.UI.Image worldDamage = world.transform.Find("Phase damage fill").GetComponent<UnityEngine.UI.Image>();
    UnityEngine.UI.Image detailFill = details.Find("Selected health fill").GetComponent<UnityEngine.UI.Image>();
    UnityEngine.UI.Image detailDamage = details.Find("Phase damage fill").GetComponent<UnityEngine.UI.Image>();
    int worldUpdates = 0;
    int detailUpdates = 0;
    UnityEngine.Events.UnityAction worldChanged = () => worldUpdates++;
    UnityEngine.Events.UnityAction detailChanged = () => detailUpdates++;
    worldTicks.RegisterDirtyVerticesCallback(worldChanged);
    detailTicks.RegisterDirtyVerticesCallback(detailChanged);
    string output = "C:/Users/ASUS/Documents/EvenI/TurnZero/output/assets/2026-12-23/healthbar-images/";
    System.Action<string> save = name =>
    {
        object snapshot = new
        {
            HP = session.View.FindUnit(1)?.Health,
            Lost = session.PhaseHealthLost(1),
            Turn = session.View.Turn,
            Phase = session.PlaybackPhase,
            WorldFrameUpdates = worldUpdates,
            DetailFrameUpdates = detailUpdates,
            WorldFrameWidth = worldTicks.rectTransform.rect.width,
            DetailFrameWidth = detailTicks.rectTransform.rect.width,
            WorldHP = new[] { worldFill.rectTransform.anchorMin.x, worldFill.rectTransform.anchorMax.x },
            WorldDamage = new[] { worldDamage.rectTransform.anchorMin.x, worldDamage.rectTransform.anchorMax.x },
            WorldDamageWidth = worldDamage.rectTransform.rect.width,
            WorldDamageEnabled = worldDamage.enabled,
            DetailHP = new[] { detailFill.rectTransform.anchorMin.x, detailFill.rectTransform.anchorMax.x },
            DetailDamage = new[] { detailDamage.rectTransform.anchorMin.x, detailDamage.rectTransform.anchorMax.x },
            DetailDamageEnabled = detailDamage.enabled,
            ImageIds = new[] { worldFill.GetInstanceID(), worldDamage.GetInstanceID(), detailFill.GetInstanceID(), detailDamage.GetInstanceID() },
            DamageImages = session.GetComponentsInChildren<UnityEngine.UI.Image>(true).Count(image => image.name == "Phase damage fill")
        };
        System.IO.File.WriteAllText(output + name + ".json",
            Newtonsoft.Json.JsonConvert.SerializeObject(snapshot, Newtonsoft.Json.Formatting.Indented));
    };
    System.Action<TurnZero.BattleCue, int> impact = null;
    impact = (cue, damage) =>
    {
        if (!cue.UnitDamage.ContainsKey(1))
        {
            return;
        }
        session.Events.ImpactRequested -= impact;
        UnityEngine.Canvas.ForceUpdateCanvases();
        save("damage");
        UnityEngine.ScreenCapture.CaptureScreenshot(output + "damage-ko.png");
    };
    session.Events.ImpactRequested += impact;
    try
    {
        save("before");
        UnityEngine.ScreenCapture.CaptureScreenshot(output + "battle-ko.png");
        yield return null;
        session.Events.Resolve();
        while (session.Running || session.Match.Phase != TurnZero.BattlePhase.Planning)
        {
            yield return null;
        }
        UnityEngine.Canvas.ForceUpdateCanvases();
        save("phase-ended");
        UnityEngine.ScreenCapture.CaptureScreenshot(output + "phase-ended-ko.png");
        yield return null;
    }
    finally
    {
        session.Events.ImpactRequested -= impact;
        worldTicks.UnregisterDirtyVerticesCallback(worldChanged);
        detailTicks.UnregisterDirtyVerticesCallback(detailChanged);
    }
}

session.StartCoroutine(Capture());
return "Capturing a normal-timing attack and phase end";
