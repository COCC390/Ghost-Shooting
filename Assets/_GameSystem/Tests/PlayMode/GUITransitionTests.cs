using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Konzit.GameSystem.Tests
{
    public class ControlledGUIAnimation : BaseGUIAnimation
    {
        public int Plays { get; private set; }
        public int Stops { get; private set; }
        public override void PlayAnimation() { Plays++; }
        public override void StopAnimation() { Stops++; }
        public void Complete() { _animationCompleted = true; }
    }

    public class TrackedView : BaseView
    {
        public int ShownCount { get; private set; }
        public int HiddenCount { get; private set; }
        public Action Showing;
        public Action Hiding;
        public override void OnShow() { Showing?.Invoke(); }
        public override void OnHide() { Hiding?.Invoke(); }
        public override void OnShown() { ShownCount++; }
        public override void OnHidden() { HiddenCount++; }
    }

    public class SecondView : TrackedView { }
    public class ThirdView : TrackedView { }
    public class TrackedPopup : BasePopup
    {
        public int ShownCount { get; private set; }
        public int HiddenCount { get; private set; }
        public int HideCount { get; private set; }
        public Action Showing;
        public override void OnShow() { Showing?.Invoke(); }
        public override void OnHide() { HideCount++; }
        public override void OnShown() { ShownCount++; }
        public override void OnHidden() { HiddenCount++; }
    }

    public class SecondPopup : TrackedPopup { }

    public class GUITransitionTests
    {
        private readonly List<GameObject> _objects = new();
        private ViewManager _views;
        private PopupManager _popups;

        [SetUp]
        public void SetUp()
        {
            _views = Create<ViewManager>();
            _views.Initialize();
            _popups = Create<PopupManager>();
            _popups.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                if (item != null) UnityEngine.Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [UnityTest]
        public IEnumerator RapidViewChangesKeepOnlyLatestView()
        {
            var a = CacheView<TrackedView>();
            var b = CacheView<SecondView>();
            var c = CacheView<ThirdView>();
            var hideA = Animation(a, false);
            var hideB = Animation(b, false);
            _views.Show<TrackedView>();
            yield return Settle();
            _views.Show<SecondView>();
            _views.Show<ThirdView>();
            Assert.AreSame(c, _views.Get());
            hideB.Complete();
            hideA.Complete();
            yield return Settle();
            Assert.IsFalse(a.gameObject.activeSelf);
            Assert.IsFalse(b.gameObject.activeSelf);
            Assert.IsTrue(c.gameObject.activeSelf);
            Assert.AreEqual(1, a.HiddenCount);
        }

        [UnityTest]
        public IEnumerator ReturningToHidingViewCancelsItsHide()
        {
            var a = CacheView<TrackedView>();
            var b = CacheView<SecondView>();
            var hide = Animation(a, false);
            _views.Show<TrackedView>();
            yield return Settle();
            _views.Show<SecondView>();
            _views.Show<TrackedView>();
            yield return Settle();
            Assert.AreEqual(1, hide.Stops);
            Assert.IsTrue(a.gameObject.activeSelf);
            Assert.IsFalse(b.gameObject.activeSelf);
            Assert.AreSame(a, _views.Get());
            Assert.AreEqual(0, a.HiddenCount);
        }

        [UnityTest]
        public IEnumerator HideDuringShowSuppressesShownCallback()
        {
            var a = CacheView<TrackedView>();
            var show = Animation(a, true);
            _views.Show<TrackedView>();
            yield return null;
            _views.Hide();
            Assert.IsNull(_views.Get());
            yield return Settle();
            Assert.AreEqual(1, show.Stops);
            Assert.AreEqual(0, a.ShownCount);
            Assert.AreEqual(1, a.HiddenCount);
            Assert.IsFalse(a.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator RepeatedViewShowAndHideDoNotRepeatCallbacks()
        {
            var a = CacheView<TrackedView>();
            _views.Show<TrackedView>();
            _views.Show<TrackedView>();
            yield return Settle();
            Assert.AreEqual(1, a.ShownCount);
            _views.Hide();
            _views.Hide();
            yield return Settle();
            Assert.AreEqual(1, a.HiddenCount);
        }

        [UnityTest]
        public IEnumerator ViewRequestFromHideCallbackSupersedesOuterShow()
        {
            var a = CacheView<TrackedView>();
            var b = CacheView<SecondView>();
            var c = CacheView<ThirdView>();
            _views.Show<TrackedView>();
            yield return Settle();
            a.Hiding = () => _views.Show<ThirdView>();
            _views.Show<SecondView>();
            yield return Settle();
            Assert.AreSame(c, _views.Get());
            Assert.IsFalse(b.gameObject.activeSelf);
            Assert.AreEqual(0, b.ShownCount);
            Assert.IsTrue(c.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator HideFromShowCallbackClosesViewWithoutOnShown()
        {
            var a = CacheView<TrackedView>();
            a.Showing = _views.Hide;
            _views.Show<TrackedView>();
            yield return Settle();
            Assert.IsNull(_views.Get());
            Assert.IsFalse(a.gameObject.activeSelf);
            Assert.AreEqual(0, a.ShownCount);
        }

        [UnityTest]
        public IEnumerator PopupShowHideShowKeepsVisibilityAndRejectsOldCallbacks()
        {
            var popup = CachePopup<TrackedPopup>();
            var show = Animation(popup, true);
            var hide = Animation(popup, false);
            _popups.Show<TrackedPopup>();
            _popups.Hide<TrackedPopup>();
            _popups.Show<TrackedPopup>();
            hide.Complete();
            show.Complete();
            yield return Settle();
            Assert.AreEqual(1, show.Stops);
            Assert.AreEqual(1, hide.Stops);
            Assert.IsTrue(popup.gameObject.activeSelf);
            Assert.IsTrue(_popups.HasVisiblePopups);
            Assert.AreEqual(1, popup.ShownCount);
            Assert.AreEqual(0, popup.HiddenCount);
        }

        [UnityTest]
        public IEnumerator RepeatedPopupShowRegistersOnlyOneHideHandler()
        {
            var popup = CachePopup<TrackedPopup>();
            _popups.Show<TrackedPopup>();
            _popups.Show<TrackedPopup>();
            _popups.Show<TrackedPopup>();
            yield return Settle();
            var handlers = (Action)GetField(typeof(BasePopup), "HideAction").GetValue(popup);
            Assert.AreEqual(1, handlers.GetInvocationList().Length);
            popup.Hide();
            yield return Settle();
            Assert.AreEqual(1, popup.HideCount);
            Assert.AreEqual(1, popup.HiddenCount);
            Assert.IsFalse(_popups.HasVisiblePopups);
        }

        [UnityTest]
        public IEnumerator DifferentPopupsTransitionIndependently()
        {
            var a = CachePopup<TrackedPopup>();
            var b = CachePopup<SecondPopup>();
            var hide = Animation(a, false);
            _popups.Show<TrackedPopup>();
            _popups.Show<SecondPopup>();
            _popups.Hide<TrackedPopup>();
            hide.Complete();
            yield return Settle();
            Assert.IsFalse(a.gameObject.activeSelf);
            Assert.IsTrue(b.gameObject.activeSelf);
            Assert.IsTrue(_popups.HasVisiblePopups);
        }

        [UnityTest]
        public IEnumerator PopupRemainsVisibleUntilHideCompletes()
        {
            var popup = CachePopup<TrackedPopup>();
            var hide = Animation(popup, false);
            _popups.Show<TrackedPopup>();
            _popups.Hide<TrackedPopup>();
            Assert.IsTrue(_popups.HasVisiblePopups);
            hide.Complete();
            yield return Settle();
            Assert.IsFalse(_popups.HasVisiblePopups);
        }

        [UnityTest]
        public IEnumerator VisibilityListenerCanImmediatelyHidePopup()
        {
            var popup = CachePopup<TrackedPopup>();
            _popups.VisibilityChanged += () =>
            {
                if (_popups.HasVisiblePopups) _popups.Hide<TrackedPopup>();
            };
            _popups.Show<TrackedPopup>();
            yield return Settle();
            Assert.IsFalse(popup.gameObject.activeSelf);
            Assert.IsFalse(_popups.HasVisiblePopups);
            Assert.AreEqual(0, popup.ShownCount);
        }

        [UnityTest]
        public IEnumerator ReplayingCompletedAnimationWaitsForNewCompletion()
        {
            var popup = CachePopup<TrackedPopup>();
            var show = Animation(popup, true);
            _popups.Show<TrackedPopup>();
            show.Complete();
            yield return Settle();
            _popups.Hide<TrackedPopup>();
            yield return Settle();
            _popups.Show<TrackedPopup>();
            yield return Settle();
            Assert.AreEqual(1, popup.ShownCount);
            Assert.IsFalse(show.AnimationCompleted);
            show.Complete();
            yield return Settle();
            Assert.AreEqual(2, popup.ShownCount);
        }

        [UnityTest]
        public IEnumerator UncachedPopupCanHideFromVisibilityListener()
        {
            var prefab = Create<TrackedPopup>();
            var stored = Store(_popups, prefab);
            try
            {
                _popups.VisibilityChanged += () =>
                {
                    if (_popups.HasVisiblePopups) _popups.Hide<TrackedPopup>();
                };
                _popups.Show<TrackedPopup>();
                yield return Settle();
                var popup = (TrackedPopup)_popups.Get<TrackedPopup>();
                Assert.IsNotNull(popup);
                Assert.IsFalse(popup.gameObject.activeSelf);
                Assert.IsFalse(_popups.HasVisiblePopups);
                Assert.AreEqual(0, popup.ShownCount);
            }
            finally { UnityEngine.Object.DestroyImmediate(stored); }
        }

        [UnityTest]
        public IEnumerator UncachedViewCanBeRequestedAgainFromOnShown()
        {
            var prefab = Create<RepeatingView>();
            var stored = Store(_views, prefab);
            RepeatingView.Shown = () => _views.Show<RepeatingView>();
            try
            {
                _views.Show<RepeatingView>();
                yield return Settle();
                Assert.AreEqual(1, _views.transform.childCount);
                Assert.AreEqual(1, ((RepeatingView)_views.Get()).ShownCount);
            }
            finally
            {
                RepeatingView.Shown = null;
                UnityEngine.Object.DestroyImmediate(stored);
            }
        }

        private static GUIElementStored Store(BaseGUIElementManager manager, BaseGUIElement prefab)
        {
            var stored = ScriptableObject.CreateInstance<GUIElementStored>();
            GetField(typeof(GUIElementStored), "_gUIElements").SetValue(stored,
                new List<BaseGUIElement> { prefab });
            GetField(typeof(BaseGUIElementManager), "viewStored").SetValue(manager, stored);
            return stored;
        }

        private T Create<T>() where T : Component
        {
            var item = new GameObject(typeof(T).Name);
            _objects.Add(item);
            return item.AddComponent<T>();
        }

        private T CacheView<T>() where T : BaseView
        {
            var view = Create<T>();
            view.gameObject.SetActive(false);
            var cache = (Dictionary<Type, BaseView>)GetField(typeof(ViewManager), "_viewCaches").GetValue(_views);
            cache.Add(typeof(T), view);
            return view;
        }

        private T CachePopup<T>() where T : BasePopup
        {
            var popup = Create<T>();
            popup.gameObject.SetActive(false);
            var cache = (Dictionary<Type, BasePopup>)GetField(typeof(PopupManager), "_popupCaches").GetValue(_popups);
            cache.Add(typeof(T), popup);
            return popup;
        }

        private ControlledGUIAnimation Animation(BaseGUIElement element, bool show)
        {
            var animation = element.gameObject.AddComponent<ControlledGUIAnimation>();
            GetField(typeof(BaseGUIElement), show ? "showAnimation" : "hideAnimation").SetValue(element, animation);
            return animation;
        }

        private static FieldInfo GetField(Type type, string name)
        {
            return type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        }

        private static IEnumerator Settle()
        {
            yield return null;
            yield return null;
            yield return null;
        }
    }

    public class RepeatingView : TrackedView
    {
        public static Action Shown;
        public override void OnShown()
        {
            base.OnShown();
            Shown?.Invoke();
        }
    }
}
