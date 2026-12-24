#if MU3LIBRARY_UNITASK_SUPPORT
using System;
using Cysharp.Threading.Tasks;

namespace Mu3Library.Scene
{
    public partial interface ISceneLoader
    {
        /// <inheritdoc cref="PreloadSingleScene"/>
        public UniTask<bool> PreloadSingleSceneAsync(string sceneName);
        public UniTask<bool> ActivateSingleSceneAsync(string sceneName);
        /// <inheritdoc cref="LoadSingleScene"/>
        public UniTask<bool> LoadSingleSceneAsync(string sceneName);
        /// <inheritdoc cref="ReloadSingleScene"/>
        /// <returns>
        /// True once the scene came again, false when the command was rejected or an Addressables load
        /// <br/> failed.
        /// </returns>
        public UniTask<bool> ReloadSingleSceneAsync()
            => throw new NotSupportedException($"{GetType().Name} does not define {nameof(ReloadSingleSceneAsync)}.");

        public UniTask<bool> PreloadAdditiveSceneAsync(string sceneName);
        public UniTask<bool> ActivateAdditiveSceneAsync(string sceneName);
        public UniTask<bool> LoadAdditiveSceneAsync(string sceneName);
        public UniTask<bool> UnloadAdditiveSceneAsync(string sceneName);
    }
}
#endif
