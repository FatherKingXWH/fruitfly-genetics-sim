using UnityEngine;

public class MoudleControl : MonoBehaviour
{
    /// <summary>
    /// 选择性别
    /// </summary>
    public bool famale;
    public MoudleBase moudle;

    public T SetMoudle<T>() where T : MoudleBase
    {
        if (moudle != null)
        {
            Destroy(moudle);
        }
        moudle = gameObject.AddComponent<T>();
        return (T)moudle;
    }

    public void Clear()
    {
        if (moudle != null)
        {
            Destroy(moudle);
            moudle = null;
        }
    }
}
