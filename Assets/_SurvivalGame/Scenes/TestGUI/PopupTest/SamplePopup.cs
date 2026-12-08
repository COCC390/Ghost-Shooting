using Konzit.GameSystem;
using UnityEngine;

public class SamplePopup : BasePopup
{
    public override void OnHide()
    {
        base.OnHide();
        Debug.Log("Hide");
    }

    public override void OnHidden()
    {
        base.OnHidden();
        Debug.Log("Hidden");
    }
}
