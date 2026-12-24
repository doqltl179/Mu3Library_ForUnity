using System;
using Mu3Library.Foundation.Event;

namespace Mu3Library.Addressable
{
    public interface IAddressablesManagerEventBus
    {
        /// <summary>
        /// Raised once an initialization is over, whether it succeeded or failed.
        /// <see cref="IAddressablesManager.IsInitialized"/> and <see cref="OnInitializeResult"/> tell which.
        /// </summary>
        public event Action OnInitialized;
        /// <summary>
        /// Raised after <see cref="OnInitialized"/> with whether the initialization succeeded and, when it
        /// failed, the error message.
        /// </summary>
        public event Action<bool, string> OnInitializeResult;
        public event Action<float> OnInitializeProgress;
        public event Action<float> OnDownloadProgress;

        public ISubscriptionInfo SubscribeOnInitializedOnce(Action callback);
        public ISubscriptionInfo SubscribeOnInitializedOnce(Action callback, Action onDisposed);
        public ISubscriptionInfo SubscribeOnInitializeResultOnce(Action<bool, string> callback);
        public ISubscriptionInfo SubscribeOnInitializeResultOnce(Action<bool, string> callback, Action onDisposed);
    }
}
