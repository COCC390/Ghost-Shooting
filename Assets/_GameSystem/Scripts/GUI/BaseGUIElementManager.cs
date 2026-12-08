using System;
using System.Collections;
using UnityEngine;

namespace Konzit.GameSystem
{
    public class BaseGUIElementManager : MonoBehaviour
    {
        [SerializeField] protected GUIElementStored viewStored;

        protected virtual IEnumerator ShowInternal(BaseGUIElement guiElement)
        {
            return ShowInternal(guiElement, null);
        }

        protected virtual IEnumerator ShowInternal(BaseGUIElement guiElement, Action bindData)
        {
            return TransitionInternal(guiElement, true, bindData);
        }

        protected virtual IEnumerator HideInternal(BaseGUIElement guiElement)
        {
            return TransitionInternal(guiElement, false);
        }

        protected T InstantiateInactive<T>(T template) where T : BaseGUIElement
        {
            // The clone stays inactive until the manager has registered it and can handle its callbacks.
            var staging = new GameObject("GUI Clone Staging");
            staging.SetActive(false);
            try
            {
                var instance = Instantiate(template, staging.transform, false);
                instance.gameObject.SetActive(false);
                instance.transform.SetParent(transform, false);
                return instance;
            }
            finally
            {
                Destroy(staging);
            }
        }

        private IEnumerator TransitionInternal(BaseGUIElement guiElement, bool showing, Action bindData = null)
        {
            if (guiElement == null || !guiElement.TryBeginTransition(showing, out var version))
                yield break;

            if (!guiElement.IsCurrentTransition(version)) yield break;
            OnTransitionStarted(guiElement, showing);
            if (!guiElement.IsCurrentTransition(version)) yield break;

            if (showing)
            {
                guiElement.gameObject.SetActive(true);
                if (!guiElement.IsCurrentTransition(version)) yield break;
                bindData?.Invoke();
                if (!guiElement.IsCurrentTransition(version)) yield break;
                guiElement.OnShow();
            }
            else
            {
                guiElement.OnHide();
            }
            if (!guiElement.IsCurrentTransition(version)) yield break;

            var animation = showing ? guiElement.ShowAnimation : guiElement.HideAnimation;
            if (animation != null && (showing || guiElement.gameObject.activeInHierarchy))
            {
                guiElement.PlayTransitionAnimation(animation);
                yield return new WaitUntil(() => !guiElement.IsCurrentTransition(version)
                    || animation == null || animation.AnimationCompleted);
            }
            // Stopping an animation alone does not cancel its waiting transition.
            if (!guiElement.IsCurrentTransition(version)) yield break;

            if (!showing) guiElement.gameObject.SetActive(false);
            if (!guiElement.IsCurrentTransition(version)) yield break;

            guiElement.CompleteTransition(showing);
            OnTransitionCompleted(guiElement, showing);
            if (!guiElement.IsCurrentTransition(version)) yield break;

            if (showing) guiElement.OnShown();
            else guiElement.OnHidden();
        }

        protected virtual void OnTransitionStarted(BaseGUIElement guiElement, bool showing)
        {
        }

        protected virtual void OnTransitionCompleted(BaseGUIElement guiElement, bool showing)
        {
        }
    }
}
