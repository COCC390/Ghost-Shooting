using System;
using System.Collections.Generic;
using UnityEngine;

namespace Konzit.GameSystem
{
    public class PopupManager : BaseGUIElementManager
    {
        private Dictionary<Type, BasePopup> _popupCaches;
        private readonly HashSet<BaseGUIElement> _visiblePopups = new();
        public bool HasVisiblePopups => _visiblePopups.Count > 0;
        public event Action VisibilityChanged;
        protected override void OnTransitionStarted(BaseGUIElement popup, bool showing)
        {
            if (showing && _visiblePopups.Add(popup)) VisibilityChanged?.Invoke();
        }
        protected override void OnTransitionCompleted(BaseGUIElement popup, bool showing)
        {
            if (!showing && _visiblePopups.Remove(popup)) VisibilityChanged?.Invoke();
        }
        private void OnDisable() { _visiblePopups.Clear(); VisibilityChanged?.Invoke(); }
        private void OnEnable()
        {
            if (_popupCaches == null) return;
            foreach (var popup in _popupCaches.Values)
                if (popup != null && popup.gameObject.activeInHierarchy) _visiblePopups.Add(popup);
            VisibilityChanged?.Invoke();
        }

        public void Initialize()
        {
            if (_popupCaches == null)
                _popupCaches = new Dictionary<Type, BasePopup>();
        }

        public BasePopup Get<T>()
        {
            var popupType = typeof(T);

            if (_popupCaches.ContainsKey(popupType))
                return _popupCaches[popupType];
            return null;
        }

        public void Show<T>() where T : IGUIElement
        {
            var popup = GetOrCreate<T>();
            if (popup != null)
                StartCoroutine(ShowInternal(popup));
        }

        public void Show<TPopup, TData>(TData data) where TPopup : BasePopupWithData<TData>
        {
            var popup = (TPopup)GetOrCreate<TPopup>();
            if (popup != null)
                StartCoroutine(ShowInternal(popup, () => popup.BindData(data)));
        }

        private BasePopup GetOrCreate<T>() where T : IGUIElement
        {
            var popupType = typeof(T);
            if (_popupCaches.TryGetValue(popupType, out var cached) && cached != null)
                return cached;

            var template = (BasePopup)viewStored.GetGUIElement<T>();
            if (template == null)
            {
                Debug.Log($"Can't find popup with type {popupType}");
                return null;
            }

            var popup = InstantiateInactive(template);
            popup.Initialize();
            popup.HideAction += Hide<T>;
            _popupCaches[popupType] = popup;
            return popup;
        }

        public void Hide<T>() where T : IGUIElement
        {
            var popupType = typeof(T);
            if (_popupCaches.ContainsKey(popupType))
            {
                var popup = _popupCaches[popupType];
                StartCoroutine(HideInternal(popup));
            }
        }

    }
}
