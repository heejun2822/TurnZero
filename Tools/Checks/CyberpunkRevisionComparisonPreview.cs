// Stage the current planning view, then use capture_game_view with source=screen.
TurnZero.BattleSession session = UnityEngine.Object.FindAnyObjectByType<TurnZero.BattleSession>();
if (session.Match.Phase != TurnZero.BattlePhase.Planning)
{
    throw new System.InvalidOperationException("Wait for planning before staging the view");
}
if (!session.Paused)
{
    session.Events.Pause();
}

if (!session.RevealAll)
{
    session.Events.Reveal();
}

session.Events.Focus(new TurnZero.GridCell(10, 11), true);
session.Events.Zoom(0.2f);
TurnZero.BattleView view = session.View;
TurnZero.GridCell[] positions =
{
    new TurnZero.GridCell(8, 10), new TurnZero.GridCell(9, 10), new TurnZero.GridCell(10, 10),
    new TurnZero.GridCell(9, 12), new TurnZero.GridCell(11, 10), new TurnZero.GridCell(11, 14),
    new TurnZero.GridCell(12, 14), new TurnZero.GridCell(12, 13), new TurnZero.GridCell(11, 15),
    new TurnZero.GridCell(10, 14)
};
int slot = 0;
foreach (TurnZero.BattleUnit unit in view.Units)
{
    unit.Cell = positions[slot++];
}

view.OwnBase.Cell = new TurnZero.GridCell(8, 9);
view.EnemyBase.Cell = new TurnZero.GridCell(10, 17);
view.Items.Add(new TurnZero.GroundItem { Id = 9901, Cell = new TurnZero.GridCell(8, 11) });
view.Structures.Add(new TurnZero.BattleStructure
{
    Id = 9902, Owner = 0, Cell = new TurnZero.GridCell(8, 12), Health = 5,
    Kind = TurnZero.StructureKind.PortalEntrance, Completed = true
});
view.Structures.Add(new TurnZero.BattleStructure
{
    Id = 9903, Owner = 0, Cell = new TurnZero.GridCell(11, 12), Health = 5,
    Kind = TurnZero.StructureKind.PortalExit, Completed = true
});
view.Structures.Add(new TurnZero.BattleStructure
{
    Id = 9904, Owner = 0, Cell = new TurnZero.GridCell(10, 9), Health = 3,
    Kind = TurnZero.StructureKind.Beacon, Completed = true
});
session.GetComponentInChildren<TurnZero.LocalActorsView>().Render(view);
session.GetComponentInChildren<TurnZero.LocalWorldMarkersView>().Render(view);

TurnZero.LocalBattleEffectsView effects = session.GetComponentInChildren<TurnZero.LocalBattleEffectsView>();
effects.Clear();
effects.Render(view);
return new { map = session.MapIndex, structures = view.Structures.Count };
