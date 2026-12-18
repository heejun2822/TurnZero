namespace TurnZero
{
    // Describes one observed movement step for playback, independently of combat state.
    public readonly struct BattleMovementSegment
    {
        public float StartedAt { get; }
        public float Seconds { get; }
        public float EndsAt => StartedAt + Seconds;
        public bool StartsPath { get; }
        public bool ContinuesPath { get; }
        public GridCell NextDirection { get; }

        public BattleMovementSegment(
            float startedAt, float seconds, bool startsPath, bool continuesPath, GridCell nextDirection)
        {
            StartedAt = startedAt;
            Seconds = seconds;
            StartsPath = startsPath;
            ContinuesPath = continuesPath;
            NextDirection = nextDirection;
        }
    }
}
