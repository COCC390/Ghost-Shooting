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
            var viewType = typeof(T);

            if (_viewCaches.ContainsKey(viewType))
            {
                var view = _viewCaches[viewType];
                StartCoroutine(ShowInternal(view));
            }
            else
            {
                var view = (BaseView)viewStored.GetGUIElement<T>();
                if (view == null)
                {
                    Debug.Log($"Can't find view with type {viewType}");
                    return;
                }

                view.gameObject.SetActive(false);
                var viewInstant = GameObject.Instantiate(view, this.transform);
                viewInstant.Initialize();
                view.gameObject.SetActive(true);
                _viewCaches.Add(viewType, viewInstant);
                StartCoroutine(ShowInternal(viewInstant));
            }
        }

        protected override IEnumerator ShowInternal(BaseGUIElement guiElement)
        {
            if (_currentView == guiElement) yield break;
            var requestVersion = ++_requestVersion;
            var hidingView = _currentView;
            _currentView = (BaseView)guiElement;
            if (hidingView != null) StartCoroutine(HideInternal(hidingView));
            // Lifecycle callbacks may have requested another view while Hide started.
            if (requestVersion != _requestVersion) yield break;
            yield return base.ShowInternal(guiElement);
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
