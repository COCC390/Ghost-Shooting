using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Konzit.GameSystem.Tests
{
    public class PayloadView : BaseViewWithData<string>
    {
        public bool AwakeRan { get; private set; }
        public bool AwakeAtShow { get; private set; }
        public int DisableCount { get; private set; }
        public string Data => value;
        public string DataAtShow { get; private set; }
        public string DataAtShown { get; private set; }

        private void Awake() => AwakeRan = true;
        private void OnDisable() => DisableCount++;

        public override void OnShow()
        {
            AwakeAtShow = AwakeRan;
            DataAtShow = value;
        }

        public override void OnShown() => DataAtShown = value;
    }

    public class PayloadPopup : BasePopupWithData<string>
    {
        public bool AwakeRan { get; private set; }
        public bool AwakeAtBind { get; private set; }
        public bool AwakeAtShow { get; private set; }
        public bool HideWhenBinding { get; set; }
        public string Data => value;
        public string DataAtShow { get; private set; }
        public string DataAtShown { get; private set; }

        private void Awake() => AwakeRan = true;

        public override void BindData(string data)
        {
            base.BindData(data);
            AwakeAtBind = AwakeRan;
            if (HideWhenBinding) Hide();
        }

        public override void OnShow()
        {
            AwakeAtShow = AwakeRan;
            DataAtShow = value;
        }

        public override void OnShown() => DataAtShown = value;
    }

    public class CoroutineHideAnimation : BaseGUIAnimation
    {
        public int Plays { get; private set; }

        public override void PlayAnimation()
        {
            Plays++;
            StartCoroutine(CompleteNextFrame());
        }

        public override void StopAnimation() => StopAllCoroutines();

        private IEnumerator CompleteNextFrame()
        {
            yield return null;
            _animationCompleted = true;
        }
    }

    public class GUIOpeningTests
    {
        private readonly List<Object> _objects = new();
        private ViewManager _views;
        private PopupManager _popups;
        private IGUIManager _gui;

        [SetUp]
        public void SetUp()
        {
            _views = Create<ViewManager>();
            _popups = Create<PopupManager>();
            var gui = Create<GUIManager>();
            SetField(typeof(GUIManager), gui, "_viewManager", _views);
            SetField(typeof(GUIManager), gui, "_popupManager", _popups);
            gui.InitializeGUIManager();
            _gui = gui;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                if (item != null) Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [UnityTest]
        public IEnumerator HideFromVisibilityListenerSkipsAnimationOnInactivePopup()
        {
            var template = Create<TrackedPopup>();
            var animation = template.gameObject.AddComponent<CoroutineHideAnimation>();
            SetField(typeof(BaseGUIElement), template, "hideAnimation", animation);
            Store(_popups, template);
            _popups.VisibilityChanged += () =>
            {
                if (_popups.HasVisiblePopups) _gui.Hide<TrackedPopup>(GUIElementType.Popup);
            };

            _gui.Show<TrackedPopup>(GUIElementType.Popup);
            yield return Settle();

            var popup = (TrackedPopup)_gui.GetPopup<TrackedPopup>();
            Assert.AreEqual(GUIElementState.Hidden, popup.State);
            Assert.AreEqual(1, popup.HiddenCount);
            Assert.AreEqual(0, popup.ShownCount);
            Assert.AreEqual(0, ((CoroutineHideAnimation)popup.HideAnimation).Plays);
            Assert.IsFalse(popup.gameObject.activeSelf);
            Assert.IsFalse(_popups.HasVisiblePopups);
        }

        [UnityTest]
        public IEnumerator TypedHideClosesOnlyTheMatchingCurrentView()
        {
            Store(_views, Create<TrackedView>(), Create<SecondView>());
            _gui.Show<TrackedView>(GUIElementType.View);
            yield return Settle();
            _gui.Show<SecondView>(GUIElementType.View);
            yield return Settle();
            var current = _gui.GetView();

            _gui.Hide<TrackedView>(GUIElementType.View);
            yield return Settle();
            Assert.AreSame(current, _gui.GetView());
            Assert.IsTrue(current.gameObject.activeSelf);

            _gui.Hide<SecondView>(GUIElementType.View);
            yield return Settle();
            Assert.IsNull(_gui.GetView());
            Assert.IsFalse(current.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator PopupReceivesNewPayloadOnFirstAndCachedShow()
        {
            var template = Create<PayloadPopup>();
            template.BindData("Template");
            Store(_popups, template);

            _gui.ShowPopup<PayloadPopup, string>("First");
            yield return Settle();
            var popup = (PayloadPopup)_gui.GetPopup<PayloadPopup>();
            Assert.IsTrue(popup.AwakeAtBind);
            Assert.AreEqual("First", popup.DataAtShow);
            Assert.AreEqual("Template", template.Data);

            _gui.Hide<PayloadPopup>(GUIElementType.Popup);
            yield return Settle();
            Assert.IsFalse(popup.gameObject.activeSelf);
            _gui.ShowPopup<PayloadPopup, string>("Second");
            yield return Settle();
            Assert.AreSame(popup, _gui.GetPopup<PayloadPopup>());
            Assert.AreEqual("Second", popup.DataAtShow);
        }

        [UnityTest]
        public IEnumerator ViewReceivesNewPayloadOnFirstAndCachedShow()
        {
            var template = Create<PayloadView>();
            template.BindData("Template");
            Store(_views, template, Create<TrackedView>());

            _gui.ShowView<PayloadView, string>("First");
            yield return Settle();
            var view = (PayloadView)_gui.GetView();
            Assert.AreEqual("First", view.DataAtShow);
            Assert.AreEqual("Template", template.Data);

            _gui.Show<TrackedView>(GUIElementType.View);
            yield return Settle();
            Assert.IsFalse(view.gameObject.activeSelf);
            _gui.ShowView<PayloadView, string>("Second");
            yield return Settle();
            Assert.AreSame(view, _gui.GetView());
            Assert.AreEqual("Second", view.DataAtShow);
        }

        [UnityTest]
        public IEnumerator RepeatedPopupShowDoesNotReplacePayloadDuringOrAfterAnimation()
        {
            var template = Create<PayloadPopup>();
            SetShowAnimation(template);
            Store(_popups, template);

            _gui.ShowPopup<PayloadPopup, string>("First");
            yield return Settle();
            var popup = (PayloadPopup)_gui.GetPopup<PayloadPopup>();
            Assert.AreEqual(GUIElementState.Showing, popup.State);
            _gui.ShowPopup<PayloadPopup, string>("During");
            ((ControlledGUIAnimation)popup.ShowAnimation).Complete();
            yield return Settle();
            _gui.ShowPopup<PayloadPopup, string>("After");

            Assert.AreEqual("First", popup.DataAtShown);
            Assert.AreEqual("First", popup.Data);
            Assert.AreEqual(1, ((ControlledGUIAnimation)popup.ShowAnimation).Plays);
        }

        [UnityTest]
        public IEnumerator RepeatedViewShowDoesNotReplacePayloadDuringOrAfterAnimation()
        {
            var template = Create<PayloadView>();
            SetShowAnimation(template);
            Store(_views, template);

            _gui.ShowView<PayloadView, string>("First");
            yield return Settle();
            var view = (PayloadView)_gui.GetView();
            Assert.AreEqual(GUIElementState.Showing, view.State);
            _gui.ShowView<PayloadView, string>("During");
            ((ControlledGUIAnimation)view.ShowAnimation).Complete();
            yield return Settle();
            _gui.ShowView<PayloadView, string>("After");

            Assert.AreEqual("First", view.DataAtShown);
            Assert.AreEqual("First", view.Data);
            Assert.AreEqual(1, ((ControlledGUIAnimation)view.ShowAnimation).Plays);
        }

        [UnityTest]
        public IEnumerator PopupAwakensBeforeOnShowAndItsInactiveTemplateStaysInactive()
        {
            var template = Create<PayloadPopup>(active: false);
            Store(_popups, template);
            _gui.Show<PayloadPopup>(GUIElementType.Popup);
            yield return Settle();

            var popup = (PayloadPopup)_gui.GetPopup<PayloadPopup>();
            Assert.IsTrue(popup.AwakeAtShow);
            Assert.IsFalse(template.AwakeRan);
            Assert.IsFalse(template.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator ViewAwakensBeforeOnShowAndItsActiveTemplateIsNeverDisabled()
        {
            var template = Create<PayloadView>();
            Store(_views, template);
            _gui.Show<PayloadView>(GUIElementType.View);
            yield return Settle();

            var view = (PayloadView)_gui.GetView();
            Assert.IsTrue(view.AwakeAtShow);
            Assert.IsTrue(template.gameObject.activeSelf);
            Assert.AreEqual(0, template.DisableCount);
        }

        [UnityTest]
        public IEnumerator HideFromBindDataCancelsThePopupShowCallback()
        {
            Store(_popups, Create<PayloadPopup>());
            _gui.ShowPopup<PayloadPopup, string>("First");
            yield return Settle();
            var popup = (PayloadPopup)_gui.GetPopup<PayloadPopup>();
            _gui.Hide<PayloadPopup>(GUIElementType.Popup);
            yield return Settle();

            popup.HideWhenBinding = true;
            _gui.ShowPopup<PayloadPopup, string>("Second");
            yield return Settle();

            Assert.AreEqual("Second", popup.Data);
            Assert.AreEqual("First", popup.DataAtShow);
            Assert.AreEqual(GUIElementState.Hidden, popup.State);
            Assert.IsFalse(popup.gameObject.activeSelf);
            Assert.IsFalse(_popups.HasVisiblePopups);
        }

        [UnityTest]
        public IEnumerator StagedPopupClonePreservesRectTransformLayout()
        {
            var managerObject = new GameObject("Layout Manager", typeof(RectTransform), typeof(PopupManager));
            _objects.Add(managerObject);
            var manager = managerObject.GetComponent<PopupManager>();
            manager.Initialize();
            var managerRect = (RectTransform)manager.transform;
            managerRect.sizeDelta = new Vector2(850f, 540f);
            managerRect.pivot = new Vector2(0.3f, 0.6f);

            var templateObject = new GameObject("Layout Popup", typeof(RectTransform), typeof(TrackedPopup));
            _objects.Add(templateObject);
            var template = templateObject.GetComponent<TrackedPopup>();
            var templateRect = (RectTransform)template.transform;
            templateRect.anchorMin = new Vector2(0.1f, 0.2f);
            templateRect.anchorMax = new Vector2(0.8f, 0.9f);
            templateRect.pivot = new Vector2(0.3f, 0.7f);
            templateRect.sizeDelta = new Vector2(-40f, -70f);
            templateRect.anchoredPosition3D = new Vector3(47f, -22f, 1f);
            templateRect.localScale = new Vector3(0.8f, 0.9f, 1f);
            var reference = Object.Instantiate(template, managerRect, false);
            var expected = (RectTransform)reference.transform;
            Store(manager, template);

            manager.Show<TrackedPopup>();
            yield return Settle();
            var actual = (RectTransform)manager.Get<TrackedPopup>().transform;

            Assert.AreSame(managerRect, actual.parent);
            Assert.AreEqual(expected.anchorMin, actual.anchorMin);
            Assert.AreEqual(expected.anchorMax, actual.anchorMax);
            Assert.AreEqual(expected.pivot, actual.pivot);
            Assert.AreEqual(expected.sizeDelta, actual.sizeDelta);
            Assert.AreEqual(expected.anchoredPosition3D, actual.anchoredPosition3D);
            Assert.AreEqual(expected.localScale, actual.localScale);
        }

        private T Create<T>(bool active = true) where T : Component
        {
            var item = new GameObject(typeof(T).Name);
            _objects.Add(item);
            item.SetActive(active);
            return item.AddComponent<T>();
        }

        private void Store(BaseGUIElementManager manager, params BaseGUIElement[] templates)
        {
            var stored = ScriptableObject.CreateInstance<GUIElementStored>();
            _objects.Add(stored);
            SetField(typeof(GUIElementStored), stored, "_gUIElements", new List<BaseGUIElement>(templates));
            SetField(typeof(BaseGUIElementManager), manager, "viewStored", stored);
        }

        private static void SetShowAnimation(BaseGUIElement template)
        {
            var animation = template.gameObject.AddComponent<ControlledGUIAnimation>();
            SetField(typeof(BaseGUIElement), template, "showAnimation", animation);
        }

        private static void SetField(System.Type type, object target, string fieldName, object value)
        {
            type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private static IEnumerator Settle()
        {
            yield return null;
            yield return null;
            yield return null;
        }
    }
}
