#if UNITY_ANDROID
using System;
using Cysharp.Threading.Tasks;
using Unity.Notifications.Android;

namespace Gateway.Notification
{
    public sealed class AndroidNotificationGateway : INotificationGateway
    {
        private const string ChannelId = "daily_reminder";

        // Android shows this name in the app's system notification settings; it is registered once and the
        // system keeps the first name, so it stays in English rather than following the in-game language.
        private const string ChannelName = "Daily Challenge reminder";

        private bool channelRegistered;

        public bool IsSupported => true;

        public async UniTask<bool> RequestPermissionAsync()
        {
            var request = new PermissionRequest();
            await UniTask.WaitWhile(() => request.Status == PermissionStatus.RequestPending);
            return request.Status == PermissionStatus.Allowed;
        }

        public void Schedule(int id, string title, string body, DateTime fireUtc)
        {
            EnsureChannel();
            var notification = new AndroidNotification(title, body, fireUtc.ToLocalTime())
            {
                ShouldAutoCancel = true,
            };
            AndroidNotificationCenter.SendNotificationWithExplicitID(notification, ChannelId, id);
        }

        public void CancelAllScheduled() => AndroidNotificationCenter.CancelAllScheduledNotifications();

        private void EnsureChannel()
        {
            if (channelRegistered) return;
            AndroidNotificationCenter.RegisterNotificationChannel(
                new AndroidNotificationChannel(ChannelId, ChannelName, ChannelName, Importance.Default));
            channelRegistered = true;
        }
    }
}
#endif
