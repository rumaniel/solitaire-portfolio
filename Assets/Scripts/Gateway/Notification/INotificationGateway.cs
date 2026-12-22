using System;
using Cysharp.Threading.Tasks;

namespace Gateway.Notification
{
    /// <summary>Local (on-device) notifications. Nothing is sent to or from a server.</summary>
    public interface INotificationGateway
    {
        /// <summary>False on platforms without local notifications (WebGL, Editor).</summary>
        bool IsSupported { get; }

        /// <summary>Asks the system for permission to post, showing its dialog when it still can.</summary>
        /// <returns>True when the app may post notifications.</returns>
        UniTask<bool> RequestPermissionAsync();

        /// <summary>Schedules a notification, replacing a scheduled one with the same id.</summary>
        void Schedule(int id, string title, string body, DateTime fireUtc);

        void CancelAllScheduled();
    }
}
