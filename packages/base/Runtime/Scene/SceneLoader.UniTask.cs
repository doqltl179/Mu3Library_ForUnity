#if MU3LIBRARY_UNITASK_SUPPORT
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;

namespace Mu3Library.Scene
{
    public partial class SceneLoader
    {
        public UniTask<bool> PreloadSingleSceneAsync(string sceneName)
        {
            return RunSceneCommandAsync(
                sceneName,
                startCommand: name => TryPreloadSingleScene(name, autoActivate: false),
                isCompleted: IsSingleScenePreloaded,
                findOperation: FindSingleSceneOperation);
        }

        public UniTask<bool> ActivateSingleSceneAsync(string sceneName)
        {
            return RunSceneCommandAsync(
                sceneName,
                startCommand: TryActivateSingleScene,
                isCompleted: IsSingleSceneLoaded,
                findOperation: FindSingleSceneOperation);
        }

        public UniTask<bool> LoadSingleSceneAsync(string sceneName)
        {
            return RunSceneCommandAsync(
                sceneName,
                startCommand: name => TryPreloadSingleScene(name, autoActivate: true),
                isCompleted: IsSingleSceneLoaded,
                findOperation: FindSingleSceneOperation);
        }

        public UniTask<bool> ReloadSingleSceneAsync()
        {
            // The scene stands before and after a reload that fails, so only the load itself tells
            // whether the scene came again.
            return RunSceneCommandAsync(
                _currentSingleSceneStatusName,
                startCommand: _ => TryReloadSingleScene(),
                isCompleted: _ => false,
                findOperation: FindSingleSceneOperation);
        }

        public UniTask<bool> PreloadAdditiveSceneAsync(string sceneName)
        {
            return RunSceneCommandAsync(
                sceneName,
                startCommand: name => TryPreloadAdditiveScene(name, autoActivate: false),
                isCompleted: IsAdditiveScenePreloaded,
                findOperation: FindAdditiveSceneLoad);
        }

        public UniTask<bool> ActivateAdditiveSceneAsync(string sceneName)
        {
            return RunSceneCommandAsync(
                sceneName,
                startCommand: name => TryActivateAdditiveScene(name, isAwaited: true),
                isCompleted: IsAdditiveSceneLoaded,
                findOperation: FindAdditiveSceneLoad);
        }

        public UniTask<bool> LoadAdditiveSceneAsync(string sceneName)
        {
            return RunSceneCommandAsync(
                sceneName,
                startCommand: name => TryPreloadAdditiveScene(name, autoActivate: true, isAwaited: true),
                isCompleted: IsAdditiveSceneLoaded,
                findOperation: FindAdditiveSceneLoad);
        }

        public UniTask<bool> UnloadAdditiveSceneAsync(string sceneName)
        {
            return RunSceneCommandAsync(
                sceneName,
                startCommand: name => TryStartUnloadAdditiveScene(name, isAwaited: true),
                isCompleted: IsAdditiveSceneUnloaded,
                findOperation: FindAdditiveSceneUnload);
        }

        /// <param name="findOperation">Gives the running operation that the command waits for, or null.</param>
        private async UniTask<bool> RunSceneCommandAsync(
            string sceneName,
            Func<string, bool> startCommand,
            Func<string, bool> isCompleted,
            Func<string, SceneOperation> findOperation)
        {
            if (!startCommand(sceneName))
            {
                return false;
            }

            if (isCompleted(sceneName))
            {
                return true;
            }

            SceneOperation operation = findOperation(sceneName);
            if (operation == null)
            {
                return false;
            }

            // The operation answers for itself once it ended, since a handler may have given the next
            // command by then, which moves the status of the scene on.
            await UniTask.WaitUntil(() =>
                operation.HasUnitySceneEvent || isCompleted(sceneName) || findOperation(sceneName) != operation);
            return operation.HasUnitySceneEvent || isCompleted(sceneName);
        }

        private bool IsSingleScenePreloaded(string sceneName)
        {
            return TryGetSingleSceneStatus(out SceneStatus status)
                && status.SceneName == sceneName
                && (status.Phase == ScenePhase.Preloaded || status.Phase == ScenePhase.Activating || status.Phase == ScenePhase.Loaded);
        }

        private bool IsSingleSceneLoaded(string sceneName)
        {
            return TryGetSingleSceneStatus(out SceneStatus status)
                && status.SceneName == sceneName
                && status.Phase == ScenePhase.Loaded;
        }

        private SceneOperation FindSingleSceneOperation(string sceneName)
        {
            return TryGetSingleSceneOperation(out SceneOperation operation) && operation.SceneName == sceneName ? operation : null;
        }

        private bool IsAdditiveScenePreloaded(string sceneName)
        {
            return TryGetAdditiveSceneStatus(sceneName, out SceneStatus status)
                && (status.Phase == ScenePhase.Preloaded || status.Phase == ScenePhase.Activating || status.Phase == ScenePhase.Loaded);
        }

        private bool IsAdditiveSceneLoaded(string sceneName)
        {
            return TryGetAdditiveSceneStatus(sceneName, out SceneStatus status)
                && status.Phase == ScenePhase.Loaded;
        }

        private bool IsAdditiveSceneUnloaded(string sceneName)
        {
            return !TryGetAdditiveSceneStatus(sceneName, out _);
        }

        private SceneOperation FindAdditiveSceneLoad(string sceneName)
        {
            return TryGetAdditiveSceneOperation(sceneName, out SceneOperation operation) && !operation.IsUnload ? operation : null;
        }

        private SceneOperation FindAdditiveSceneUnload(string sceneName)
        {
            return TryGetAdditiveSceneOperation(sceneName, out SceneOperation operation) && operation.IsUnload ? operation : null;
        }
    }
}
#endif
