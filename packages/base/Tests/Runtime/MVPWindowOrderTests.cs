using System;
using System.Collections;
using System.Collections.Generic;
using Mu3Library.UI.MVP;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Mu3Library.Tests
{
    /// <summary>
    /// The order windows of different types take on one sorting layer. In play mode, where the event
    /// <br/> system sends a click to the window that is in front.
    /// </summary>
    public class MVPWindowOrderTests
    {
        private const int MaxFrames = 60;

        private sealed class MenuView : View { }

        private sealed class PopupView : View { }

        private sealed class NoticeView : View { }

        private sealed class EmptyModel : Model<Arguments> { }

        private sealed class MenuPresenter : Presenter<MenuView, EmptyModel, Arguments>
        {
            public MenuView View => _view;
        }

        private sealed class PopupPresenter : Presenter<PopupView, EmptyModel, Arguments> { }

        private sealed class NoticePresenter : Presenter<NoticeView, EmptyModel, Arguments>
        {
            public NoticeView View => _view;
        }

        private MVPManager _manager;
        private GameObject _resources;

        [SetUp]
        public void SetUp()
        {
            _manager = new MVPManager();

            // Stands in for prefab assets: the views are active themselves, but nothing shows them.
            _resources = new GameObject("Resources");
            _resources.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            _manager.Dispose();
            Object.Destroy(_resources);
        }

        private void RegisterView<TView>(int sortingOrder, Vector2 anchorMin, Vector2 anchorMax) where TView : View
        {
            GameObject go = new GameObject(typeof(TView).Name, typeof(RectTransform));
            go.transform.SetParent(_resources.transform, false);
            SetAnchors((RectTransform)go.transform, Vector2.zero, Vector2.one);

            TView view = go.AddComponent<TView>();
            view.SetSortingOrder(sortingOrder);

            GameObject button = new GameObject("Button", typeof(Image), typeof(Button));
            button.transform.SetParent(go.transform, false);
            SetAnchors((RectTransform)button.transform, anchorMin, anchorMax);

            _manager.RegisterViewResource(view);
        }

        private void RegisterView<TView>(int sortingOrder) where TView : View
            => RegisterView<TView>(sortingOrder, Vector2.zero, Vector2.one);

        private static void SetAnchors(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax)
        {
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.sizeDelta = Vector2.zero;
        }

        private IEnumerator RunUntil(Func<bool> condition, string description)
        {
            for (int i = 0; i < MaxFrames && !condition(); i++)
            {
                _manager.Update();
                yield return null;
            }

            Assert.IsTrue(condition(), $"Waited {MaxFrames} frames until {description}.");
        }

        private IEnumerator RunUntilOpened(IPresenter presenter)
        {
            yield return RunUntil(() => presenter.ViewState == ViewState.Opened, $"{presenter.GetType().Name} opened");

            // The manager takes note of it in its next update, and only then closes the window on a click.
            _manager.Update();
            yield return null;
        }

        private void Click(float x, float y)
        {
            PointerEventData pointer = new PointerEventData(_manager.EventSystem)
            {
                button = PointerEventData.InputButton.Left,
                position = new Vector2(Screen.width * x, Screen.height * y),
            };

            List<RaycastResult> hits = new List<RaycastResult>();
            _manager.EventSystem.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits, "The click lands on a window.");

            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        [UnityTest]
        public IEnumerator Click_OutsidePopupOverMenu_ClosesPopupAndSkipsMenu([Values(0, 1)] int popupOrder)
        {
            RegisterView<MenuView>(0);
            RegisterView<PopupView>(popupOrder, new Vector2(0.4f, 0.4f), new Vector2(0.6f, 0.6f));

            MenuPresenter menu = (MenuPresenter)_manager.Open<MenuPresenter>();
            yield return RunUntilOpened(menu);

            int menuClicks = 0;
            menu.View.GetComponentInChildren<Button>().onClick.AddListener(() => menuClicks++);

            IPresenter popup = _manager.Open<PopupPresenter>(OutPanelSettings.Standard);
            yield return RunUntilOpened(popup);

            OutPanel outPanel = Object.FindAnyObjectByType<OutPanel>();
            Assert.Greater(outPanel.SortingOrder, menu.SortingOrder, "The OutPanel dims the menu.");
            Assert.Less(outPanel.SortingOrder, popup.SortingOrder, "The OutPanel stays behind its popup.");

            Click(0.5f, 0.5f);
            Assert.AreEqual(ViewState.Opened, popup.ViewState, "A click on the popup leaves it open.");

            Click(0.1f, 0.1f);
            Assert.AreEqual(0, menuClicks, "The menu behind the OutPanel gets no click.");

            yield return RunUntil(() => popup.ViewState == ViewState.Unloaded, "the click closed the popup");
            Assert.AreEqual(ViewState.Opened, menu.ViewState);
        }

        [UnityTest]
        public IEnumerator Open_WindowsWithOrdersApart_KeepTheirOrders()
        {
            RegisterView<MenuView>(0);
            RegisterView<PopupView>(10);
            RegisterView<NoticeView>(0);

            IPresenter menu = _manager.Open<MenuPresenter>();
            NoticePresenter notice = (NoticePresenter)_manager.Open<NoticePresenter>();
            yield return RunUntilOpened(notice);

            // A project can place a window from code as well as in its prefab.
            notice.View.SetSortingOrder(50);

            IPresenter popup = _manager.Open<PopupPresenter>(OutPanelSettings.Standard);
            yield return RunUntilOpened(popup);

            Assert.AreEqual(0, menu.SortingOrder);
            Assert.AreEqual(10, popup.SortingOrder);
            Assert.AreEqual(50, notice.SortingOrder);
        }

        [UnityTest]
        public IEnumerator Open_WindowsWithoutOutPanel_KeepTheirOrders()
        {
            RegisterView<MenuView>(0);
            RegisterView<NoticeView>(0);

            IPresenter page = _manager.Open<MenuPresenter>();
            yield return RunUntilOpened(page);

            IPresenter nextPage = _manager.Open<NoticePresenter>();
            yield return RunUntilOpened(nextPage);

            Assert.AreEqual(0, page.SortingOrder);
            Assert.AreEqual(0, nextPage.SortingOrder);
        }

        [UnityTest]
        public IEnumerator Open_PopupUnderWindowOfHigherOrder_StaysUnderIt()
        {
            RegisterView<MenuView>(0);
            RegisterView<PopupView>(0);
            RegisterView<NoticeView>(1);

            IPresenter menu = _manager.Open<MenuPresenter>();
            IPresenter notice = _manager.Open<NoticePresenter>();
            yield return RunUntilOpened(notice);

            IPresenter popup = _manager.Open<PopupPresenter>(OutPanelSettings.Standard);
            yield return RunUntilOpened(popup);

            Assert.Greater(popup.SortingOrder - 1, menu.SortingOrder, "The OutPanel fits between the two.");
            Assert.Greater(notice.SortingOrder, popup.SortingOrder);
        }

        [UnityTest]
        public IEnumerator Open_PopupsReplacingEachOther_DoNotClimb()
        {
            RegisterView<MenuView>(0);
            RegisterView<PopupView>(0);
            RegisterView<NoticeView>(0);

            IPresenter menu = _manager.Open<MenuPresenter>();
            IPresenter popup = _manager.Open<PopupPresenter>(OutPanelSettings.Standard);
            yield return RunUntilOpened(popup);

            for (int i = 0; i < 6; i++)
            {
                IPresenter previous = popup;
                popup = i % 2 == 0
                    ? _manager.Open<NoticePresenter>(OutPanelSettings.Standard)
                    : _manager.Open<PopupPresenter>(OutPanelSettings.Standard);
                Assert.Greater(popup.SortingOrder, previous.SortingOrder, "The next popup opens in front.");
                yield return RunUntilOpened(popup);

                _manager.Close(previous);
                yield return RunUntil(() => previous.ViewState == ViewState.Unloaded, "the previous popup unloaded");
            }

            Assert.AreEqual(0, menu.SortingOrder);
            Assert.LessOrEqual(popup.SortingOrder, 4, "Only the windows that were still open push a popup up.");
        }
    }
}
