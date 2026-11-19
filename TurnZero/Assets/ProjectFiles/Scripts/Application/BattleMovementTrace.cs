namespace TurnZero
{
    public readonly struct BattleMovementTrace
    {
        public int ActorId { get; }
        public GridCell? Source { get; }
        public GridCell? Target { get; }
        public bool IsPortal { get; }

        internal BattleMovementTrace(BattleCue cue)
        {
            ActorId = cue.ActorId;
            Source = cue.SourceVisible ? cue.Source : (GridCell?)null;
            Target = cue.TargetVisible ? cue.Target : (GridCell?)null;
            IsPortal = cue.Kind == CueKind.Portal;
        }
    }
}
