TurnZero.BattleSession session = UnityEngine.Object.FindFirstObjectByType<TurnZero.BattleSession>();
if (!session.RevealAll)
{
    session.Events.Reveal();
}

session.Events.ClearSelection();
TurnZero.LocalBattleCamera rig = session.GetComponentInChildren<TurnZero.LocalBattleCamera>();
rig.enabled = false;
Camera camera = rig.Camera;
camera.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled = false;
camera.transform.position = new Vector3(46, 60, -66);
camera.transform.LookAt(Vector3.zero);
camera.orthographic = true;
camera.orthographicSize = 53;
camera.farClipPlane = 300;
foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
{
    canvas.gameObject.SetActive(false);
}

return "Overview uses debug full visibility and a temporary camera; no assets changed.";
