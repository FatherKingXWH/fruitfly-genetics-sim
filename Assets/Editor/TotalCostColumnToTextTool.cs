#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 把月成本详情表的【总成本】列整列照抄【单位成本】列的纯 Text 结构：
/// 删除原 InputField 单元格，克隆单位成本列的 Text 单元格。
/// </summary>
public static class TotalCostColumnToTextTool
{
    private const string PREFAB = "Assets/Resources/UI/Moudle2ProductMonthCostView.prefab";
    private const string MENU = "Tools/Debug/总成本列照抄单位成本列改纯Text";

    [MenuItem(MENU)]
    public static void Run()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PREFAB);
        Transform total = Find(root.transform, "Table_MonthlyTotalCost");
        Transform per = Find(root.transform, "Table_MonthlyPerCost");
        if (total == null || per == null)
        {
            Debug.LogError("[TotalCostToText] 找不到表格: total=" + (total != null) + " per=" + (per != null));
            PrefabUtility.UnloadPrefabContents(root);
            return;
        }

        int rows = per.childCount;
        Debug.Log("[TotalCostToText] 单位成本列行数=" + rows + " 总成本列原行数=" + total.childCount);

        // 删除总成本列所有旧单元格（InputField1）
        for (int j = total.childCount - 1; j >= 0; j--)
            Object.DestroyImmediate(total.GetChild(j).gameObject, true);

        // 照抄单位成本列的 Text 单元格
        for (int i = 0; i < rows; i++)
        {
            GameObject src = per.GetChild(i).gameObject;
            GameObject clone = Object.Instantiate(src);
            clone.name = src.name;
            clone.transform.SetParent(total, false);
            clone.transform.SetSiblingIndex(i);
            Text t = clone.GetComponentInChildren<Text>(true);
            if (t != null) t.text = "0.00";
        }

        PrefabUtility.SaveAsPrefabAsset(root, PREFAB);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("[TotalCostToText] 完成：总成本列已照抄单位成本列改为纯 Text");
    }

    private static Transform Find(Transform t, string name)
    {
        foreach (Transform c in t)
        {
            if (c.name == name) return c;
            Transform r = Find(c, name);
            if (r != null) return r;
        }
        return null;
    }
}
#endif
