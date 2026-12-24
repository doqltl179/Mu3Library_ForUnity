using System.Collections;
using Mu3Library.Notifications;
using NUnit.Framework;
using Unity.Notifications;
using UnityEngine;
using UnityEngine.TestTools;
#if MU3LIBRARY_UNITASK_SUPPORT
using Cysharp.Threading.Tasks;
#endif

namespace Mu3Library.Tests
{
    /// <summary>
    /// A game asks which notification opened it as it starts, when the platform has no answer yet. A test starts
    /// <br/> too late for that, so the questions are asked as play mode starts and the tests read the answers.
    /// </summary>
    public class LastRespondedNotificationTests
    {
        private const int MaxFrames = 10;

        private static NotificationManager s_manager;
        private static int s_askedFrame;
        private static bool s_isCallbackAnswered;
        private static Notification? s_callbackAnswer;
#if MU3LIBRARY_UNITASK_SUPPORT
        private static UniTask<Notification?>.Awaiter s_awaiter;
#endif



        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AskAsPlayModeStarts()
        {
            s_manager = new NotificationManager();
            s_manager.Initialize("tests", "Tests", "Notifications of the tests");

            s_askedFrame = Time.frameCount;
            s_isCallbackAnswered = false;
            s_manager.GetLastRespondedNotification(notification =>
            {
                s_isCallbackAnswered = true;
                s_callbackAnswer = notification;
            });
#if MU3LIBRARY_UNITASK_SUPPORT
            s_awaiter = s_manager.GetLastRespondedNotificationAsync().GetAwaiter();
#endif
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            s_manager.Dispose();
        }

        [UnityTest]
        public IEnumerator GetLastRespondedNotification_AskedAtLaunch_AnswersWithinAFewFrames()
        {
            // The platform's query is pending only up to its third frame.
            Assert.Less(s_askedFrame, 3);

            for (int i = 0; i < MaxFrames && !s_isCallbackAnswered; i++)
            {
                yield return null;
            }

            Assert.IsTrue(s_isCallbackAnswered, "The callback did not run.");
            Assert.IsNull(s_callbackAnswer);
        }

#if MU3LIBRARY_UNITASK_SUPPORT
        [UnityTest]
        public IEnumerator GetLastRespondedNotificationAsync_AskedAtLaunch_AnswersWithinAFewFrames()
        {
            Assert.Less(s_askedFrame, 3);

            for (int i = 0; i < MaxFrames && !s_awaiter.IsCompleted; i++)
            {
                yield return null;
            }

            Assert.IsTrue(s_awaiter.IsCompleted, "The await did not end.");
            Assert.IsNull(s_awaiter.GetResult());
        }
#endif
    }
}
