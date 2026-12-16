#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>把月成本详情表的【月销售量】表头改成两行提示 + 橙色（直接写进 prefab）。</summary>
public static class SalesHeaderOrangeTool
{
    private const string PREFAB = "Assets/Resources/UI/Moudle2ProductMonthCostView.prefab";
    private const string MENU = "Tools/Debug/月销售量表头改橙色两行";

    [MenuItem(MENU)]
    public static void Run()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PREFAB);
        Transform header = Find(root.transform, "ItemName");
        if (header == null)
        {
            Debug.LogError("[SalesHeaderOrange] 找不到 ItemName");
            PrefabUtility.UnloadPrefabContents(root);
            return;
        }
        Text t = header.GetComponent<Text>();
        if (t == null)
        {
            Debug.LogError("[SalesHeaderOrange] ItemName 没有 Text 组件");
            PrefabUtility.UnloadPrefabContents(root);
            return;
        }
        t.text = "月销售量\n（修改本列）";
        t.color = new Color(1f, 0.647f, 0f, 1f);
        PrefabUtility.SaveAsPrefabAsset(root, PREFAB);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("[SalesHeaderOrange] 完成：表头=" + t.text.Replace("\n", "|") + " 颜色=" + t.color);
    }

    private static Transform Find(Transform tr, string name)
    {
        foreach (Transform c in tr)
        {
            if (c.name == name) return c;
            Transform r = Find(c, name);
            if (r != null) return r;
        }
        return null;
    }
}
#endif
