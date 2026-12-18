// Run through script eval_file with an idle LocalBattle session in Play mode.
TurnZero.BattleSession session = UnityEngine.Object.FindAnyObjectByType<TurnZero.BattleSession>();
if (session == null || !UnityEditor.EditorApplication.isPlaying || session.Running)
{
    throw new System.InvalidOperationException("Open LocalBattle in Play mode with an idle session.");
}

string folder = System.IO.Path.GetFullPath("../output/movement-history/2026-12-19");
System.IO.Directory.CreateDirectory(folder);
bool previousBackground = UnityEngine.Application.runInBackground;
UnityEngine.Application.runInBackground = true;
TurnZero.BattleInput input = UnityEngine.Object.FindAnyObjectByType<TurnZero.BattleInput>();
bool previousInput = input.enabled;
input.enabled = false;
TurnZero.BattleConfiguration configuration = UnityEngine.Object.Instantiate(session.Configuration);
configuration.TurnStartSeconds = 0;
configuration.PlanningSeconds = 600;
session.Initialize(configuration, new TurnZero.LocalMatchSetup { MapIndex = 0 });
TurnZero.LocalBattleWorld world = session.GetComponentInChildren<TurnZero.LocalBattleWorld>();
bool capturedMovement = false;
bool pathVisibleDuringReplay = false;

bool AnyHistoryVisible()
{
    foreach (UnityEngine.LineRenderer line in world.GetComponentsInChildren<UnityEngine.LineRenderer>(true))
    {
        if (line.name == "Actual movement" && line.gameObject.activeInHierarchy)
        {
            return true;
        }
    }

    return false;
}

System.Collections.IEnumerator Capture(string name)
{
    yield return new UnityEngine.WaitForEndOfFrame();
    UnityEngine.Texture2D capture = UnityEngine.ScreenCapture.CaptureScreenshotAsTexture();
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".png"), capture.EncodeToPNG());
    UnityEngine.Object.Destroy(capture);
}

System.Collections.IEnumerator CaptureMovement()
{
    yield return new UnityEngine.WaitForSecondsRealtime(0.12f);
    yield return Capture("02-simulation-no-tracks");
}

void Observe()
{
    if (!session.Running)
    {
        return;
    }

    pathVisibleDuringReplay |= AnyHistoryVisible();
    pathVisibleDuringReplay |= session.GetComponentInChildren<TurnZero.LocalPathView>(true).gameObject.activeInHierarchy;
}

void Moving(TurnZero.BattleCue cue)
{
    if (cue.Kind == TurnZero.CueKind.Move && !capturedMovement)
    {
        capturedMovement = true;
        session.StartCoroutine(CaptureMovement());
    }
}

System.Collections.IEnumerator Record()
{
    try
    {
        session.Events.Focus(new TurnZero.GridCell(9, 9), true);
        session.Events.Hover(new TurnZero.GridCell(9, 9));
        yield return new UnityEngine.WaitForSecondsRealtime(0.4f);
        yield return Capture("01-placement-no-reticle");
        session.Events.AutoDeploy();
        while (session.View.Phase != TurnZero.BattlePhase.Planning)
        {
            yield return null;
        }

        session.Events.Pause();
        System.Collections.Generic.List<TurnZero.GridCell> longest = null;
        foreach (int id in new[] { 1, 2 })
        {
            session.Events.Select(id);
            TurnZero.GridCell start = session.Selected.Cell;
            int length = id == 1 ? 2 : 4;
            System.Collections.Generic.List<TurnZero.GridCell> path = null;
            foreach (TurnZero.GridCell cell in session.Match.Reachable(id, false))
            {
                System.Collections.Generic.List<TurnZero.GridCell> candidate = session.Match.Path(id, cell);
                if (candidate.Count == length && cell.X != start.X && cell.Y != start.Y)
                {
                    path = candidate;
                    break;
                }
            }

            if (path == null)
            {
                throw new System.InvalidOperationException("No valid turning path in the preview map.");
            }

            session.Events.SetAction(TurnZero.BattleAction.Move);
            session.Events.Path(path);
            if (session.View.FindOrder(id) == null)
            {
                throw new System.InvalidOperationException(session.Message);
            }

            if (id == 2)
            {
                longest = path;
            }
        }

        session.Events.Focus(longest[1], true);
        session.Events.Changed += Observe;
        session.Events.CueRequested += Moving;
        session.Events.Resolve();
        double until = UnityEngine.Time.realtimeSinceStartupAsDouble + 60;
        while ((session.Running || session.View.Phase != TurnZero.BattlePhase.Planning) &&
            UnityEngine.Time.realtimeSinceStartupAsDouble < until)
        {
            yield return null;
        }

        if (session.Running || pathVisibleDuringReplay || !capturedMovement)
        {
            throw new System.InvalidOperationException("Playback did not finish with all path overlays hidden.");
        }

        session.Events.Select(2);
        session.Events.Focus(longest[1], true);
        yield return new UnityEngine.WaitForSecondsRealtime(0.25f);
        yield return Capture("03-selected-previous-corner");
        session.Events.ClearSelection();
        if (AnyHistoryVisible())
        {
            throw new System.InvalidOperationException("An unselected route remained visible.");
        }

        session.Events.Select(3);
        if (AnyHistoryVisible())
        {
            throw new System.InvalidOperationException("A character with no movement displayed another route.");
        }

        yield return Capture("04-no-history-for-idle-character");
        session.Events.Select(2);
        TurnZero.GridCell current = session.Selected.Cell;
        TurnZero.GridCell next = current;
        foreach (TurnZero.GridCell cell in session.Match.Reachable(2, false))
        {
            if (session.Match.Path(2, cell).Count == 3)
            {
                next = cell;
                break;
            }
        }

        if (next == current)
        {
            throw new System.InvalidOperationException("No next-turn movement target.");
        }

        session.Events.SetAction(TurnZero.BattleAction.Move);
        session.Events.Hover(next);
        session.Events.Focus(current, true);
        yield return new UnityEngine.WaitForSecondsRealtime(0.25f);
        yield return Capture("05-previous-and-draft");
        session.Events.Tile(next);
        if (session.View.FindOrder(2)?.Action != TurnZero.BattleAction.Move || !AnyHistoryVisible())
        {
            throw new System.InvalidOperationException("The next reservation or previous route was missing.");
        }

        yield return Capture("06-previous-and-reserved");
        System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "capture-complete.txt"),
            "Native captures completed. No paths during playback. Only selected history after playback.\n" +
            "Selection clear and idle character hide history. Previous and next reservation remain distinct.\n" +
            "Uses real movement reservations and simulation; only startup/planning timer settings are cloned.\n");
    }
    finally
    {
        session.Events.Changed -= Observe;
        session.Events.CueRequested -= Moving;
        input.enabled = previousInput;
        UnityEngine.Application.runInBackground = previousBackground;
    }
}

session.StartCoroutine(Record());
return folder;
