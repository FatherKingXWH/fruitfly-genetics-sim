using UnityEngine;


/// <summary>
/// 泛型单例基类 —— 任何继承自该类的类，都是单例类
/// </summary>
/// <typeparam name="T">泛型</typeparam>
public abstract class MonoSingleton<T> : MonoBehaviour where T : MonoSingleton<T>
{
    protected static T instance;
    public static T Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType(typeof(T)) as T;
                if (instance == null) instance = new GameObject("_monoSingleton_ " + typeof(T).ToString(), typeof(T)).GetComponent<T>();
            }
            return instance;
        }
    }
    public static M GetInstance<M>() where M : T
    {
        if (instance == null)
        {
            instance = FindObjectOfType(typeof(M)) as M;
            if (instance == null) instance = new GameObject("_monoSingleton_ " + typeof(M).ToString(), typeof(M)).GetComponent<M>();
        }
        return instance as M;
    }
    public virtual void Init()
    {
    }
    private void Awake()
    {
        if (instance == null) instance = this as T;
        Init();
    }

    private void OnApplicationQuit()
    {
        instance = null;
    }
}