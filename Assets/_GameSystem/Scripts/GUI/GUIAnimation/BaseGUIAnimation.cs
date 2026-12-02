using UnityEngine;

namespace Konzit.GameSystem
{
    public abstract class BaseGUIAnimation : MonoBehaviour
    {
        protected bool _animationCompleted;

        public bool AnimationCompleted => _animationCompleted;

        internal void PlayFromStart()
        {
            _animationCompleted = false;
            PlayAnimation();
        }

        public abstract void PlayAnimation();
        // Stop the animation's coroutine/tween and detach pending completion callbacks.
        // Preserve its current visual values so the next animation can continue from them.
        public abstract void StopAnimation();
    }
}
