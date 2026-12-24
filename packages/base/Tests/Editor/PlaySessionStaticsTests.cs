using System;
using System.Collections;
using System.Linq;
using Mu3Library.UI.MVP;
using Mu3Library.Utility;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mu3Library.Tests
{
    /// <summary>
    /// Static state that starts over in each play session. The sessions are entered without a domain
    /// reload, as new projects enter them from Unity 6.6 on, so nothing else clears it.
    /// </summary>
    public class PlaySessionStaticsTests
    {
        private const int MaxFrames = 60;
        private const string AddedLayer = "PlaySessionStaticsTests";
        private const int AddedLayerId = 643643;

        private sealed class BackView : View { }

        private sealed class FrontView : View { }

        private sealed class EmptyModel : Model<Arguments> { }

        private sealed class BackPresenter : Presenter<BackView, EmptyModel, Arguments> { }

        private sealed class FrontPresenter : Presenter<FrontView, EmptyModel, Arguments> { }

        private bool _enterPlayModeOptionsEnabled;
        private EnterPlayModeOptions _enterPlayModeOptions;



        [SetUp]
        public void SetUp()
        {
            _enterPlayModeOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            _enterPlayModeOptions = EditorSettings.enterPlayModeOptions;

            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (EditorApplication.isPlaying)
            {
                yield return new ExitPlayMode();
            }

            EditSortingLayers(RemoveAddedLayer);

            EditorSettings.enterPlayModeOptions = _enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = _enterPlayModeOptionsEnabled;
        }

        private static void EditSortingLayers(Action<SerializedProperty> edit)
        {
            SerializedObject tagManager = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

            edit(tagManager.FindProperty("m_SortingLayers"));

            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddLayerInFront(SerializedProperty layers)
        {
            layers.arraySize++;

            SerializedProperty layer = layers.GetArrayElementAtIndex(layers.arraySize - 1);
            layer.FindPropertyRelative("name").stringValue = AddedLayer;
            layer.FindPropertyRelative("uniqueID").longValue = AddedLayerId;
        }

        private static void RemoveAddedLayer(SerializedProperty layers)
        {
            for (int i = layers.arraySize - 1; i >= 0; i--)
            {
                if (layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == AddedLayer)
                {
                    layers.DeleteArrayElementAtIndex(i);
                }
            }
        }

        private static void RegisterView<TView>(MVPManager manager, string layerName) where TView : View
        {
            GameObject go = new GameObject(typeof(TView).Name);
            go.SetActive(false);

            TView view = go.AddComponent<TView>();
            view.SetSortingLayer(layerName);

            manager.RegisterViewResource(view);
        }

        private static IEnumerator RunUntil(MVPManager manager, Func<bool> condition, string description)
        {
            for (int i = 0; i < MaxFrames && !condition(); i++)
            {
                manager.Update();
                yield return null;
            }

            Assert.IsTrue(condition(), $"Waited {MaxFrames} frames until {description}.");

            // The manager takes note of it in its next update.
            manager.Update();
        }

        [UnityTest]
        public IEnumerator SortingLayerAddedBetweenSessions_IsInFrontInTheNextOne()
        {
            string defaultLayer = SortingLayer.layers[0].name;

            yield return new EnterPlayMode(false);

            MVPManager manager = new MVPManager();
            RegisterView<BackView>(manager, defaultLayer);
            IPresenter back = manager.Open<BackPresenter>();
            yield return RunUntil(manager, () => back.ViewState == ViewState.Opened, "the window opened");

            yield return new ExitPlayMode();

            EditSortingLayers(AddLayerInFront);

            yield return new EnterPlayMode(false);

            manager = new MVPManager();
            CollectionAssert.AreEqual(SortingLayer.layers.Select(layer => layer.name), manager.SortingLayers);

            RegisterView<FrontView>(manager, AddedLayer);
            RegisterView<BackView>(manager, defaultLayer);
            IPresenter front = manager.Open<FrontPresenter>();
            back = manager.Open<BackPresenter>();
            yield return RunUntil(
                manager,
                () => front.ViewState == ViewState.Opened && back.ViewState == ViewState.Opened,
                "both windows opened");

            manager.CloseFocused();
            yield return RunUntil(manager, () => front.ViewState == ViewState.Unloaded, "the window in front closed");
            Assert.AreEqual(ViewState.Opened, back.ViewState);
        }

        [UnityTest]
        public IEnumerator Screen_IsEmptyAfterTheSession()
        {
            yield return new EnterPlayMode(false);

            Assert.AreEqual(new Vector2Int(Screen.width, Screen.height), ScreenChangeNotifier.ScreenSize);
            Assert.AreEqual(Screen.safeArea, ScreenChangeNotifier.SafeArea);

            yield return new ExitPlayMode();

            Assert.AreEqual(Vector2Int.zero, ScreenChangeNotifier.ScreenSize);
            Assert.AreEqual(Rect.zero, ScreenChangeNotifier.SafeArea);
        }
    }
}
