namespace Model.Stats
{
    public class SessionStats
    {
        public int Score;
        public int MoveCount;
        public float ElapsedSeconds;
        public bool UndoUsed;
        public bool HintUsed;
        public int HintCount;
        public bool IsWon;
        public bool IsFinished;

        /// <summary>Null when the game came from a save written before traces existed: its undos and reveals are
        /// unknown, not zero.</summary>
        public RunTrace Trace;

        public SessionStats Snapshot() => (SessionStats)MemberwiseClone();
    }
}
