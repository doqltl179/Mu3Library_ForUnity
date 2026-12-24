#if MU3LIBRARY_UNITASK_SUPPORT
using Cysharp.Threading.Tasks;
using Unity.Notifications;

namespace Mu3Library.Notifications
{
    public partial class NotificationManager
    {
        public async UniTask<NotificationsPermissionStatus> RequestPermissionAsync()
        {
            if (!IsUsable())
            {
                return NotificationsPermissionStatus.Denied;
            }

            NotificationsPermissionRequest request = NotificationCenter.RequestPermission();
            if (ReadStatus(request) == NotificationsPermissionStatus.RequestPending)
            {
                // A disposed manager stops waiting and answers with whatever the request
                // reports at that moment, mirroring how the callback path goes quiet.
                await UniTask.WaitUntil(() => _isDisposed || ReadStatus(request) != NotificationsPermissionStatus.RequestPending);
            }

            return ReadStatus(request);
        }

        public async UniTask<Notification?> GetLastRespondedNotificationAsync()
        {
            if (!IsUsable())
            {
                return null;
            }

            QueryLastRespondedNotificationOp operation = NotificationCenter.QueryLastRespondedNotification();
            if (operation.keepWaiting)
            {
                // keepWaiting, not State, for the reason WatchQuery gives.
                await UniTask.WaitUntil(() => _isDisposed || !operation.keepWaiting);
            }

            if (_isDisposed)
            {
                return null;
            }

            return ResolveQuery(operation);
        }
    }
}
#endif
