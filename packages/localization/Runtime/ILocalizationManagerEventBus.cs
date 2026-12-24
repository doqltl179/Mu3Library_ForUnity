using System;
using Mu3Library.Foundation.Event;
using UnityEngine.Localization;

namespace Mu3Library.Localization
{
    public interface ILocalizationManagerEventBus
    {
        /// <summary>
        /// Raised once an initialization is over, whether it succeeded or failed.
        /// <br/> <see cref="ILocalizationManager.IsInitialized"/> and <see cref="OnInitializeResult"/> tell which.
        /// </summary>
        public event Action OnInitialized;
        /// <summary>
        /// Raised after <see cref="OnInitialized"/> with whether the initialization succeeded and, when it
        /// <br/> failed, the error message.
        /// </summary>
        public event Action<bool, string> OnInitializeResult;
        public event Action<float> OnInitializeProgress;
        /// <summary>
        /// Raised for every selected locale change, including one made outside this manager.
        /// <br/> The manager keeps the subscription on the Localization package for its whole life
        /// <br/> and takes it back off in <see cref="IDisposable.Dispose"/>.
        /// </summary>
        public event Action<Locale> OnLocaleChanged;

        public ISubscriptionInfo SubscribeOnInitializedOnce(Action callback);
        public ISubscriptionInfo SubscribeOnInitializedOnce(Action callback, Action onDisposed);
        public ISubscriptionInfo SubscribeOnInitializeResultOnce(Action<bool, string> callback);
        public ISubscriptionInfo SubscribeOnInitializeResultOnce(Action<bool, string> callback, Action onDisposed);
    }
}
