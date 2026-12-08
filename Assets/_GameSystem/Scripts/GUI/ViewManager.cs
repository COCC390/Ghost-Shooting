using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Konzit.GameSystem
{
    public class ViewManager : BaseGUIElementManager
    {
        private Dictionary<Type, BaseView> _viewCaches;
        private BaseView _currentView;
        private int _requestVersion;

        public void Initialize()
        {
            _viewCaches = new Dictionary<Type, BaseView>();
        }

        public BaseView Get()
        {
            if (_currentView == null)
                return null;
            return _currentView;
        }

        public void Show<T>() where T : IGUIElement
        {
            var view = GetOrCreate<T>();
            if (view != null)
                StartCoroutine(ShowInternal(view));
        }

        public void Show<TView, TData>(TData data) where TView : BaseViewWithData<TData>
        {
            var view = (TView)GetOrCreate<TView>();
            if (view != null)
                StartCoroutine(ShowInternal(view, () => view.BindData(data)));
        }

        private BaseView GetOrCreate<T>() where T : IGUIElement
        {
            var viewType = typeof(T);
            if (_viewCaches.TryGetValue(viewType, out var cached))
                return cached;

            var template = (BaseView)viewStored.GetGUIElement<T>();
            if (template == null)
            {
                Debug.Log($"Can't find view with type {viewType}");
                return null;
            }

            var view = InstantiateInactive(template);
            view.Initialize();
            _viewCaches.Add(viewType, view);
            return view;
        }

        protected override IEnumerator ShowInternal(BaseGUIElement guiElement, Action bindData)
        {
            if (_currentView == guiElement) yield break;
            var requestVersion = ++_requestVersion;
            var hidingView = _currentView;
            _currentView = (BaseView)guiElement;
            if (hidingView != null) StartCoroutine(HideInternal(hidingView));
            // Lifecycle callbacks may have requested another view while Hide started.
            if (requestVersion != _requestVersion) yield break;
            yield return base.ShowInternal(guiElement, bindData);
        }

        public void Hide<T>() where T : IGUIElement
        {
            if (_currentView != null && _currentView.GetType() == typeof(T))
                Hide();
        }

        public void Hide()
        {
            if (_currentView == null) return;
            ++_requestVersion;
            var hidingView = _currentView;
            _currentView = null;
            StartCoroutine(HideInternal(hidingView));
        }
    }
}
