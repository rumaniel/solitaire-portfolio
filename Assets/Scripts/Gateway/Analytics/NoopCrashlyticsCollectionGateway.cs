namespace Gateway.Analytics
{
    /// <summary>No-op fallback for platforms without Firebase Crashlytics (WebGL and the Editor). Calls are swallowed silently.</summary>
    public class NoopCrashlyticsCollectionGateway : ICrashlyticsCollectionGateway
    {
        public void SetCollectionEnabled(bool enabled) { }
    }
}
