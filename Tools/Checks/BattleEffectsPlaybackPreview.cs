// Run with Unity script_eval_file in the LocalBattle scene in Play mode.
// Uses a disposable timeline fixture and the real playback, camera, effects and HUD.
TurnZero.BattleSession session = UnityEngine.Object.FindAnyObjectByType<TurnZero.BattleSession>();
if (session == null || !UnityEditor.EditorApplication.isPlaying || session.Running)
{
    throw new System.InvalidOperationException("Open LocalBattle in Play mode with an idle session.");
}

bool previousBackground = UnityEngine.Application.runInBackground;
UnityEngine.Application.runInBackground = true;
session.Events.AutoDeploy();
if (!session.RevealAll)
{
    session.Events.Reveal();
}
if (!session.Paused)
{
    session.Events.Pause();
}

TurnZero.MatchState state = session.Match.DebugSnapshot();
state.Phase = TurnZero.BattlePhase.Resolving;
state.Units.Find(unit => unit.Id == 1).Cell = new TurnZero.GridCell(7, 10);
state.Units.Find(unit => unit.Id == 3).Cell = new TurnZero.GridCell(7, 8);
state.Units.Find(unit => unit.Id == 4).Cell = new TurnZero.GridCell(7, 11);
state.Units.Find(unit => unit.Id == 6).Cell = new TurnZero.GridCell(10, 10);
state.Units.Find(unit => unit.Id == 7).Cell = new TurnZero.GridCell(11, 10);
state.Units.Find(unit => unit.Id == 7).Health = 2;
state.Units.Find(unit => unit.Id == 8).Cell = new TurnZero.GridCell(10, 11);
state.Units.Find(unit => unit.Id == 9).Cell = new TurnZero.GridCell(11, 11);
state.Units.Find(unit => unit.Id == 10).Cell = new TurnZero.GridCell(10, 12);
TurnZero.BattleTimeline timeline = new TurnZero.BattleTimeline();
foreach (int id in new[] { 1, 4, 3 })
{
    TurnZero.BattleUnit source = state.Units.Find(unit => unit.Id == id);
    TurnZero.ActionSpec spec = id == 1 ? session.Rules.Characters[source.Slot].Attack : session.Rules.Characters[source.Slot].Skill;
    TurnZero.BattleCue cue = new TurnZero.BattleCue
    {
        Kind = id == 1 ? TurnZero.CueKind.Attack : TurnZero.CueKind.Skill,
        ActorId = id,
        Owner = source.Owner,
        Source = source.Cell,
        Target = new TurnZero.GridCell(10, 10),
        Area = spec.Area,
        Damage = spec.Damage,
        Label = spec.Name
    };
    TurnZero.ResolutionStep step = new TurnZero.ResolutionStep { Before = state.Copy(), Phase = spec.Priority };
    System.Collections.Generic.HashSet<TurnZero.GridCell> area = new System.Collections.Generic.HashSet<TurnZero.GridCell>(
        TurnZero.BattleCombat.EffectArea(session.Rules, cue.Target, cue.Area));
    foreach (TurnZero.BattleUnit unit in state.Units)
    {
        if (unit.Owner != source.Owner && unit.Health > 0 && area.Contains(unit.Cell))
        {
            cue.UnitDamage[unit.Id] = cue.Damage;
        }
    }
    TurnZero.BattleCombat.ApplyDamage(state, cue);
    if (id == 4)
    {
        foreach (int targetId in cue.UnitDamage.Keys)
        {
            TurnZero.BattleUnit unit = state.Units.Find(target => target.Id == targetId);
            if (unit.Health > 0)
            {
                TurnZero.BattleStatusEffects.Apply(unit, TurnZero.GameDefinitions.Root, state.Turn, id);
            }
        }
    }
    if (id == 3)
    {
        state.Fires.Add(new TurnZero.FireZone
        {
            Id = 7890, Owner = source.Owner, CreatorId = id, Cell = cue.Target,
            Area = cue.Area, Damage = cue.Damage, CreatedTurn = state.Turn,
            ThroughTurn = state.Turn + 2
        });
    }
    step.Cues.Add(cue);
    timeline.Record(state, session.Rules, step);
}
TurnZero.ResolutionStep settle = new TurnZero.ResolutionStep { Before = state.Copy(), Phase = TurnZero.GameDefinitions.TurnWrapPhase };
foreach (TurnZero.BattleUnit unit in state.Units)
{
    unit.DefeatPending = false;
}
timeline.Record(state, session.Rules, settle);
timeline.Final = state.Copy();

string folder = System.IO.Path.GetFullPath("../output/battle-effects/2026-12-08/simplified");
System.IO.Directory.CreateDirectory(folder + "/frames");
int frame = 0;
double started = UnityEngine.Time.realtimeSinceStartupAsDouble;
System.Collections.Generic.List<object> frames = new System.Collections.Generic.List<object>();
System.Collections.IEnumerator Record()
{
    while (session != null && session.Running && UnityEngine.Time.realtimeSinceStartupAsDouble - started < 35)
    {
        yield return new UnityEngine.WaitForEndOfFrame();
        if (session == null || !session.Running)
        {
            break;
        }

        UnityEngine.Texture2D capture = UnityEngine.ScreenCapture.CaptureScreenshotAsTexture();
        string path = folder + "/frames/" + frame.ToString("D4") + ".png";
        System.IO.File.WriteAllBytes(path, capture.EncodeToPNG());
        frames.Add(new
        {
            frame,
            seconds = UnityEngine.Time.realtimeSinceStartupAsDouble - started,
            message = session.Message,
            width = capture.width,
            height = capture.height
        });
        UnityEngine.Object.Destroy(capture);
        frame++;
        yield return new UnityEngine.WaitForSecondsRealtime(0.125f);
    }

    UnityEngine.Application.runInBackground = previousBackground;
    System.IO.File.WriteAllText(folder + "/frames.json", Newtonsoft.Json.JsonConvert.SerializeObject(frames, Newtonsoft.Json.Formatting.Indented));
}
UnityEditor.EditorApplication.ExecuteMenuItem("Window/General/Game");
typeof(TurnZero.BattleSession).GetProperty("Running").SetValue(session, true);
System.Collections.IEnumerator playback = (System.Collections.IEnumerator)typeof(TurnZero.BattleSession)
    .GetMethod("Playback", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
    .Invoke(session, new object[] { timeline });
session.StartCoroutine(playback);
session.StartCoroutine(Record());
return new { folder, actions = 3, camera = "Unmodified gameplay camera", configuration = "Default 1.6 second actions" };
