using System;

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

        /// <summary>
        /// Loads the scene up to the point where <see cref="ActivateSingleScene"/> shows it. The scene
        /// <br/> that is already the current one stays as it is, as with <see cref="LoadSingleScene"/>.
        /// </summary>
        public void PreloadSingleScene(string sceneName);
        public void ActivateSingleScene(string sceneName);

        /// <summary>
        /// Loads the scene in place of every loaded one. The scene that is already the current one
        /// <br/> stays as it is: nothing is loaded, no event follows, and the awaited form returns true at
        /// <br/> once. <see cref="ReloadSingleScene"/> loads that scene again.
        /// </summary>
        public void LoadSingleScene(string sceneName);

        /// <summary>
        /// Loads the scene that <see cref="CurrentSceneName"/> gives again, for example to restart a
        /// <br/> level, in the way it was loaded: by its name, by its Addressables key, or in the editor
        /// <br/> by its asset path. It raises the events of a single scene load, and
        /// <br/> <see cref="ISceneLoaderEventBus.OnSingleSceneChanged"/> gives the same name twice. The
        /// <br/> scene that was open when the loader was created is loaded by its name, so it has to be in
        /// <br/> the build. While the reload runs, giving the command again changes nothing.
        /// </summary>
        /// <exception cref="NotSupportedException">
        /// The implementation of this interface does not define the method.
        /// </exception>
        public void ReloadSingleScene()
            => throw new NotSupportedException($"{GetType().Name} does not define {nameof(ReloadSingleScene)}.");

        /// <summary>
        /// Loads the scene up to the point where <see cref="ActivateAdditiveScene"/> shows it. Until
        /// <br/> then, Unity ends no scene command given after this one except another preload: such a
        /// <br/> command logs what it waits for and ends after the activation, and an awaited one is
        /// <br/> rejected with <see cref="SceneCommandRejectReason.ActivationPending"/>.
        /// </summary>
        public void PreloadAdditiveScene(string sceneName);
        public void ActivateAdditiveScene(string sceneName);
        public void LoadAdditiveScene(string sceneName);
        public void UnloadAdditiveScene(string sceneName);
    }
}
