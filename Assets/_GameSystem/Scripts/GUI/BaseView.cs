using UnityEngine;

namespace Konzit.GameSystem
{
    public class BaseView : BaseGUIElement
    {
    }

    public abstract class BaseViewWithData<T> : BaseView
    {
        protected T value;

        public virtual void BindData(T value)
        {
            this.value = value;
        }
    }
}
