using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public  class UIPool
{
    public UIPool() { }
    public UIPool(string name)
    {
        this.name = name;
    }
    public UIPool(string name,GameObject prefab, Action<GameObject> InitCallback = null, Action<GameObject> ResetCallback=null)
    {
        this.name = name;
        this.prefab = prefab;
        this.InitCallback = InitCallback;
        this.ResetCallback = ResetCallback;
    }
    public GameObject prefab;
    public string name ;
    public List<GameObject> pool=new List<GameObject>();
    public Action<GameObject> InitCallback;
    public Action<GameObject> ResetCallback;
    [SerializeField]
    private Transform root;
    public Transform GetRoot()
    {
        if (root == null)
        {
            root = new GameObject(name+"_Pool").transform;
        }
        return root;
    }
    public GameObject Pop(int count = 1)
    {
        GameObject result = GetOne();
        MyInitAction(result);
        if (InitCallback != null)
        {
            InitCallback(result);
        }
        return result;
    }
    public void Push(GameObject go)
    {
        MyResetAction(go);
        if (ResetCallback != null)
        {
            ResetCallback(go);
        }
        pool.Add(go);
    }
    protected virtual GameObject GetOne()
    {
        GameObject result;
        if (pool.Count > 0)
        {
            result = pool[pool.Count - 1];
            pool.Remove(result);
        }
        else
        {
            result = Instantiate();
        }
        return result;
            }
    protected virtual GameObject Instantiate()
    {
        GameObject go = GameObject.Instantiate(prefab, GetRoot());
        return go;
    }
    protected virtual void MyInitAction(GameObject go)
    {
        go.transform.SetParent(null);

    }
    protected virtual void MyResetAction(GameObject go)
    {
        go.transform.SetParent(GetRoot());
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.zero;

    }
}