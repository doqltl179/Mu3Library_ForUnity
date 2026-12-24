#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
#if MU3LIBRARY_UNITASK_SUPPORT
using Cysharp.Threading.Tasks;
#endif
using Mu3Library.Scene;
using NUnit.Framework;
using UnityEngine;
#if MU3LIBRARY_ADDRESSABLES_SUPPORT
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mu3Library.Tests
{
    /// <summary>
    /// Scene commands on two empty scenes in play mode, the only place where Unity loads a scene
    /// <br/> asynchronously. The scenes are loaded by asset path, so they need no build settings.
    /// </summary>
    public class SceneLoaderTests
    {
        private const float MaxSeconds = 10.0f;
        private const string SceneFolder = "Packages/com.github.doqltl179.mu3library.base/Tests/Runtime/Scenes/";
        private const string SceneA = "SceneLoaderTestA";
        private const string SceneB = "SceneLoaderTestB";

        private static readonly ScenePhase[] LoadPhases =
        {
            ScenePhase.Preloading,
            ScenePhase.Preloaded,
            ScenePhase.Activating,
            ScenePhase.Loaded,
        };

        private SceneLoader _loader;
        private readonly List<SceneCommandRejectedInfo> _rejections = new();

        [SetUp]
        public void SetUp()
        {
            _loader = new SceneLoader();
            _loader.OnSceneCommandRejected += _rejections.Add;
        }

        /// <summary>
        /// Leaves one empty scene behind, so the next test finds neither of its scenes loaded. A
        /// <br/> preloaded scene cannot be canceled and holds up Unity's other scene operations, so it is
        /// <br/> activated first.
        /// </summary>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            float start = Time.realtimeSinceStartup;
            while (_loader.IsLoading && Time.realtimeSinceStartup - start < MaxSeconds)
            {
                foreach (string scene in new[] { SceneA, SceneB })
                {
                    if (PhaseOf(scene, isAdditive: true) == ScenePhase.Preloaded)
                    {
                        _loader.ActivateAdditiveScene(scene);
                    }

                    if (PhaseOf(scene, isAdditive: false) == ScenePhase.Preloaded)
                    {
                        _loader.ActivateSingleScene(scene);
                    }
                }

                _loader.Update();
                yield return null;
            }

            _loader.Dispose();
            _rejections.Clear();

            SceneManager.SetActiveScene(SceneManager.CreateScene($"Empty {Guid.NewGuid():N}"));
            foreach (string scene in new[] { SceneA, SceneB })
            {
                if (SceneManager.GetSceneByName(scene).isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
        }

        private static string PathOf(string scene) => $"{SceneFolder}{scene}.unity";

        private void Load(string scene, bool isAdditive, bool autoActivate)
        {
            if (isAdditive && autoActivate)
            {
                _loader.LoadAdditiveSceneWithAssetPath(PathOf(scene));
            }
            else if (isAdditive)
            {
                _loader.PreloadAdditiveSceneWithAssetPath(PathOf(scene));
            }
            else if (autoActivate)
            {
                _loader.LoadSingleSceneWithAssetPath(PathOf(scene));
            }
            else
            {
                _loader.PreloadSingleSceneWithAssetPath(PathOf(scene));
            }
        }

        private void Activate(string scene, bool isAdditive)
        {
            if (isAdditive)
            {
                _loader.ActivateAdditiveScene(scene);
            }
            else
            {
                _loader.ActivateSingleScene(scene);
            }
        }

        private void SubscribeLifecycle(bool isAdditive, Action<SceneLifecycleInfo> handler)
        {
            if (isAdditive)
            {
                _loader.OnAdditiveSceneLifecycle += handler;
            }
            else
            {
                _loader.OnSingleSceneLifecycle += handler;
            }
        }

        /// <summary>
        /// Records every phase a scene reports, without the repeats that only carry a new progress.
        /// </summary>
        private List<(string Scene, ScenePhase Phase)> RecordPhases(bool isAdditive)
        {
            List<(string Scene, ScenePhase Phase)> phases = new();
            SubscribeLifecycle(isAdditive, info =>
            {
                bool isProgress = info.Phase == ScenePhase.Preloading || info.Phase == ScenePhase.Unloading;
                if (!isProgress || !phases.Contains((info.Target, info.Phase)))
                {
                    phases.Add((info.Target, info.Phase));
                }
            });

            return phases;
        }

        private ScenePhase PhaseOf(string scene, bool isAdditive)
        {
            SceneStatus status;
            bool isFound = isAdditive
                ? _loader.TryGetAdditiveSceneStatus(scene, out status)
                : _loader.TryGetSingleSceneStatus(out status) && status.SceneName == scene;

            return isFound ? status.Phase : ScenePhase.None;
        }

        private IEnumerator RunUntil(Func<bool> condition, string description, float maxSeconds = MaxSeconds)
        {
            float start = Time.realtimeSinceStartup;
            while (!condition() && Time.realtimeSinceStartup - start < maxSeconds)
            {
                _loader.Update();
                yield return null;
            }

            Assert.IsTrue(condition(), $"Waited {maxSeconds} seconds until {description}.");
        }

        private IEnumerator RunUntilLoaded(string scene, bool isAdditive)
            => RunUntil(() => PhaseOf(scene, isAdditive) == ScenePhase.Loaded, $"{scene} was loaded");

        /// <summary>
        /// Preloads an additive scene and waits until it is ready, as a game does before it shows it.
        /// </summary>
        private IEnumerator Preload(string scene)
        {
            Load(scene, isAdditive: true, autoActivate: false);
            yield return RunUntil(() => PhaseOf(scene, isAdditive: true) == ScenePhase.Preloaded, $"{scene} was preloaded");
        }

        [UnityTest]
        public IEnumerator AdditiveCommand_WhileAPreloadedSceneWaits_WarnsAndEndsAfterTheActivation([Values(false, true)] bool isUnload)
        {
            if (isUnload)
            {
                Load(SceneA, isAdditive: true, autoActivate: true);
                yield return RunUntilLoaded(SceneA, isAdditive: true);
            }

            // Right after the preload, before scene B is ready: Unity already runs them in this order.
            Load(SceneB, isAdditive: true, autoActivate: false);
            LogAssert.Expect(LogType.Warning, new Regex($"waits.*{SceneA}.*{SceneB}"));
            if (isUnload)
            {
                _loader.UnloadAdditiveScene(SceneA);
            }
            else
            {
                Load(SceneA, isAdditive: true, autoActivate: true);
            }

            yield return RunUntil(() => PhaseOf(SceneB, isAdditive: true) == ScenePhase.Preloaded, "scene B was preloaded");
            for (int i = 0; i < 10; i++)
            {
                _loader.Update();
                yield return null;
            }

            ScenePhase expected = isUnload ? ScenePhase.None : ScenePhase.Loaded;
            Assert.AreNotEqual(expected, PhaseOf(SceneA, isAdditive: true), "Unity holds the command for scene A up.");

            _loader.ActivateAdditiveScene(SceneB);
            yield return RunUntilLoaded(SceneB, isAdditive: true);
            yield return RunUntil(() => PhaseOf(SceneA, isAdditive: true) == expected, "the command for scene A ended");

            Assert.IsEmpty(_rejections);
        }

        [UnityTest]
        public IEnumerator PreloadAdditiveScene_TwoScenes_WaitTogetherAndActivateInOrder()
        {
            yield return Preload(SceneB);
            yield return Preload(SceneA);

            _loader.ActivateAdditiveScene(SceneB);
            yield return RunUntilLoaded(SceneB, isAdditive: true);
            Assert.AreEqual(ScenePhase.Preloaded, PhaseOf(SceneA, isAdditive: true), "The other scene still waits.");

            _loader.ActivateAdditiveScene(SceneA);
            yield return RunUntilLoaded(SceneA, isAdditive: true);

            Assert.IsEmpty(_rejections);
        }

#if MU3LIBRARY_UNITASK_SUPPORT
        [UnityTest]
        public IEnumerator AwaitedAdditiveCommand_WhileAPreloadedSceneWaits_IsRejectedUntilTheActivation(
            [Values(SceneCommandType.LoadAdditive, SceneCommandType.ActivateAdditive, SceneCommandType.UnloadAdditive)] SceneCommandType command)
        {
            bool isUnload = command == SceneCommandType.UnloadAdditive;
            if (isUnload)
            {
                Load(SceneA, isAdditive: true, autoActivate: true);
                yield return RunUntilLoaded(SceneA, isAdditive: true);
            }

            yield return Preload(SceneB);
            if (!isUnload)
            {
                yield return Preload(SceneA);
            }

            ScenePhase phase = PhaseOf(SceneA, isAdditive: true);
            UniTask<bool> task = RunAsync(command, SceneA);
            yield return RunUntil(() => task.Status.IsCompleted(), "the awaited command ended", maxSeconds: 2.0f);

            Assert.IsFalse(task.GetAwaiter().GetResult());
            Assert.AreEqual(1, _rejections.Count);
            Assert.AreEqual(SceneA, _rejections[0].Target);
            Assert.AreEqual(command, _rejections[0].CommandType);
            Assert.AreEqual(SceneCommandRejectReason.ActivationPending, _rejections[0].Reason);
            Assert.AreEqual(phase, PhaseOf(SceneA, isAdditive: true), "The rejected command leaves the scene.");

            // The order that works: activate the preloaded scene first.
            _loader.ActivateAdditiveScene(SceneB);
            task = RunAsync(command, SceneA);
            yield return RunUntil(() => task.Status.IsCompleted(), "the command ended after the activation");

            Assert.IsTrue(task.GetAwaiter().GetResult());
            Assert.AreEqual(1, _rejections.Count);
        }

        [UnityTest]
        public IEnumerator AwaitedSingleCommand_HandlerLoadsTheNextScene_AnswersForItsOwnScene()
        {
            _loader.OnSingleSceneLifecycle += info =>
            {
                if (info.Target == SceneA && info.Phase == ScenePhase.Loaded)
                {
                    Load(SceneB, isAdditive: false, autoActivate: true);
                }
            };

            Load(SceneA, isAdditive: false, autoActivate: false);
            yield return RunUntil(() => PhaseOf(SceneA, isAdditive: false) == ScenePhase.Preloaded, "scene A was preloaded");
            UniTask<bool> task = _loader.ActivateSingleSceneAsync(SceneA);
            yield return RunUntil(() => task.Status.IsCompleted(), "the awaited command ended");

            Assert.IsTrue(task.GetAwaiter().GetResult(), "Scene A was loaded, though scene B is on its way since.");
            yield return RunUntilLoaded(SceneB, isAdditive: false);
        }

        [UnityTest]
        public IEnumerator ReloadSingleSceneAsync_CurrentScene_EndsOnceTheSceneCameAgain()
        {
            Load(SceneA, isAdditive: false, autoActivate: true);
            yield return RunUntilLoaded(SceneA, isAdditive: false);
            GameObject leftOver = new("Left over");

            UniTask<bool> task = _loader.ReloadSingleSceneAsync();
            Assert.IsFalse(task.Status.IsCompleted(), "The scene that still stands is not the answer.");
            yield return RunUntil(() => task.Status.IsCompleted(), "the awaited reload ended");

            Assert.IsTrue(task.GetAwaiter().GetResult());
            Assert.IsTrue(leftOver == null, "The scene came again.");
            Assert.IsEmpty(_rejections);
        }

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
        [UnityTest]
        public IEnumerator AwaitedLoadWithAddressables_RightAfterAPreload_IsRejectedUntilTheActivation()
        {
            yield return InitializeAddressables();
            ResourceLocationMap locator = AddSceneLocator();
            try
            {
                _loader.PreloadAdditiveSceneWithAddressables(SceneB);
                UniTask<bool> task = _loader.LoadAdditiveSceneWithAddressablesAsync(SceneA);
                yield return RunUntil(() => task.Status.IsCompleted(), "the awaited load ended", maxSeconds: 2.0f);

                Assert.IsFalse(task.GetAwaiter().GetResult());
                Assert.AreEqual(1, _rejections.Count);
                Assert.AreEqual(SceneCommandRejectReason.ActivationPending, _rejections[0].Reason);

                yield return RunUntil(() => PhaseOf(SceneB, isAdditive: true) == ScenePhase.Preloaded, "scene B was preloaded");
                _loader.ActivateAdditiveSceneWithAddressables(SceneB);
                task = _loader.LoadAdditiveSceneWithAddressablesAsync(SceneA);
                yield return RunUntil(() => task.Status.IsCompleted(), "the load ended after the activation");

                Assert.IsTrue(task.GetAwaiter().GetResult());
            }
            finally
            {
                Addressables.RemoveResourceLocator(locator);
            }
        }

        [UnityTest]
        public IEnumerator ReloadSingleSceneAsync_AddressablesLoadFails_ReturnsFalseAndLeavesTheScene()
        {
            yield return InitializeAddressables();
            ResourceLocationMap locator = AddSceneLocator();
            try
            {
                _loader.LoadSingleSceneWithAddressables(SceneA);
                yield return RunUntilLoaded(SceneA, isAdditive: false);
            }
            finally
            {
                Addressables.RemoveResourceLocator(locator);
            }

            GameObject leftOver = new("Left over");
            List<SceneLoadFailedInfo> failures = new();
            _loader.OnSceneLoadFailed += failures.Add;
            LogAssert.ignoreFailingMessages = true;
            try
            {
                UniTask<bool> task = _loader.ReloadSingleSceneAsync();
                yield return RunUntil(() => task.Status.IsCompleted(), "the awaited reload ended");

                Assert.IsFalse(task.GetAwaiter().GetResult());
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
            }

            Assert.AreEqual(1, failures.Count);
            Assert.AreEqual(SceneA, failures[0].Target);
            Assert.IsTrue(leftOver != null, "The scene still stands.");
            Assert.AreEqual(ScenePhase.Loaded, PhaseOf(SceneA, isAdditive: false));
        }
#endif

        private UniTask<bool> RunAsync(SceneCommandType command, string scene) => command switch
        {
            SceneCommandType.LoadAdditive => _loader.LoadAdditiveSceneAsync(scene),
            SceneCommandType.ActivateAdditive => _loader.ActivateAdditiveSceneAsync(scene),
            _ => _loader.UnloadAdditiveSceneAsync(scene),
        };
#endif

#if MU3LIBRARY_ADDRESSABLES_SUPPORT
        private static IEnumerator InitializeAddressables()
        {
            var initialization = Addressables.InitializeAsync(false);
            yield return initialization;
            Addressables.Release(initialization);
        }

        /// <summary>
        /// Makes both scenes addressable under their names and, as Addressables does by default, under
        /// <br/> their asset paths. Addressables loads a scene that is in no bundle by its asset path in the
        /// <br/> editor.
        /// </summary>
        private static ResourceLocationMap AddSceneLocator()
        {
            ResourceLocationMap locator = new(nameof(SceneLoaderTests));
            foreach (string scene in new[] { SceneA, SceneB })
            {
                ResourceLocationBase location = new(
                    scene, PathOf(scene), typeof(SceneProvider).FullName, typeof(SceneInstance));
                locator.Add(scene, location);
                locator.Add(PathOf(scene), location);
            }

            Addressables.AddResourceLocator(locator);
            return locator;
        }

        /// <summary>
        /// The handle of the unload that runs for the scene. The loader gives it to nobody, so only
        /// <br/> its private state tells whether it was released.
        /// </summary>
        private AsyncOperationHandle<SceneInstance> UnloadHandleOf(string scene)
        {
            FieldInfo operations = typeof(SceneLoader).GetField(
                "_unloadAdditiveAddressablesSceneOperations", BindingFlags.Instance | BindingFlags.NonPublic);
            object operation = ((IDictionary)operations.GetValue(_loader))[scene];
            return (AsyncOperationHandle<SceneInstance>)operation.GetType().GetField("AddressablesHandle").GetValue(operation);
        }

        [UnityTest]
        public IEnumerator UnloadAdditiveSceneWithAddressables_Unloaded_ReleasesTheUnloadHandle(
            [Values(true, false)] bool autoReleaseHandle)
        {
            yield return InitializeAddressables();
            ResourceLocationMap locator = AddSceneLocator();
            try
            {
                _loader.LoadAdditiveSceneWithAddressables(SceneA);
                yield return RunUntilLoaded(SceneA, isAdditive: true);

                _loader.UnloadAdditiveSceneWithAddressables(SceneA, autoReleaseHandle);
                AsyncOperationHandle<SceneInstance> handle = UnloadHandleOf(SceneA);
                Assert.IsTrue(handle.IsValid(), "The unload runs.");

                yield return RunUntil(() => PhaseOf(SceneA, isAdditive: true) == ScenePhase.None, "scene A was unloaded");

                Assert.IsFalse(SceneManager.GetSceneByName(SceneA).isLoaded);
                Assert.IsFalse(handle.IsValid(), "Nobody else can release the handle.");
            }
            finally
            {
                Addressables.RemoveResourceLocator(locator);
            }
        }

        [UnityTest]
        public IEnumerator ReloadSingleScene_LoadedWithAddressables_LoadsItsKeyAgain()
        {
            yield return InitializeAddressables();
            ResourceLocationMap locator = AddSceneLocator();
            string key = PathOf(SceneA);
            try
            {
                _loader.LoadSingleSceneWithAddressables(key);
                yield return RunUntilLoaded(SceneA, isAdditive: false);
                GameObject leftOver = new("Left over");
                List<SceneLifecycleInfo> reports = new();
                _loader.OnSingleSceneLifecycle += reports.Add;

                _loader.ReloadSingleScene();
                yield return RunUntilLoaded(SceneA, isAdditive: false);

                Assert.IsTrue(leftOver == null, "The scene came again.");
                Assert.IsTrue(reports.TrueForAll(info => info.IsAddressables && info.Target == key));
                Assert.AreEqual(ScenePhase.Loaded, reports[^1].Phase);
                Assert.IsEmpty(_rejections);
            }
            finally
            {
                Addressables.RemoveResourceLocator(locator);
            }
        }
#endif

        [UnityTest]
        public IEnumerator LoadSingleScene_CurrentScene_LeavesItWithoutAnEvent()
        {
            Load(SceneA, isAdditive: false, autoActivate: true);
            yield return RunUntilLoaded(SceneA, isAdditive: false);
            List<(string Scene, ScenePhase Phase)> phases = RecordPhases(isAdditive: false);

            _loader.LoadSingleScene(SceneA);
            Load(SceneA, isAdditive: false, autoActivate: true);

            Assert.IsFalse(_loader.IsLoading);
            Assert.IsEmpty(phases);
            Assert.IsEmpty(_rejections);
        }

        [UnityTest]
        public IEnumerator ReloadSingleScene_CurrentScene_LoadsItOnceWithTheEventsOfALoad()
        {
            Load(SceneA, isAdditive: false, autoActivate: true);
            yield return RunUntilLoaded(SceneA, isAdditive: false);
            GameObject leftOver = new("Left over");
            List<(string Scene, ScenePhase Phase)> phases = RecordPhases(isAdditive: false);
            List<string> names = new();
            _loader.OnSingleSceneLoadStarted += scene => names.Add($"start {scene}");
            _loader.OnSingleSceneLoaded += scene => names.Add($"end {scene}");
            _loader.OnSingleSceneChanged += (previous, current) => names.Add($"{previous} to {current}");

            // Twice, as a restart button does that is pressed again while the scene loads.
            _loader.ReloadSingleScene();
            _loader.ReloadSingleScene();
            Assert.IsTrue(_loader.IsLoading);
            yield return RunUntilLoaded(SceneA, isAdditive: false);

            Assert.IsTrue(leftOver == null, "The scene came again.");
            Assert.AreEqual(SceneA, _loader.CurrentSceneName);
            CollectionAssert.AreEqual(Array.ConvertAll(LoadPhases, phase => (SceneA, phase)), phases);
            CollectionAssert.AreEqual(new[] { $"start {SceneA}", $"end {SceneA}", $"{SceneA} to {SceneA}" }, names);
            Assert.IsEmpty(_rejections);
        }

        [UnityTest]
        public IEnumerator ReloadSingleScene_WhileAnotherSceneLoads_IsRejectedAsBusy()
        {
            Load(SceneA, isAdditive: false, autoActivate: true);
            yield return RunUntilLoaded(SceneA, isAdditive: false);

            Load(SceneB, isAdditive: false, autoActivate: true);
            _loader.ReloadSingleScene();

            Assert.AreEqual(1, _rejections.Count);
            Assert.AreEqual(SceneA, _rejections[0].Target);
            Assert.AreEqual(SceneCommandType.ReloadSingle, _rejections[0].CommandType);
            Assert.AreEqual(SceneCommandRejectReason.Busy, _rejections[0].Reason);
            yield return RunUntilLoaded(SceneB, isAdditive: false);
        }

        [UnityTest]
        public IEnumerator LoadAdditiveScene_WhileAnotherLoadRuns_LoadsBoth()
        {
            Load(SceneA, isAdditive: true, autoActivate: true);
            Load(SceneB, isAdditive: true, autoActivate: true);

            yield return RunUntilLoaded(SceneA, isAdditive: true);
            yield return RunUntilLoaded(SceneB, isAdditive: true);

            Assert.IsEmpty(_rejections);
        }

        [UnityTest]
        public IEnumerator OnScenePreloaded_HandlerActivates_ReportsEachPhaseOnceInOrder([Values(false, true)] bool isAdditive)
        {
            List<(string Scene, ScenePhase Phase)> phases = RecordPhases(isAdditive);
            _loader.OnSingleScenePreloaded += _loader.ActivateSingleScene;
            _loader.OnAdditiveScenePreloaded += _loader.ActivateAdditiveScene;

            Load(SceneA, isAdditive, autoActivate: false);
            yield return RunUntilLoaded(SceneA, isAdditive);

            CollectionAssert.AreEqual(Array.ConvertAll(LoadPhases, phase => (SceneA, phase)), phases);
            Assert.IsEmpty(_rejections);
        }

        [UnityTest]
        public IEnumerator OnSingleSceneLifecycle_HandlerLoadsTheNextScene_EverySubscriberHearsItInOrder()
        {
            // The handler that goes on comes first, so the recorder after it, such as a loading
            // screen, hears the events that the handler's command causes.
            _loader.OnSingleSceneLifecycle += info =>
            {
                if (info.Target == SceneA && info.Phase == ScenePhase.Loaded)
                {
                    Load(SceneB, isAdditive: false, autoActivate: true);
                }
            };
            List<(string Scene, ScenePhase Phase)> phases = RecordPhases(isAdditive: false);
            List<string> names = new();
            _loader.OnSingleSceneLoadStarted += scene => names.Add($"start {scene}");
            _loader.OnSingleSceneLoaded += scene => names.Add($"end {scene}");

            Load(SceneA, isAdditive: false, autoActivate: true);
            yield return RunUntil(
                () => _rejections.Count > 0 || PhaseOf(SceneB, isAdditive: false) == ScenePhase.Loaded,
                "scene B was loaded");

            Assert.IsEmpty(_rejections, "A handler may start the next load as soon as the scene is loaded.");

            List<(string Scene, ScenePhase Phase)> expected = new();
            expected.AddRange(Array.ConvertAll(LoadPhases, phase => (SceneA, phase)));
            expected.AddRange(Array.ConvertAll(LoadPhases, phase => (SceneB, phase)));
            CollectionAssert.AreEqual(expected, phases);
            CollectionAssert.AreEqual(
                new[] { $"start {SceneA}", $"end {SceneA}", $"start {SceneB}", $"end {SceneB}" },
                names);
        }

        [UnityTest]
        public IEnumerator OnAdditiveSceneLifecycle_HandlerSwapsTheScenes_IsNotRejectedAsBusy()
        {
            _loader.OnAdditiveSceneLifecycle += info =>
            {
                if (info.Target == SceneA && info.Phase == ScenePhase.Loaded)
                {
                    _loader.UnloadAdditiveScene(SceneA);
                }
                else if (info.Target == SceneA && info.Phase == ScenePhase.Unloaded)
                {
                    Load(SceneB, isAdditive: false, autoActivate: true);
                }
            };

            Load(SceneA, isAdditive: true, autoActivate: true);
            yield return RunUntil(
                () => _rejections.Count > 0 || PhaseOf(SceneB, isAdditive: false) == ScenePhase.Loaded,
                "scene B was loaded");

            Assert.IsEmpty(_rejections, "A handler may give the next command as soon as the scene is loaded or unloaded.");
        }
    }
}
#endif
