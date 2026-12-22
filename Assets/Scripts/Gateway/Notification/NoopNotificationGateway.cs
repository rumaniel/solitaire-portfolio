using System;
using Cysharp.Threading.Tasks;

namespace Gateway.Notification
{
    public sealed class NoopNotificationGateway : INotificationGateway
    {
        public bool IsSupported => false;

        public UniTask<bool> RequestPermissionAsync() => UniTask.FromResult(false);

        public void Schedule(int id, string title, string body, DateTime fireUtc) { }

        public void CancelAllScheduled() { }
    }
}
