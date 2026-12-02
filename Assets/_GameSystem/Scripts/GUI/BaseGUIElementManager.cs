using System.Collections;
using UnityEngine;

namespace Konzit.GameSystem
{
    public class BaseGUIElementManager : MonoBehaviour
    {
        [SerializeField] protected GUIElementStored viewStored;

        protected virtual IEnumerator ShowInternal(BaseGUIElement guiElement)
        {
            return TransitionInternal(guiElement, true);
        }

        protected virtual IEnumerator HideInternal(BaseGUIElement guiElement)
        {
            return TransitionInternal(guiElement, false);
        }

        private IEnumerator TransitionInternal(BaseGUIElement guiElement, bool showing)
        {
            if (guiElement == null || !guiElement.TryBeginTransition(showing, out var version))
                yield break;

            if (!guiElement.IsCurrentTransition(version)) yield break;
            OnTransitionStarted(guiElement, showing);
            if (!guiElement.IsCurrentTransition(version)) yield break;

            if (showing) guiElement.OnShow();
            else guiElement.OnHide();
            if (!guiElement.IsCurrentTransition(version)) yield break;

            if (showing) guiElement.gameObject.SetActive(true);
            if (!guiElement.IsCurrentTransition(version)) yield break;

            var animation = showing ? guiElement.ShowAnimation : guiElement.HideAnimation;
            if (animation != null)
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
