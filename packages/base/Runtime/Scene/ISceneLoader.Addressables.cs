#if MU3LIBRARY_ADDRESSABLES_SUPPORT
using UnityEngine.SceneManagement;

namespace Mu3Library.Scene
{
    public partial interface ISceneLoader
    {
        public void PreloadSingleSceneWithAddressables(string key);
        public void ActivateSingleSceneWithAddressables(string key);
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
