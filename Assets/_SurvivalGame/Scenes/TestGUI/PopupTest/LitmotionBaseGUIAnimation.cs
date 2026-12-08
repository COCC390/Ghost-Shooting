using Konzit.GameSystem;
using LitMotion.Animation;
using System.Collections;
using UnityEngine;

public class LitmotionBaseGUIAnimation : BaseGUIAnimation
{
    [SerializeField] private LitMotionAnimation _litmotionAnimation;
    private Coroutine _currentAnim;

    public override void PlayAnimation()
    {
        _animationCompleted = false;
        _currentAnim = StartCoroutine(PlayAnimationCoroutine());
    }

    private IEnumerator PlayAnimationCoroutine()
    {
        _litmotionAnimation.Play();
        yield return new WaitUntil(() => !_litmotionAnimation.IsPlaying);
        _animationCompleted = true;
        _litmotionAnimation.Stop();
    }

    public override void StopAnimation()
    {
        StopCoroutine(_currentAnim);
    }
}
