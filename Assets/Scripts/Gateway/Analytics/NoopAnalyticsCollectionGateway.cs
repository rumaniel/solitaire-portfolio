namespace Gateway.Analytics
{
    /// <summary>No-op fallback for platforms without Firebase Analytics (WebGL and the Editor). Calls are swallowed silently.</summary>
    public class NoopAnalyticsCollectionGateway : IAnalyticsCollectionGateway
    {
        public void SetCollectionEnabled(bool enabled) { }
    }
}
