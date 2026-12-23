#if MU3LIBRARY_UNITASK_SUPPORT && MU3LIBRARY_ADDRESSABLES_SUPPORT
using Cysharp.Threading.Tasks;

namespace Mu3Library.Scene
{
    public partial class SceneLoader
    {
        public UniTask<bool> PreloadSingleSceneWithAddressablesAsync(string key)
        {
            return RunSceneCommandAsync(
                key,
                startCommand: name => TryPreloadSingleSceneWithAddressables(name, autoActivate: false),
                isCompleted: IsSingleAddressableScenePreloaded,
                findOperation: FindSingleSceneOperation);
        }

        public UniTask<bool> ActivateSingleSceneWithAddressablesAsync(string key)
        {
            return RunSceneCommandAsync(
                key,
                startCommand: TryActivateSingleSceneWithAddressables,
                isCompleted: IsSingleAddressableSceneLoaded,
                findOperation: FindSingleSceneOperation);
        }

        public UniTask<bool> LoadSingleSceneWithAddressablesAsync(string key)
        {
            return RunSceneCommandAsync(
                key,
                startCommand: name => TryPreloadSingleSceneWithAddressables(name, autoActivate: true),
                isCompleted: IsSingleAddressableSceneLoaded,
                findOperation: FindSingleSceneOperation);
        }

        public UniTask<bool> PreloadAdditiveSceneWithAddressablesAsync(string key)
        {
            return RunSceneCommandAsync(
                key,
                startCommand: name => TryPreloadAdditiveSceneWithAddressables(name, autoActivate: false),
                isCompleted: IsAdditiveScenePreloaded,
                findOperation: FindAdditiveSceneLoad);
        }

        public UniTask<bool> ActivateAdditiveSceneWithAddressablesAsync(string key)
        {
            return RunSceneCommandAsync(
                key,
                startCommand: name => TryActivateAdditiveSceneWithAddressables(name, isAwaited: true),
                isCompleted: IsAdditiveSceneLoaded,
                findOperation: FindAdditiveSceneLoad);
        }

        public UniTask<bool> LoadAdditiveSceneWithAddressablesAsync(string key)
        {
            return RunSceneCommandAsync(
                key,
                startCommand: name => TryPreloadAdditiveSceneWithAddressables(name, autoActivate: true, isAwaited: true),
                isCompleted: IsAdditiveSceneLoaded,
                findOperation: FindAdditiveSceneLoad);
        }

        public UniTask<bool> UnloadAdditiveSceneWithAddressablesAsync(string key, bool autoReleaseHandle = true)
        {
            return RunSceneCommandAsync(
                key,
                startCommand: name => TryStartUnloadAdditiveSceneWithAddressables(name, autoReleaseHandle, isAwaited: true),
                isCompleted: IsAdditiveSceneUnloaded,
                findOperation: FindAdditiveSceneUnload);
        }

        private bool IsSingleAddressableScenePreloaded(string key)
        {
            if (IsSingleSceneAlreadyCurrent(key, _currentSingleSceneStatusName))
            {
                return true;
            }

            return TryGetSingleSceneOperation(out SceneOperation operation)
                && operation.SceneName == key
                && (operation.Phase == ScenePhase.Preloaded || operation.Phase == ScenePhase.Activating || operation.Phase == ScenePhase.Loaded);
        }

        private bool IsSingleAddressableSceneLoaded(string key)
        {
            if (IsSingleSceneAlreadyCurrent(key, _currentSingleSceneStatusName))
            {
                return true;
            }

            return TryGetSingleSceneOperation(out SceneOperation operation)
                && operation.SceneName == key
                && operation.Phase == ScenePhase.Loaded;
        }
    }
}
#endif
