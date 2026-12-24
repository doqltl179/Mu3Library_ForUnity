using System;
using System.Collections.Generic;
using Mu3Library.DI;
using Mu3Library.Foundation.Event;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mu3Library.Scene
{
    public partial class SceneLoader : IUpdatable, ISceneLoader, ISceneLoaderEventBus, IDisposable
    {
        private partial class SceneOperation
        {
            public string SceneName;
            public string ResolvedSceneName;
            public bool IsAdditive;
            public bool IsUnload;
            public bool AutoActivate;
            public bool ActivationRequested;
            public ScenePhase Phase;
            public float Progress;
            public bool HasReportedStatus;
            public ScenePhase LastReportedPhase;
            public float LastReportedProgress;
            public bool HasCompletionResult;
            public bool CompletedSuccessfully;
            // The scene itself rather than Scene.handle: the handle changed from int to
            // SceneHandle, and Unity 6.5 rejects converting between the two.
            public UnityEngine.SceneManagement.Scene UnityScene;
            public bool HasUnitySceneEvent;
            public AsyncOperation Operation;
            // The load's turn among the scene operations Unity runs, NotQueued until it is known.
            public int QueueOrder = NotQueued;
        }

        private const string UnnamedAddressableScene = "UnnamedAddressableScene";
        private const float BuiltInScenePreloadCompletionProgress = 0.9f;
        private const int NotQueued = int.MaxValue;

        public int LoadingCount => GetTrackedOperationCount();
        public bool IsLoading => LoadingCount > 0;

        private string _currentSceneName = "";
        private string _currentSingleSceneStatusName = "";
        public string CurrentSceneName => _currentSceneName;

        // The load that brought the current single scene, which a reload repeats, or null while the
        // scene is the one the loader started in.
        private SceneOperation _currentSingleSceneLoad = null;

        private readonly HashSet<string> _currentAdditiveScenes = new();

        private int _nextQueueOrder = 0;
        private SceneOperation _singleSceneOperation = null;
        private readonly Dictionary<string, SceneOperation> _loadAdditiveSceneOperations = new();
        private readonly Dictionary<string, SceneOperation> _unloadAdditiveSceneOperations = new();

        private readonly SubscribeHandler _subscribeHandler = new();

        private readonly Queue<Action> _pendingEvents = new();
        private bool _isRaisingEvents = false;

        public event Action<string> OnSingleSceneLoadStarted;
        public event Action<string, float> OnSingleScenePreloadProgress;
        public event Action<string> OnSingleScenePreloaded;
        public event Action<string> OnSingleSceneLoaded;
        public event Action<string, string> OnSingleSceneChanged;
        public event Action<SceneLifecycleInfo> OnSingleSceneLifecycle;

        public event Action<string> OnAdditiveSceneLoadStarted;
        public event Action<string, float> OnAdditiveScenePreloadProgress;
        public event Action<string> OnAdditiveScenePreloaded;
        public event Action<string> OnAdditiveSceneLoaded;
        public event Action<SceneLifecycleInfo> OnAdditiveSceneLifecycle;

        public event Action<string, float> OnAdditiveSceneUnloadProgress;
        public event Action<string> OnAdditiveSceneUnloaded;

        public event Action<SceneCommandRejectedInfo> OnSceneCommandRejected;



        public SceneLoader()
        {
            _currentSceneName = SceneManager.GetActiveScene().name;
            _currentSingleSceneStatusName = _currentSceneName;

            SceneManager.sceneLoaded += HandleUnitySceneLoaded;
            SceneManager.sceneUnloaded += HandleUnitySceneUnloaded;
        }

        public void Dispose()
        {
            _subscribeHandler.Dispose();

            SceneManager.sceneLoaded -= HandleUnitySceneLoaded;
            SceneManager.sceneUnloaded -= HandleUnitySceneUnloaded;
        }

        public void Update()
        {
            UpdateSingleSceneOperation();
            UpdateLoadAdditiveOperations();
            UpdateUnloadAdditiveOperations();
#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            UpdateAddressablesOperations();
#endif
        }

        private void HandleUnitySceneLoaded(UnityEngine.SceneManagement.Scene scene, LoadSceneMode _)
        {
            if (TryEmitSingleSceneLoadedFromUnityEvent(scene))
            {
                return;
            }

            TryEmitAdditiveSceneLoadedFromUnityEvent(scene);
        }

        private void HandleUnitySceneUnloaded(UnityEngine.SceneManagement.Scene scene)
        {
            TryEmitAdditiveSceneUnloadedFromUnityEvent(scene);
        }

        #region Utility
        public bool IsSceneLoadedAsAdditive(string sceneName)
        {
            return _currentAdditiveScenes.Contains(sceneName);
        }

        public bool TryGetSingleSceneStatus(out SceneStatus status)
        {
            if (TryGetSingleSceneOperation(out SceneOperation operation))
            {
                status = CreateStatus(operation);
                return true;
            }

            if (!string.IsNullOrEmpty(_currentSceneName))
            {
                status = new SceneStatus(_currentSceneName, false, ScenePhase.Loaded, 1.0f);
                return true;
            }

            status = default;
            return false;
        }

        public bool TryGetAdditiveSceneStatus(string sceneName, out SceneStatus status)
        {
            if (TryGetAdditiveSceneOperation(sceneName, out SceneOperation operation))
            {
                status = CreateStatus(operation);
                return true;
            }

            if (_currentAdditiveScenes.Contains(sceneName))
            {
                status = new SceneStatus(sceneName, true, ScenePhase.Loaded, 1.0f);
                return true;
            }

            status = default;
            return false;
        }

        public void PreloadSingleScene(string sceneName)
        {
            TryPreloadSingleScene(sceneName, autoActivate: false);
        }

        public void ActivateSingleScene(string sceneName)
        {
            TryActivateSingleScene(sceneName);
        }

        public void LoadSingleScene(string sceneName)
        {
            TryPreloadSingleScene(sceneName, autoActivate: true);
        }

        public void ReloadSingleScene()
        {
            TryReloadSingleScene();
        }

        public void PreloadAdditiveScene(string sceneName)
        {
            TryPreloadAdditiveScene(sceneName, autoActivate: false);
        }

        public void ActivateAdditiveScene(string sceneName)
        {
            TryActivateAdditiveScene(sceneName);
        }

        public void LoadAdditiveScene(string sceneName)
        {
            TryPreloadAdditiveScene(sceneName, autoActivate: true);
        }

        public void UnloadAdditiveScene(string sceneName)
        {
            TryStartUnloadAdditiveScene(sceneName);
        }

        public ISubscriptionInfo SubscribeOnSingleSceneLoadStartedOnce(Action<string> callback)
            => SubscribeOnSingleSceneLoadStartedOnce(callback, null);

        public ISubscriptionInfo SubscribeOnSingleSceneLoadStartedOnce(Action<string> callback, Action onDisposed)
            => _subscribeHandler.SubscribeOnce(
                handler => OnSingleSceneLoadStarted += handler,
                handler => OnSingleSceneLoadStarted -= handler,
                callback,
                onDisposed);

        public ISubscriptionInfo SubscribeOnSingleScenePreloadedOnce(Action<string> callback)
            => SubscribeOnSingleScenePreloadedOnce(callback, null);

        public ISubscriptionInfo SubscribeOnSingleScenePreloadedOnce(Action<string> callback, Action onDisposed)
            => _subscribeHandler.SubscribeOnce(
                handler => OnSingleScenePreloaded += handler,
                handler => OnSingleScenePreloaded -= handler,
                callback,
                onDisposed);

        public ISubscriptionInfo SubscribeOnSingleSceneLoadedOnce(Action<string> callback)
            => SubscribeOnSingleSceneLoadedOnce(callback, null);

        public ISubscriptionInfo SubscribeOnSingleSceneLoadedOnce(Action<string> callback, Action onDisposed)
            => _subscribeHandler.SubscribeOnce(
                handler => OnSingleSceneLoaded += handler,
                handler => OnSingleSceneLoaded -= handler,
                callback,
                onDisposed);

        public ISubscriptionInfo SubscribeOnSingleSceneChangedOnce(Action<string, string> callback)
            => SubscribeOnSingleSceneChangedOnce(callback, null);

        public ISubscriptionInfo SubscribeOnSingleSceneChangedOnce(Action<string, string> callback, Action onDisposed)
            => _subscribeHandler.SubscribeOnce(
                handler => OnSingleSceneChanged += handler,
                handler => OnSingleSceneChanged -= handler,
                callback,
                onDisposed);

        public ISubscriptionInfo SubscribeOnSingleSceneLifecycleOnce(Action<SceneLifecycleInfo> callback)
            => SubscribeOnSingleSceneLifecycleOnce(callback, null);

        public ISubscriptionInfo SubscribeOnSingleSceneLifecycleOnce(Action<SceneLifecycleInfo> callback, Action onDisposed)
            => _subscribeHandler.SubscribeOnce(
                handler => OnSingleSceneLifecycle += handler,
                handler => OnSingleSceneLifecycle -= handler,
                callback,
                onDisposed);

        public ISubscriptionInfo SubscribeOnAdditiveSceneLoadStartedOnce(Action<string> callback)
            => SubscribeOnAdditiveSceneLoadStartedOnce(callback, null);

        public ISubscriptionInfo SubscribeOnAdditiveSceneLoadStartedOnce(Action<string> callback, Action onDisposed)
            => _subscribeHandler.SubscribeOnce(
                handler => OnAdditiveSceneLoadStarted += handler,
                handler => OnAdditiveSceneLoadStarted -= handler,
                callback,
                onDisposed);

        public ISubscriptionInfo SubscribeOnAdditiveScenePreloadedOnce(Action<string> callback)
            => SubscribeOnAdditiveScenePreloadedOnce(callback, null);

        public ISubscriptionInfo SubscribeOnAdditiveScenePreloadedOnce(Action<string> callback, Action onDisposed)
            => _subscribeHandler.SubscribeOnce(
                handler => OnAdditiveScenePreloaded += handler,
                handler => OnAdditiveScenePreloaded -= handler,
                callback,
                onDisposed);

        public ISubscriptionInfo SubscribeOnAdditiveSceneLoadedOnce(Action<string> callback)
            => SubscribeOnAdditiveSceneLoadedOnce(callback, null);

        public ISubscriptionInfo SubscribeOnAdditiveSceneLoadedOnce(Action<string> callback, Action onDisposed)
            => _subscribeHandler.SubscribeOnce(
                handler => OnAdditiveSceneLoaded += handler,
                handler => OnAdditiveSceneLoaded -= handler,
                callback,
                onDisposed);

        public ISubscriptionInfo SubscribeOnAdditiveSceneUnloadedOnce(Action<string> callback)
            => SubscribeOnAdditiveSceneUnloadedOnce(callback, null);

        public ISubscriptionInfo SubscribeOnAdditiveSceneUnloadedOnce(Action<string> callback, Action onDisposed)
            => _subscribeHandler.SubscribeOnce(
                handler => OnAdditiveSceneUnloaded += handler,
                handler => OnAdditiveSceneUnloaded -= handler,
                callback,
                onDisposed);

        public ISubscriptionInfo SubscribeOnAdditiveSceneLifecycleOnce(Action<SceneLifecycleInfo> callback)
            => SubscribeOnAdditiveSceneLifecycleOnce(callback, null);

        public ISubscriptionInfo SubscribeOnAdditiveSceneLifecycleOnce(Action<SceneLifecycleInfo> callback, Action onDisposed)
            => _subscribeHandler.SubscribeOnce(
                handler => OnAdditiveSceneLifecycle += handler,
                handler => OnAdditiveSceneLifecycle -= handler,
                callback,
                onDisposed);
        #endregion

        private bool IsSceneInBuild(string sceneName)
        {
            int sceneCount = SceneManager.sceneCountInBuildSettings;

            for (int i = 0; i < sceneCount; i++)
            {
                string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
                string sceneFileName = System.IO.Path.GetFileNameWithoutExtension(scenePath);
                if (sceneName == sceneFileName)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryPreloadSingleScene(string sceneName, bool autoActivate)
        {
            SceneCommandType commandType = autoActivate ? SceneCommandType.LoadSingle : SceneCommandType.PreloadSingle;
            if (!ValidateSceneCommand(sceneName, commandType))
            {
                return false;
            }

            if (IsSingleSceneAlreadyCurrent(sceneName, _currentSceneName))
            {
                return true;
            }

            SceneCommandGate gate = GuardSingleScenePreload(sceneName, commandType, autoActivate);
            if (gate.IsSettled)
            {
                return gate.Result;
            }

            if (!IsSceneInBuild(sceneName))
            {
                return RejectSceneCommand(sceneName, commandType, SceneCommandRejectReason.SceneNotFound);
            }

            StartSingleSceneLoad(sceneName, autoActivate);
            return true;
        }

        private void StartSingleSceneLoad(string sceneName, bool autoActivate)
        {
            Debug.Log($"Single scene preload start. sceneName: {sceneName}");

            AsyncOperation ao = SceneManager.LoadSceneAsync(sceneName);
            ao.allowSceneActivation = false;

            _singleSceneOperation = CreateLoadOperation(sceneName, ao, isAdditive: false, autoActivate: autoActivate);
            EmitStatusChanged(_singleSceneOperation, force: true);
        }

        /// <summary>
        /// Loads the current single scene again through the backend that loaded it. The commands
        /// <br/> that load a scene by name, path, or key leave the current one alone.
        /// </summary>
        private bool TryReloadSingleScene()
        {
            string sceneName = _currentSingleSceneStatusName;
            if (!ValidateSceneCommand(sceneName, SceneCommandType.ReloadSingle))
            {
                return false;
            }

            SceneCommandGate gate = GuardSingleScenePreload(sceneName, SceneCommandType.ReloadSingle, autoActivate: true);
            if (gate.IsSettled)
            {
                return gate.Result;
            }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (_currentSingleSceneLoad != null && _currentSingleSceneLoad.IsAddressables)
            {
                StartSingleSceneLoadWithAddressables(sceneName, autoActivate: true);
                return true;
            }
#endif

#if UNITY_EDITOR
            if (_currentSingleSceneLoad != null && _currentSingleSceneLoad.AssetPath != null)
            {
                StartSingleSceneLoadWithAssetPath(
                    sceneName,
                    _currentSingleSceneLoad.AssetPath,
                    _currentSingleSceneLoad.PhysicsMode,
                    autoActivate: true);
                return true;
            }
#endif

            if (!IsSceneInBuild(sceneName))
            {
                return RejectSceneCommand(sceneName, SceneCommandType.ReloadSingle, SceneCommandRejectReason.SceneNotFound);
            }

            StartSingleSceneLoad(sceneName, autoActivate: true);
            return true;
        }

        private bool TryActivateSingleScene(string sceneName)
        {
            if (!ValidateSceneCommand(sceneName, SceneCommandType.ActivateSingle))
            {
                return false;
            }

            return ActivatePreloadedSingleScene(sceneName, _currentSceneName);
        }

        private bool TryPreloadAdditiveScene(string sceneName, bool autoActivate, bool isAwaited = false)
        {
            SceneCommandType commandType = autoActivate ? SceneCommandType.LoadAdditive : SceneCommandType.PreloadAdditive;
            if (!ValidateSceneCommand(sceneName, commandType))
            {
                return false;
            }

            if (IsAdditiveSceneAlreadyLoaded(sceneName))
            {
                return true;
            }

            SceneCommandGate gate = GuardAdditiveScenePreload(sceneName, commandType, autoActivate, isAwaited);
            if (gate.IsSettled)
            {
                return gate.Result;
            }

            if (!IsSceneInBuild(sceneName))
            {
                return RejectSceneCommand(sceneName, commandType, SceneCommandRejectReason.SceneNotFound);
            }

            Debug.Log($"Additive scene preload start. sceneName: {sceneName}");

            AsyncOperation ao = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            ao.allowSceneActivation = false;

            SceneOperation operation = CreateLoadOperation(sceneName, ao, isAdditive: true, autoActivate: autoActivate);
            _loadAdditiveSceneOperations.Add(sceneName, operation);
            EmitStatusChanged(operation, force: true);
            return true;
        }

        private bool TryActivateAdditiveScene(string sceneName, bool isAwaited = false)
        {
            if (!ValidateSceneCommand(sceneName, SceneCommandType.ActivateAdditive))
            {
                return false;
            }

            return ActivatePreloadedAdditiveScene(sceneName, isAwaited);
        }

        private bool TryStartUnloadAdditiveScene(string sceneName, bool isAwaited = false)
        {
            if (!ValidateSceneCommand(sceneName, SceneCommandType.UnloadAdditive))
            {
                return false;
            }

            SceneCommandGate gate = GuardAdditiveSceneUnload(sceneName, isAwaited);
            if (gate.IsSettled)
            {
                return gate.Result;
            }

            Debug.Log($"Additive scene unload start. sceneName: {sceneName}");
            AsyncOperation ao = SceneManager.UnloadSceneAsync(sceneName);

            SceneOperation operation = CreateUnloadOperation(sceneName, ao);
            operation.UnityScene = ResolveBuiltInScene(sceneName);
            _unloadAdditiveSceneOperations.Add(sceneName, operation);
            EmitStatusChanged(operation, force: true);
            return true;
        }

        private SceneOperation CreateLoadOperation(string sceneName, AsyncOperation operation, bool isAdditive, bool autoActivate)
        {
            return new SceneOperation
            {
                SceneName = sceneName,
                ResolvedSceneName = sceneName,
                Operation = operation,
                QueueOrder = _nextQueueOrder++,
                IsAdditive = isAdditive,
                IsUnload = false,
                AutoActivate = autoActivate,
                ActivationRequested = false,
                Phase = ScenePhase.Preloading,
                Progress = 0f,
                LastReportedProgress = -1f,
                HasCompletionResult = false,
                CompletedSuccessfully = false,
            };
        }

        private SceneOperation CreateUnloadOperation(string sceneName, AsyncOperation operation)
        {
            return new SceneOperation
            {
                SceneName = sceneName,
                ResolvedSceneName = sceneName,
                Operation = operation,
                IsAdditive = true,
                IsUnload = true,
                AutoActivate = false,
                ActivationRequested = false,
                Phase = ScenePhase.Unloading,
                Progress = 0f,
                LastReportedProgress = -1f,
                HasCompletionResult = false,
                CompletedSuccessfully = false,
            };
        }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
        partial void UpdateAddressablesOperations();
#endif

        private void UpdateSingleSceneOperation()
        {
            if (_singleSceneOperation == null)
            {
                return;
            }

            SceneOperation operation = _singleSceneOperation;
            if (!UpdateOperation(operation))
            {
                return;
            }

            // Taken out of tracking before it is reported, since a handler may start the next load.
            _singleSceneOperation = null;
            FinalizeSingleSceneLoaded(operation, ResolveLoadedSceneName(operation), ResolveLoadedScene(operation));
        }

        private void UpdateLoadAdditiveOperations()
        {
            if (_loadAdditiveSceneOperations.Count == 0)
            {
                return;
            }

            // Finalizing fires user callbacks, and a callback may start or stop another scene
            // operation, which writes into this dictionary. The pass iterates a snapshot so it
            // never enumerates a collection a callback changed under it.
            List<SceneOperation> operations = new(_loadAdditiveSceneOperations.Values);
            foreach (SceneOperation operation in operations)
            {
                if (!UpdateOperation(operation))
                {
                    continue;
                }

                FinalizeAdditiveSceneLoaded(operation, ResolveLoadedSceneName(operation), ResolveLoadedScene(operation));
                RemoveTrackedOperation(_loadAdditiveSceneOperations, operation);
            }
        }

        private void UpdateUnloadAdditiveOperations()
        {
            if (_unloadAdditiveSceneOperations.Count == 0)
            {
                return;
            }

            // Snapshot for the same reason as UpdateLoadAdditiveOperations: callbacks fired
            // from the finalize may mutate the dictionary while this pass runs.
            List<SceneOperation> operations = new(_unloadAdditiveSceneOperations.Values);
            foreach (SceneOperation operation in operations)
            {
                if (!UpdateOperation(operation))
                {
                    continue;
                }

                FinalizeAdditiveSceneUnloaded(operation);
                RemoveTrackedOperation(_unloadAdditiveSceneOperations, operation);
            }
        }

        /// <summary>
        /// Removes an operation from its tracking dictionary only while the entry is still this
        /// very operation. A callback may have replaced the entry with a new operation for the
        /// same scene name, and that one must be left alone.
        /// </summary>
        private static void RemoveTrackedOperation(Dictionary<string, SceneOperation> operations, SceneOperation operation)
        {
            if (operations.TryGetValue(operation.SceneName, out SceneOperation current) &&
                ReferenceEquals(current, operation))
            {
                operations.Remove(operation.SceneName);
            }
        }

        private bool UpdateOperation(SceneOperation operation)
        {
            if (operation.HasUnitySceneEvent)
            {
                return operation.Operation.isDone;
            }

            if (operation.IsUnload)
            {
                return UpdateUnloadOperation(operation);
            }

            float operationProgress = operation.Operation.progress;
            float progress = Mathf.Clamp01(operationProgress / BuiltInScenePreloadCompletionProgress);

            if (operationProgress < BuiltInScenePreloadCompletionProgress)
            {
                UpdateSceneOperationStatus(operation, ScenePhase.Preloading, progress);
                return false;
            }

            if (!operation.AutoActivate)
            {
                UpdateSceneOperationStatus(operation, ScenePhase.Preloaded, 1.0f);
                return false;
            }

            if (!operation.ActivationRequested)
            {
                UpdateSceneOperationStatus(operation, ScenePhase.Preloaded, 1.0f);
                BeginActivation(operation);
            }
            else
            {
                UpdateSceneOperationStatus(operation, ScenePhase.Activating, 1.0f);
            }

            return operation.Operation.isDone;
        }

        private bool UpdateUnloadOperation(SceneOperation operation)
        {
            if (operation.HasUnitySceneEvent)
            {
                return operation.Operation.isDone;
            }

            float progress = Mathf.Clamp01(operation.Operation.progress);
            UpdateSceneOperationStatus(operation, ScenePhase.Unloading, progress);

            return operation.Operation.isDone;
        }

        private void RequestActivation(SceneOperation operation)
        {
            operation.AutoActivate = true;

            if (operation.Phase == ScenePhase.Preloaded)
            {
                BeginActivation(operation);
            }
        }

        private void BeginActivation(SceneOperation operation)
        {
            if (operation.ActivationRequested)
            {
                return;
            }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (operation.IsAddressables)
            {
                operation.ActivationOperation = null;
                if (operation.AddressablesHandle.IsValid() && operation.AddressablesHandle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    operation.ActivationOperation = operation.AddressablesHandle.Result.ActivateAsync();
                }

                operation.ActivationRequested = true;
                UpdateSceneOperationStatus(operation, ScenePhase.Activating, 1.0f, force: true);
                return;
            }
#endif

            operation.Operation.allowSceneActivation = true;
            operation.ActivationRequested = true;
            UpdateSceneOperationStatus(operation, ScenePhase.Activating, 1.0f, force: true);
        }

        private void UpdateSceneOperationStatus(SceneOperation operation, ScenePhase phase, float progress, bool force = false)
        {
            operation.Phase = phase;
            operation.Progress = progress;
            EmitStatusChanged(operation, force);
        }

        /// <summary>
        /// Reports the operation's phase and progress when either changed, or always with
        /// <br/> <paramref name="force"/>.
        /// </summary>
        /// <param name="reportEnd">Raises the events that follow the last phase of the operation.</param>
        private void EmitStatusChanged(SceneOperation operation, bool force = false, Action reportEnd = null)
        {
            SceneStatus status = CreateStatus(operation);
            bool firstReport = !operation.HasReportedStatus;
            bool phaseChanged = firstReport || operation.LastReportedPhase != status.Phase;
            bool progressChanged = firstReport || !Mathf.Approximately(operation.LastReportedProgress, status.Progress);

            if (!force && !phaseChanged && !progressChanged)
            {
                return;
            }

            // Recorded before the events go out: a handler may give a command that moves this very
            // operation on.
            operation.HasReportedStatus = true;
            operation.LastReportedPhase = status.Phase;
            operation.LastReportedProgress = status.Progress;

            RaiseStatusEvents(status, CreateLifecycleInfo(operation), phaseChanged, progressChanged, reportEnd);
        }

        // Apart from EmitStatusChanged, which runs every frame, so only a change allocates a closure.
        private void RaiseStatusEvents(
            SceneStatus status,
            SceneLifecycleInfo info,
            bool phaseChanged,
            bool progressChanged,
            Action reportEnd)
        {
            RaiseInOrder(() =>
            {
                EmitLifecycleCallbacks(status, phaseChanged, progressChanged);
                EmitLifecycleInfo(info);
                reportEnd?.Invoke();
            });
        }

        /// <summary>
        /// Raises events one report after another. A command that a handler gives takes effect at
        /// <br/> once, but its events wait until the report being raised went out to every subscriber,
        /// <br/> so all of them hear the events in the order they happened. What a handler that throws
        /// <br/> leaves waiting goes out with the next report.
        /// </summary>
        private void RaiseInOrder(Action raise)
        {
            _pendingEvents.Enqueue(raise);
            if (_isRaisingEvents)
            {
                return;
            }

            _isRaisingEvents = true;
            try
            {
                while (_pendingEvents.Count > 0)
                {
                    _pendingEvents.Dequeue().Invoke();
                }
            }
            finally
            {
                _isRaisingEvents = false;
            }
        }

        private void EmitLifecycleCallbacks(SceneStatus status, bool phaseChanged, bool progressChanged)
        {
            switch (status.Phase)
            {
                case ScenePhase.Preloading:
                    if (phaseChanged)
                    {
                        if (status.IsAdditive)
                        {
                            OnAdditiveSceneLoadStarted?.Invoke(status.SceneName);
                        }
                        else
                        {
                            OnSingleSceneLoadStarted?.Invoke(status.SceneName);
                        }
                    }

                    if (!progressChanged)
                    {
                        break;
                    }

                    if (status.IsAdditive)
                    {
                        OnAdditiveScenePreloadProgress?.Invoke(status.SceneName, status.Progress);
                    }
                    else
                    {
                        OnSingleScenePreloadProgress?.Invoke(status.SceneName, status.Progress);
                    }
                    break;

                case ScenePhase.Preloaded:
                    if (!phaseChanged)
                    {
                        break;
                    }

                    if (status.IsAdditive)
                    {
                        OnAdditiveScenePreloaded?.Invoke(status.SceneName);
                    }
                    else
                    {
                        OnSingleScenePreloaded?.Invoke(status.SceneName);
                    }
                    break;

                case ScenePhase.Activating:
                    break;

                case ScenePhase.Unloading:
                    if (progressChanged)
                    {
                        OnAdditiveSceneUnloadProgress?.Invoke(status.SceneName, status.Progress);
                    }
                    break;

                case ScenePhase.Loaded:
                case ScenePhase.Unloaded:
                    break;
            }
        }

        private void EmitLifecycleInfo(SceneLifecycleInfo info)
        {
            if (info.IsAdditive)
            {
                OnAdditiveSceneLifecycle?.Invoke(info);
                return;
            }

            OnSingleSceneLifecycle?.Invoke(info);
        }

        private bool TryEmitSingleSceneLoadedFromUnityEvent(UnityEngine.SceneManagement.Scene scene)
        {
            if (TryFinalizeSingleSceneLoaded(_singleSceneOperation, scene))
            {
                return true;
            }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (TryFinalizeSingleSceneLoaded(_singleAddressablesSceneOperation, scene))
            {
                return true;
            }
#endif

            return false;
        }

        private bool TryEmitAdditiveSceneLoadedFromUnityEvent(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var pair in _loadAdditiveSceneOperations)
            {
                if (TryFinalizeAdditiveSceneLoaded(pair.Value, scene))
                {
                    return true;
                }
            }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            foreach (var pair in _loadAdditiveAddressablesSceneOperations)
            {
                if (TryFinalizeAdditiveSceneLoaded(pair.Value, scene))
                {
                    return true;
                }
            }
#endif

            return false;
        }

        private bool TryEmitAdditiveSceneUnloadedFromUnityEvent(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var pair in _unloadAdditiveSceneOperations)
            {
                if (TryFinalizeAdditiveSceneUnloaded(pair.Value, scene))
                {
                    return true;
                }
            }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            foreach (var pair in _unloadAdditiveAddressablesSceneOperations)
            {
                if (TryFinalizeAdditiveSceneUnloaded(pair.Value, scene))
                {
                    return true;
                }
            }
#endif

            return false;
        }

        private bool TryFinalizeSingleSceneLoaded(SceneOperation operation, UnityEngine.SceneManagement.Scene scene)
        {
            if (!MatchesUnitySceneEvent(operation, scene))
            {
                return false;
            }

            FinalizeSingleSceneLoaded(operation, scene.name, scene);
            return true;
        }

        private bool TryFinalizeAdditiveSceneLoaded(SceneOperation operation, UnityEngine.SceneManagement.Scene scene)
        {
            if (!MatchesUnitySceneEvent(operation, scene))
            {
                return false;
            }

            FinalizeAdditiveSceneLoaded(operation, scene.name, scene);
            return true;
        }

        private bool TryFinalizeAdditiveSceneUnloaded(SceneOperation operation, UnityEngine.SceneManagement.Scene scene)
        {
            if (!MatchesUnitySceneEvent(operation, scene))
            {
                return false;
            }

            FinalizeAdditiveSceneUnloaded(operation);
            return true;
        }

        private void FinalizeSingleSceneLoaded(SceneOperation operation, string loadedSceneName, UnityEngine.SceneManagement.Scene loadedScene)
        {
            if (operation == null || operation.HasUnitySceneEvent)
            {
                return;
            }

            string previousSceneName = _currentSceneName;
            Debug.Log($"Single scene load end. sceneName: {operation.SceneName}");

            operation.UnityScene = loadedScene;
            SetResolvedSceneName(operation, loadedSceneName);
            operation.Phase = ScenePhase.Loaded;
            operation.Progress = 1.0f;

            _currentSceneName = loadedSceneName;
            _currentSingleSceneStatusName = operation.SceneName;
            _currentSingleSceneLoad = operation;
            _currentAdditiveScenes.Clear();

            // The command is over before it is reported, so a handler may give the next one.
            operation.HasUnitySceneEvent = true;
            EmitStatusChanged(operation, force: true, reportEnd: () =>
            {
                OnSingleSceneLoaded?.Invoke(operation.SceneName);
                OnSingleSceneChanged?.Invoke(previousSceneName, loadedSceneName);
            });
        }

        private void FinalizeAdditiveSceneLoaded(SceneOperation operation, string loadedSceneName, UnityEngine.SceneManagement.Scene loadedScene)
        {
            if (operation == null || operation.HasUnitySceneEvent)
            {
                return;
            }

            Debug.Log($"Additive scene load end. sceneName: {operation.SceneName}");

            operation.UnityScene = loadedScene;
            SetResolvedSceneName(operation, loadedSceneName);
            operation.Phase = ScenePhase.Loaded;
            operation.Progress = 1.0f;

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (operation.IsAddressables)
            {
                _loadedAddressableSceneHandles[operation.SceneName] = operation.AddressablesHandle;
            }
#endif

            _currentAdditiveScenes.Add(operation.SceneName);

            // Over before it is reported, as the single scene load is.
            operation.HasUnitySceneEvent = true;
            EmitStatusChanged(operation, force: true, reportEnd: () => OnAdditiveSceneLoaded?.Invoke(operation.SceneName));
        }

        private void FinalizeAdditiveSceneUnloaded(SceneOperation operation)
        {
            if (operation == null || operation.HasUnitySceneEvent)
            {
                return;
            }

            Debug.Log($"Additive scene unload end. sceneName: {operation.SceneName}");
            operation.Phase = ScenePhase.Unloaded;
            operation.Progress = 1.0f;

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (operation.IsAddressables)
            {
                _loadedAddressableSceneHandles.Remove(operation.SceneName);
            }
#endif

            _currentAdditiveScenes.Remove(operation.SceneName);

            // Over before it is reported, as the single scene load is.
            operation.HasUnitySceneEvent = true;
            EmitStatusChanged(operation, force: true, reportEnd: () => OnAdditiveSceneUnloaded?.Invoke(operation.SceneName));
        }

        private SceneStatus CreateStatus(SceneOperation operation)
        {
            return new SceneStatus(operation.SceneName, operation.IsAdditive, operation.Phase, operation.Progress);
        }

        private SceneLifecycleInfo CreateLifecycleInfo(SceneOperation operation)
        {
            bool hasResolvedSceneName = HasResolvedSceneName(operation);
            return new SceneLifecycleInfo(
                operation.SceneName,
                GetResolvedSceneNameOrFallback(operation),
                hasResolvedSceneName,
                operation.IsAdditive,
#if MU3LIBRARY_ADDRESSABLES_SUPPORT
                operation.IsAddressables,
#else
                false,
#endif
                operation.Phase,
                operation.Progress);
        }

        private bool MatchesUnitySceneEvent(SceneOperation operation, UnityEngine.SceneManagement.Scene scene)
        {
            if (operation == null || operation.HasUnitySceneEvent)
            {
                return false;
            }

            // Scene equality compares handles, and a default Scene holds none, so it marks an
            // operation that has not recorded its scene yet.
            if (operation.UnityScene != default)
            {
                return operation.UnityScene == scene;
            }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (operation.IsAddressables)
            {
                if (!operation.AddressablesHandle.IsValid() ||
                    operation.AddressablesHandle.Status != UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    return false;
                }

                UnityEngine.SceneManagement.Scene addressableScene = operation.AddressablesHandle.Result.Scene;
                return addressableScene.IsValid() && addressableScene == scene;
            }
#endif

            return string.Equals(operation.SceneName, scene.name, StringComparison.Ordinal);
        }

        private static UnityEngine.SceneManagement.Scene ResolveBuiltInScene(string sceneName)
        {
            UnityEngine.SceneManagement.Scene scene = SceneManager.GetSceneByName(sceneName);
            return scene.IsValid() ? scene : default;
        }

        private string ResolveLoadedSceneName(SceneOperation operation)
        {
#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (operation.IsAddressables &&
                operation.AddressablesHandle.IsValid() &&
                operation.AddressablesHandle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                UnityEngine.SceneManagement.Scene scene = operation.AddressablesHandle.Result.Scene;
                if (scene.IsValid())
                {
                    return scene.name;
                }
            }
#endif

            return operation.SceneName;
        }

        private void SetResolvedSceneName(SceneOperation operation, string sceneName)
        {
            if (operation == null || string.IsNullOrEmpty(sceneName))
            {
                return;
            }

            operation.ResolvedSceneName = sceneName;
        }

        private string GetResolvedSceneNameOrFallback(SceneOperation operation)
        {
            if (!string.IsNullOrEmpty(operation.ResolvedSceneName))
            {
                return operation.ResolvedSceneName;
            }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (operation.IsAddressables)
            {
                return UnnamedAddressableScene;
            }
#endif

            return operation.SceneName;
        }

        private bool HasResolvedSceneName(SceneOperation operation)
        {
            if (!string.IsNullOrEmpty(operation.ResolvedSceneName))
            {
                return true;
            }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (operation.IsAddressables)
            {
                return false;
            }
#endif

            return !string.IsNullOrEmpty(operation.SceneName);
        }

        private UnityEngine.SceneManagement.Scene ResolveLoadedScene(SceneOperation operation)
        {
            if (operation.UnityScene != default)
            {
                return operation.UnityScene;
            }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (operation.IsAddressables &&
                operation.AddressablesHandle.IsValid() &&
                operation.AddressablesHandle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                UnityEngine.SceneManagement.Scene scene = operation.AddressablesHandle.Result.Scene;
                if (scene.IsValid())
                {
                    return scene;
                }
            }
#endif

            return ResolveBuiltInScene(operation.SceneName);
        }

        private bool ValidateSceneCommand(string sceneName, SceneCommandType commandType)
        {
            if (!string.IsNullOrWhiteSpace(sceneName))
            {
                return true;
            }

            return RejectSceneCommand(sceneName, commandType, SceneCommandRejectReason.InvalidSceneName);
        }

        #region Command Guards
        /// <summary>
        /// The answer of a shared guard sequence: either the command may go on to start its own
        /// <br/> work, or the guard already settled it and the caller returns <see cref="Result"/>.
        /// </summary>
        private readonly struct SceneCommandGate
        {
            private SceneCommandGate(bool isSettled, bool result)
            {
                IsSettled = isSettled;
                Result = result;
            }

            public bool IsSettled { get; }
            public bool Result { get; }

            public static SceneCommandGate Proceed => new(false, false);

            public static SceneCommandGate Settled(bool result) => new(true, result);
        }

        /// <summary>
        /// Whether the single scene is the one already standing, with nothing pending for it.
        /// </summary>
        /// <param name="currentSceneName">
        /// What the backend compares against: the loaded scene name for the built-in and editor
        /// <br/> commands, the requested key for the Addressables ones.
        /// </param>
        private bool IsSingleSceneAlreadyCurrent(string sceneName, string currentSceneName)
            => currentSceneName == sceneName && !TryGetSingleSceneOperation(out _);

        /// <summary>
        /// Whether the additive scene is already loaded, with nothing pending for it.
        /// </summary>
        private bool IsAdditiveSceneAlreadyLoaded(string sceneName)
            => _currentAdditiveScenes.Contains(sceneName) && !TryGetAdditiveSceneOperation(sceneName, out _);

        private static bool IsActivatablePhase(SceneOperation operation)
            => operation.Phase == ScenePhase.Preloaded || operation.Phase == ScenePhase.Activating;

        /// <summary>
        /// The checks every single scene preload shares once its name is validated and the
        /// <br/> already-current case is out of the way: a pending single operation takes the
        /// <br/> command over or rejects it, and an additive operation in progress blocks it.
        /// </summary>
        private SceneCommandGate GuardSingleScenePreload(string sceneName, SceneCommandType commandType, bool autoActivate)
        {
            if (TryGetSingleSceneOperation(out SceneOperation existingOperation))
            {
                if (existingOperation.SceneName != sceneName)
                {
                    return SceneCommandGate.Settled(
                        RejectSceneCommand(sceneName, commandType, SceneCommandRejectReason.Busy));
                }

                if (autoActivate)
                {
                    RequestActivation(existingOperation);
                }

                return SceneCommandGate.Settled(true);
            }

            if (IsAdditiveSceneOperationInProgress())
            {
                return SceneCommandGate.Settled(
                    RejectSceneCommand(sceneName, commandType, SceneCommandRejectReason.Busy));
            }

            return SceneCommandGate.Proceed;
        }

        /// <summary>
        /// The checks every additive scene preload shares once its name is validated and the
        /// <br/> already-loaded case is out of the way.
        /// </summary>
        private SceneCommandGate GuardAdditiveScenePreload(
            string sceneName,
            SceneCommandType commandType,
            bool autoActivate,
            bool isAwaited)
        {
            if (TryGetAdditiveSceneOperation(sceneName, out SceneOperation existingOperation))
            {
                if (existingOperation.IsUnload)
                {
                    return SceneCommandGate.Settled(
                        RejectSceneCommand(sceneName, commandType, SceneCommandRejectReason.Busy));
                }

                if (autoActivate)
                {
                    SceneCommandGate gate = GuardHeldUpCommand(sceneName, commandType, existingOperation, isAwaited);
                    if (gate.IsSettled)
                    {
                        return gate;
                    }

                    RequestActivation(existingOperation);
                }

                return SceneCommandGate.Settled(true);
            }

            if (IsSingleSceneOperationInProgress())
            {
                return SceneCommandGate.Settled(
                    RejectSceneCommand(sceneName, commandType, SceneCommandRejectReason.Busy));
            }

            // Unity prepares a scene behind a preloaded one and holds up only its activation.
            return autoActivate
                ? GuardHeldUpCommand(sceneName, commandType, operation: null, isAwaited)
                : SceneCommandGate.Proceed;
        }

        /// <summary>
        /// The checks every additive scene unload shares once its name is validated: a scene that
        /// <br/> is neither loaded nor pending cannot be unloaded, an unload already running is the
        /// <br/> command itself, and any other pending operation blocks it.
        /// </summary>
        private SceneCommandGate GuardAdditiveSceneUnload(string sceneName, bool isAwaited)
        {
            if (!_currentAdditiveScenes.Contains(sceneName) && !TryGetAdditiveSceneOperation(sceneName, out _))
            {
                return SceneCommandGate.Settled(
                    RejectSceneCommand(sceneName, SceneCommandType.UnloadAdditive, SceneCommandRejectReason.NotLoaded));
            }

            if (TryGetAdditiveSceneOperation(sceneName, out SceneOperation existingOperation))
            {
                if (existingOperation.IsUnload)
                {
                    return SceneCommandGate.Settled(true);
                }

                return SceneCommandGate.Settled(
                    RejectSceneCommand(sceneName, SceneCommandType.UnloadAdditive, SceneCommandRejectReason.Busy));
            }

            if (IsSingleSceneOperationInProgress())
            {
                return SceneCommandGate.Settled(
                    RejectSceneCommand(sceneName, SceneCommandType.UnloadAdditive, SceneCommandRejectReason.Busy));
            }

            return GuardHeldUpCommand(sceneName, SceneCommandType.UnloadAdditive, operation: null, isAwaited);
        }

        /// <summary>
        /// The check for a command that Unity would hold up. A preloaded scene lets no later scene
        /// <br/> operation end until it is activated, so an awaited command is rejected, since its caller
        /// <br/> may be the one to activate that scene next. Any other command goes on and ends after the
        /// <br/> activation, and the log says what it waits for.
        /// </summary>
        /// <param name="operation">
        /// The load the command activates, or null for a command that starts a new operation.
        /// </param>
        private SceneCommandGate GuardHeldUpCommand(
            string sceneName,
            SceneCommandType commandType,
            SceneOperation operation,
            bool isAwaited)
        {
            if (!TryGetSceneHoldingUp(operation, out SceneOperation holder))
            {
                return SceneCommandGate.Proceed;
            }

            if (isAwaited)
            {
                return SceneCommandGate.Settled(
                    RejectSceneCommand(sceneName, commandType, SceneCommandRejectReason.ActivationPending));
            }

            Debug.LogWarning($"Scene command waits. command={commandType} sceneName: {sceneName}. " +
                $"It ends only after the scene preloaded before it is activated: {holder.SceneName}");
            return SceneCommandGate.Proceed;
        }

        /// <summary>
        /// Activates the preloaded single scene. Every backend activates through this, the scene
        /// <br/> is already loaded by then and there is nothing backend-specific left to do.
        /// </summary>
        private bool ActivatePreloadedSingleScene(string sceneName, string currentSceneName)
        {
            if (IsSingleSceneAlreadyCurrent(sceneName, currentSceneName))
            {
                return true;
            }

            if (!TryGetSingleSceneOperation(out SceneOperation operation) || operation.SceneName != sceneName)
            {
                return RejectSceneCommand(sceneName, SceneCommandType.ActivateSingle, SceneCommandRejectReason.NotPreloaded);
            }

            if (!IsActivatablePhase(operation))
            {
                return RejectSceneCommand(sceneName, SceneCommandType.ActivateSingle, SceneCommandRejectReason.NotPreloaded);
            }

            RequestActivation(operation);
            return true;
        }

        /// <summary>
        /// Activates the preloaded additive scene, shared by every backend.
        /// </summary>
        private bool ActivatePreloadedAdditiveScene(string sceneName, bool isAwaited = false)
        {
            if (IsAdditiveSceneAlreadyLoaded(sceneName))
            {
                return true;
            }

            if (!TryGetAdditiveSceneOperation(sceneName, out SceneOperation operation) || operation.IsUnload)
            {
                return RejectSceneCommand(sceneName, SceneCommandType.ActivateAdditive, SceneCommandRejectReason.NotPreloaded);
            }

            if (!IsActivatablePhase(operation))
            {
                return RejectSceneCommand(sceneName, SceneCommandType.ActivateAdditive, SceneCommandRejectReason.NotPreloaded);
            }

            SceneCommandGate gate = GuardHeldUpCommand(
                sceneName,
                SceneCommandType.ActivateAdditive,
                operation,
                isAwaited);
            if (gate.IsSettled)
            {
                return gate.Result;
            }

            RequestActivation(operation);
            return true;
        }
        #endregion

        private bool RejectSceneCommand(string sceneName, SceneCommandType commandType, SceneCommandRejectReason reason)
        {
            string message = $"Scene command rejected. command={commandType} reason={reason} sceneName: {sceneName}";
            if (reason == SceneCommandRejectReason.InvalidSceneName || reason == SceneCommandRejectReason.SceneNotFound)
            {
                Debug.LogError(message);
            }
            else
            {
                Debug.LogWarning(message);
            }

            EmitRejectedCallback(sceneName, commandType, reason);
            return false;
        }

        private void EmitRejectedCallback(string sceneName, SceneCommandType commandType, SceneCommandRejectReason reason)
        {
            OnSceneCommandRejected?.Invoke(new SceneCommandRejectedInfo(sceneName, commandType, reason));
        }

        private bool TryGetSingleSceneOperation(out SceneOperation operation)
        {
            if (TryGetPendingSceneOperation(ref _singleSceneOperation, out operation))
            {
                return true;
            }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (TryGetPendingSceneOperation(ref _singleAddressablesSceneOperation, out operation))
            {
                return true;
            }
#endif

            operation = null;
            return false;
        }

        private bool TryGetAdditiveSceneOperation(string sceneName, out SceneOperation operation)
        {
            if (TryGetPendingSceneOperation(_loadAdditiveSceneOperations, sceneName, out operation))
            {
                return true;
            }

            if (TryGetPendingSceneOperation(_unloadAdditiveSceneOperations, sceneName, out operation))
            {
                return true;
            }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (TryGetPendingSceneOperation(_loadAdditiveAddressablesSceneOperations, sceneName, out operation))
            {
                return true;
            }

            if (TryGetPendingSceneOperation(_unloadAdditiveAddressablesSceneOperations, sceneName, out operation))
            {
                return true;
            }
#endif

            operation = null;
            return false;
        }

        private static bool TryGetPendingSceneOperation(ref SceneOperation candidate, out SceneOperation operation)
        {
            if (candidate != null)
            {
                if (candidate.HasUnitySceneEvent)
                {
                    candidate = null;
                }
                else
                {
                    operation = candidate;
                    return true;
                }
            }

            operation = null;
            return false;
        }

        private static bool TryGetPendingSceneOperation(
            Dictionary<string, SceneOperation> operations,
            string sceneName,
            out SceneOperation operation)
        {
            if (operations.TryGetValue(sceneName, out operation))
            {
                if (operation.HasUnitySceneEvent)
                {
                    operations.Remove(sceneName);
                }
                else
                {
                    return true;
                }
            }

            operation = null;
            return false;
        }

        private bool IsSingleSceneOperationInProgress()
        {
            return TryGetSingleSceneOperation(out _);
        }

        private int GetTrackedOperationCount()
        {
            int count = 0;

            if (IsVisibleOperation(_singleSceneOperation))
            {
                count++;
            }

            count += CountVisibleOperations(_loadAdditiveSceneOperations);
            count += CountVisibleOperations(_unloadAdditiveSceneOperations);

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            if (IsVisibleOperation(_singleAddressablesSceneOperation))
            {
                count++;
            }

            count += CountVisibleOperations(_loadAdditiveAddressablesSceneOperations);
            count += CountVisibleOperations(_unloadAdditiveAddressablesSceneOperations);
#endif

            return count;
        }

        private bool IsAdditiveSceneOperationInProgress()
        {
            bool inProgress = HasVisibleOperations(_loadAdditiveSceneOperations) || HasVisibleOperations(_unloadAdditiveSceneOperations);
#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            inProgress |= HasVisibleOperations(_loadAdditiveAddressablesSceneOperations) || HasVisibleOperations(_unloadAdditiveAddressablesSceneOperations);
#endif
            return inProgress;
        }

        /// <summary>
        /// Finds a preloaded additive scene that waits for its activation ahead of the given load, or
        /// <br/> ahead of a new operation when it is null. A scene whose turn is not known yet counts as
        /// <br/> ahead of any other without one.
        /// </summary>
        private bool TryGetSceneHoldingUp(SceneOperation operation, out SceneOperation holder)
        {
            holder = FindSceneHoldingUp(_loadAdditiveSceneOperations, operation);
#if MU3LIBRARY_ADDRESSABLES_SUPPORT
            holder ??= FindSceneHoldingUp(_loadAdditiveAddressablesSceneOperations, operation);
#endif
            return holder != null;
        }

        private static SceneOperation FindSceneHoldingUp(Dictionary<string, SceneOperation> loadOperations, SceneOperation operation)
        {
            int queueOrder = operation?.QueueOrder ?? NotQueued;
            foreach (var pair in loadOperations)
            {
                SceneOperation candidate = pair.Value;
                if (candidate != operation && IsVisibleOperation(candidate)
                    && !candidate.AutoActivate && candidate.QueueOrder <= queueOrder)
                {
                    return candidate;
                }
            }

            return null;
        }

        private static bool IsVisibleOperation(SceneOperation operation)
        {
            return operation != null && !operation.HasUnitySceneEvent;
        }

        private static int CountVisibleOperations(Dictionary<string, SceneOperation> operations)
        {
            int count = 0;
            foreach (var pair in operations)
            {
                if (IsVisibleOperation(pair.Value))
                {
                    count++;
                }
            }

            return count;
        }

        private static bool HasVisibleOperations(Dictionary<string, SceneOperation> operations)
        {
            foreach (var pair in operations)
            {
                if (IsVisibleOperation(pair.Value))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
