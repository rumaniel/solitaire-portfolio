namespace Component.Celebration
{
    /// <summary>A sound a win show makes at a moment.</summary>
    public readonly struct ShowSound
    {
        public float Time { get; }

        /// <summary>A key of <see cref="Data.Audio.AudioCatalog"/>.</summary>
        public string Key { get; }

        public ShowSound(float time, string key)
        {
            Time = time;
            Key = key;
        }
    }
}
