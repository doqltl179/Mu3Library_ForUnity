#if MU3LIBRARY_ADDRESSABLES_SUPPORT
using UnityEngine.SceneManagement;

namespace Mu3Library.Scene
{
    public partial interface ISceneLoader
    {
        /// <summary>
        /// Loads the scene up to the point where <see cref="ActivateSingleSceneWithAddressables"/>
        /// <br/> shows it. The current scene stays as it is when it was loaded with
        /// <br/> <paramref name="key"/>, as with <see cref="LoadSingleSceneWithAddressables"/>.
        /// </summary>
        public void PreloadSingleSceneWithAddressables(string key);
        public void ActivateSingleSceneWithAddressables(string key);
        /// <summary>
        /// Loads the scene in place of every loaded one. The current scene stays as it is when it was
        /// <br/> loaded with <paramref name="key"/>: nothing is loaded, no event follows, and the awaited
        /// <br/> form returns true at once. <see cref="ReloadSingleScene"/> loads that scene again.
        /// </summary>
        public void LoadSingleSceneWithAddressables(string key);

        public void PreloadAdditiveSceneWithAddressables(string key);
        public void ActivateAdditiveSceneWithAddressables(string key);
        public void LoadAdditiveSceneWithAddressables(string key);

        /// <summary>
        /// Unloads an additive scene that was loaded with <paramref name="key"/>.
        /// </summary>
        /// <param name="autoReleaseHandle">
        /// Changes nothing. The loader gives the handle of the unload to nobody, so it is released
        /// <br/> when the unload ends either way.
        /// </param>
        public void UnloadAdditiveSceneWithAddressables(string key, bool autoReleaseHandle = true);
    }
}
#endif
