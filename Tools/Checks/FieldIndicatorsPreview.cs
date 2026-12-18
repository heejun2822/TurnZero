// Run through script eval_file with LocalBattle in Play mode; writes native GameView captures.
TurnZero.BattleSession session = UnityEngine.Object.FindAnyObjectByType<TurnZero.BattleSession>();
if (session == null || !UnityEditor.EditorApplication.isPlaying || session.Running)
{
    throw new System.InvalidOperationException("Open LocalBattle in Play mode with an idle session.");
}

string folder = System.IO.Path.GetFullPath("../output/field-indicators/2026-12-18");
System.IO.Directory.CreateDirectory(folder);
bool previousBackground = UnityEngine.Application.runInBackground;
UnityEngine.Application.runInBackground = true;
TurnZero.BattleConfiguration configuration = UnityEngine.Object.Instantiate(session.Configuration);
configuration.TurnStartSeconds = 0;
configuration.PlanningSeconds = 600;
session.Initialize(configuration, new TurnZero.LocalMatchSetup { MapIndex = 0 });

System.Collections.IEnumerator Capture(string name)
{
    yield return new UnityEngine.WaitForEndOfFrame();
    UnityEngine.Texture2D capture = UnityEngine.ScreenCapture.CaptureScreenshotAsTexture();
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".png"), capture.EncodeToPNG());
    UnityEngine.Object.Destroy(capture);
}

System.Collections.IEnumerator DelayedCapture(string name)
{
    yield return new UnityEngine.WaitForSecondsRealtime(0.12f);
    yield return Capture(name);
}

void Preview(TurnZero.BattleCue cue)
{
    if (cue.ActorId == 3)
    {
        session.StartCoroutine(DelayedCapture("05-attack-preview"));
    }
}

void Impact(TurnZero.BattleCue cue, int damage)
{
    if (cue.ActorId == 3)
    {
        session.StartCoroutine(DelayedCapture("06-attack-impact"));
    }
}

System.Collections.IEnumerator Record()
{
    try
    {
        session.Events.Focus(new TurnZero.GridCell(9, 9), true);
        session.Events.Hover(new TurnZero.GridCell(9, 9));
        yield return new UnityEngine.WaitForSecondsRealtime(0.4f);
        yield return Capture("01-placement");
        session.Events.AutoDeploy();
        while (session.View.Phase != TurnZero.BattlePhase.Planning)
        {
            yield return null;
        }

        session.Events.Pause();
        session.Events.Select(3);
        TurnZero.GridCell centre = new TurnZero.GridCell(session.Selected.Cell.X, session.Selected.Cell.Y + 2);
        session.Events.SetAction(TurnZero.BattleAction.Skill);
        session.Events.Hover(centre);
        session.Events.Focus(centre, true);
        yield return new UnityEngine.WaitForSecondsRealtime(0.25f);
        yield return Capture("02-range-and-effect");

        session.Events.CancelTarget();
        session.Events.Select(2);
        TurnZero.GridCell start = session.Selected.Cell;
        System.Collections.Generic.List<TurnZero.GridCell> path = null;
        foreach (TurnZero.GridCell cell in session.Match.Reachable(2, false))
        {
            System.Collections.Generic.List<TurnZero.GridCell> candidate = session.Match.Path(2, cell);
            if (candidate.Count == 4 && cell.X != start.X && cell.Y != start.Y)
            {
                path = candidate;
                break;
            }
        }

        if (path == null)
        {
            throw new System.InvalidOperationException("No valid four-cell turning path in the preview map.");
        }

        session.Events.SetAction(TurnZero.BattleAction.Move);
        session.Events.Hover(path[path.Count - 1]);
        session.Events.PreviewPath(path);
        session.Events.Focus(path[1], true);
        yield return new UnityEngine.WaitForSecondsRealtime(0.2f);
        yield return Capture("03-draft-track");
        session.Events.Path(path);
        yield return Capture("04-reserved-track");
        session.Events.Select(3);
        session.Events.SetAction(TurnZero.BattleAction.Skill);
        session.Events.Tile(centre);
        if (session.View.FindOrder(3) == null)
        {
            throw new System.InvalidOperationException(session.Message);
        }

        session.Events.Focus(centre, true);
        session.Events.ActionPreviewRequested += Preview;
        session.Events.ImpactRequested += Impact;
        session.Events.Resolve();
        double until = UnityEngine.Time.realtimeSinceStartupAsDouble + 60;
        while ((session.Running || session.View.Phase != TurnZero.BattlePhase.Planning) &&
            UnityEngine.Time.realtimeSinceStartupAsDouble < until)
        {
            yield return null;
        }

        if (session.Running)
        {
            throw new System.TimeoutException("Preview playback did not finish.");
        }

        session.Events.Select(2);
        session.Events.Focus(session.Selected.Cell, true);
        yield return new UnityEngine.WaitForSecondsRealtime(0.2f);
        yield return Capture("07-movement-history");

        // Only the cached presentation fixture is changed to preview the revival UI.
        TurnZero.BattleUnit dead = session.View.FindUnit(1);
        dead.Health = 0;
        dead.DiedTurn = session.View.Turn - 1;
        session.View.AP = 25;
        session.View.ReservedAP = 0;
        session.Events.Select(1);
        session.Events.SetAction(TurnZero.BattleAction.Revive);
        if (!session.Armed)
        {
            throw new System.InvalidOperationException("Revival preview did not enter targeting.");
        }
        session.Events.Focus(session.View.OwnBase.Cell, true);
        yield return Capture("08-revival");
        session.Events.CancelTarget();
        session.Events.Switch();
        session.Events.Select(6);
        session.Events.Focus(session.Selected.Cell, true);
        yield return new UnityEngine.WaitForSecondsRealtime(0.25f);
        yield return Capture("09-p2-selection");
        System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "capture-complete.txt"),
            "Native GameView capture completed. MapIndex=0. Default movement/attack timings.\n" +
            "Revival image uses a dead-unit/sufficient-AP cached-view fixture; no revival command is committed.\n" +
            "P2 selection confirms the observer-relative ally colour.\n");
    }
    finally
    {
        session.Events.ActionPreviewRequested -= Preview;
        session.Events.ImpactRequested -= Impact;
        UnityEngine.Application.runInBackground = previousBackground;
    }
}

session.StartCoroutine(Record());
return new { folder, width = UnityEngine.Screen.width, height = UnityEngine.Screen.height };
