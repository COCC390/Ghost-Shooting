using UnityEngine;

namespace Konzit.GameSystem
{
    public enum GUIElementState
    {
        Hidden,
        Showing,
        Shown,
        Hiding
    }

    public class BaseGUIElement : MonoBehaviour, IGUIElement
    {
        [SerializeField] protected BaseGUIAnimation showAnimation;
        [SerializeField] protected BaseGUIAnimation hideAnimation;

        public BaseGUIAnimation ShowAnimation => showAnimation;
        public BaseGUIAnimation HideAnimation => hideAnimation;

        private int _transitionVersion;
        private BaseGUIAnimation _runningAnimation;
        public GUIElementState State { get; private set; }

        internal bool TryBeginTransition(bool showing, out int version)
        {
            version = _transitionVersion;
            if (showing ? State == GUIElementState.Showing || State == GUIElementState.Shown
                : State == GUIElementState.Hiding || State == GUIElementState.Hidden)
                return false;

            version = ++_transitionVersion;
            State = showing ? GUIElementState.Showing : GUIElementState.Hiding;
            var interruptedAnimation = _runningAnimation;
            _runningAnimation = null;
            if (interruptedAnimation != null && !interruptedAnimation.AnimationCompleted)
                interruptedAnimation.StopAnimation();
            return true;
        }

        internal bool IsCurrentTransition(int version)
        {
            return this != null && version == _transitionVersion;
        }

        internal void PlayTransitionAnimation(BaseGUIAnimation animation)
        {
            _runningAnimation = animation;
            animation.PlayFromStart();
        }

        internal void CompleteTransition(bool showing)
        {
            _runningAnimation = null;
            State = showing ? GUIElementState.Shown : GUIElementState.Hidden;
        }

        public virtual void Initialize()
        {
        }

        public virtual void OnShow()
        {
        }

        public virtual void OnShown()
        {
        }

        public virtual void OnHide()
        {
        }

        public virtual void OnHidden()
        {
        }
    }
}
