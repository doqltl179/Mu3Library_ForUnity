#if MU3LIBRARY_UNITASK_SUPPORT
using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;

namespace Mu3Library.Addressable
{
    public partial interface IAddressablesManager
    {
        /// <summary>
        /// The awaitable form of <see cref="IAddressablesManager.LoadAsset{T}"/>, except that a load that
        /// fails throws the exception Addressables reports, to every caller waiting for it, rather than
        /// handing null. The cause, such as an <see cref="InvalidKeyException"/> for a key that does not
        /// exist, can be an inner exception. A load that succeeds after its key was released returns null.
        /// </summary>
        public UniTask<T> LoadAssetAsync<T>(object key) where T : class;

        /// <summary>
        /// The awaitable form of <see cref="IAddressablesManager.LoadAssetHandle{T}"/>, except that a
        /// load that fails throws, as <see cref="LoadAssetAsync{T}"/> does, rather than handing a handle
        /// that is not valid.
        /// </summary>
        public UniTask<AssetHandle<T>> LoadAssetHandleAsync<T>(object key) where T : class;

        /// <summary>
        /// The awaitable form of <see cref="IAddressablesManager.LoadAssets{T}"/>, except that a load that
        /// fails throws, as <see cref="LoadAssetAsync{T}"/> does, rather than handing null.
        /// </summary>
        public UniTask<IList<T>> LoadAssetsAsync<T>(object key, Action<T> perAssetCallback = null);

        /// <summary>
        /// The awaitable form of <see cref="IAddressablesManager.LoadAssetsWithKeys{T}"/>, except that a
        /// load that fails throws, as <see cref="LoadAssetAsync{T}"/> does, rather than handing null. A key
        /// that matches no asset is no failure: it returns an empty dictionary.
        /// </summary>
        public UniTask<Dictionary<string, T>> LoadAssetsWithKeysAsync<T>(object key);

        public UniTask<long> GetDownloadSizeAsync(object key);
        public UniTask<long> GetDownloadSizeAsync(IEnumerable keys, Addressables.MergeMode mergeMode);

        public UniTask<IList<string>> CheckForCatalogUpdatesAsync(bool autoReleaseHandle = true);
        public UniTask<IList<IResourceLocator>> UpdateCatalogsAsync(bool autoReleaseHandle = true);
        public UniTask<IList<IResourceLocator>> UpdateCatalogsAsync(bool autoCleanBundleCache, bool autoReleaseHandle);

        /// <summary>
        /// Downloads what the key needs and completes once it is there. A download that fails throws the
        /// exception Addressables reports, whose cause can be an inner exception, whether or not
        /// <paramref name="autoReleaseHandle"/> is set.
        /// </summary>
        public UniTask DownloadDependenciesAsync(object key, Action<float> progress = null, bool autoReleaseHandle = true);

        /// <summary>
        /// Downloads what the keys need. A download that fails throws, as
        /// <see cref="DownloadDependenciesAsync(object, Action{float}, bool)"/> does.
        /// </summary>
        public UniTask DownloadDependenciesAsync(IEnumerable keys, Addressables.MergeMode mergeMode, Action<float> progress = null, bool autoReleaseHandle = true);

        /// <summary>
        /// The awaitable form of <see cref="Initialize"/>. It does not throw when the initialization
        /// failed, so read <see cref="IsInitialized"/> after it.
        /// </summary>
        public UniTask InitializeAsync();
    }
}
#endif
