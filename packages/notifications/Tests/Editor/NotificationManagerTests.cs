using Mu3Library.Notifications;
using NUnit.Framework;
using Unity.Notifications;
#if MU3LIBRARY_UNITASK_SUPPORT
using Cysharp.Threading.Tasks;
#endif

namespace Mu3Library.Tests
{
    public class NotificationManagerTests
    {
        private NotificationManager _manager;



        [SetUp]
        public void SetUp()
        {
            _manager = new NotificationManager();
            _manager.Initialize("tests", "Tests", "Notifications of the tests");
        }

        [TearDown]
        public void TearDown()
        {
            _manager.Dispose();
        }

        // Nobody can answer the request in the editor, so a start that waits for the answer would stop there.
        [Test]
        public void RequestPermission_InTheEditor_AnswersDeniedAtOnce()
        {
            NotificationsPermissionStatus? answer = null;
            _manager.RequestPermission(status => answer = status);

            Assert.AreEqual(NotificationsPermissionStatus.Denied, answer);
        }

#if MU3LIBRARY_UNITASK_SUPPORT
        [Test]
        public void RequestPermissionAsync_InTheEditor_AnswersDeniedAtOnce()
        {
            UniTask<NotificationsPermissionStatus>.Awaiter awaiter = _manager.RequestPermissionAsync().GetAwaiter();

            Assert.IsTrue(awaiter.IsCompleted, "The request has no answer.");
            Assert.AreEqual(NotificationsPermissionStatus.Denied, awaiter.GetResult());
        }
#endif
    }
}
