namespace Mu3Library.Scene
{
    public enum ScenePhase
    {
        None,
        Preloading,
        Preloaded,
        Activating,
        Loaded,
        Unloading,
        Unloaded,
    }

    public readonly struct SceneStatus
    {
        public string SceneName { get; }
        public bool IsAdditive { get; }
        public ScenePhase Phase { get; }
        public float Progress { get; }

        public SceneStatus(string sceneName, bool isAdditive, ScenePhase phase, float progress)
        {
            SceneName = sceneName;
            IsAdditive = isAdditive;
            Phase = phase;
            Progress = progress;
        }
    }

    public partial interface ISceneLoader
    {
        public bool IsLoading { get; }
        public int LoadingCount { get; }
        public string CurrentSceneName { get; }

        public bool IsSceneLoadedAsAdditive(string sceneName);
        public bool TryGetSingleSceneStatus(out SceneStatus status);
        public bool TryGetAdditiveSceneStatus(string sceneName, out SceneStatus status);

        public void PreloadSingleScene(string sceneName);
        public void ActivateSingleScene(string sceneName);
        public void LoadSingleScene(string sceneName);

        /// <summary>
        /// Loads the scene up to the point where <see cref="ActivateAdditiveScene"/> shows it. While it
        /// <br/> waits for that, Unity ends no scene command given after it except another preload: such a
        /// <br/> command logs what it waits for and ends after the activation, and an awaited one is
        /// <br/> rejected with <see cref="SceneCommandRejectReason.ActivationPending"/>.
        /// </summary>
        public void PreloadAdditiveScene(string sceneName);
        public void ActivateAdditiveScene(string sceneName);
        public void LoadAdditiveScene(string sceneName);
        public void UnloadAdditiveScene(string sceneName);
    }
}
