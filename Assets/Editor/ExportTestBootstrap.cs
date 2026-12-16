#if UNITY_EDITOR
/*****************************************************
* 临时测试工具（仅编辑器，不会进发布包）：
* 智慧树实验报告网页里的表格是 ScrollViewExporter 截出来的 PNG，
* 但 Editor 的 MainScene 里没有 ScrollViewExporter 实例，跳步调试时截图链路跑不到。
* 这两个菜单项用于在 Editor 里复现导出：注入 exporter 实例 + 把截图落盘检查。
*****************************************************/
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public static class ExportTestBootstrap
{
    private const string PrefabPath = "Assets/Prefabs/Test/ScrollViewExporter.prefab";
    private const string DumpDir = "D:/UnityProjects/InnovationAndEntrepreneurship_261113/Temp/export_test";

    [MenuItem("Tools/ExportTest/Inject Exporter")]
    public static void Inject()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogWarning("[ExportTest] 需要先进入 Play 模式");
            return;
        }
        if (GameObject.Find("ScrollViewExporter") != null)
        {
            Debug.Log("[ExportTest] exporter 已存在，跳过注入");
            return;
        }
        // 场景切换后 SceneManager.sceneLoaded 回调里 InstantiatePrefab 尚未完成实例化，
        // GameObject.Find 可能拿不到；用 Resources.FindObjectsOfTypeAll 兜底避免重复注入。
        foreach (var existing in Resources.FindObjectsOfTypeAll<ScrollViewExporter>())
        {
            if (existing != null && existing.gameObject.scene.IsValid())
            {
                Debug.Log("[ExportTest] exporter 已存在于已加载场景，跳过注入");
                return;
            }
        }
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("[ExportTest] 找不到 prefab: " + PrefabPath);
            return;
        }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = "ScrollViewExporter";
        Debug.Log("[ExportTest] 已注入 exporter: " + go.name);
    }

    [MenuItem("Tools/ExportTest/Dump Textures")]
    public static void Dump()
    {
        Texture2D[] arr = Moudle2Data.tableImgUrlsArr;
        if (arr == null)
        {
            Debug.LogError("[ExportTest] tableImgUrlsArr 为 null —— 截图流程没跑（exporter 未注入或 OnInit 未触发）");
            return;
        }
        Directory.CreateDirectory(DumpDir);
        int ok = 0;
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] == null)
            {
                Debug.LogWarning("[ExportTest] table_" + i + " 为 null");
                continue;
            }
            File.WriteAllBytes(Path.Combine(DumpDir, "table_" + i + ".png"), arr[i].EncodeToPNG());
            ok++;
        }
        Debug.Log("[ExportTest] 已导出 " + ok + "/" + arr.Length + " 张到 " + DumpDir);
    }
}

/// <summary>
/// 编辑器里 MainScene 没有 ScrollViewExporter，导致 Moudle2ResultView.OnInit 跳过截图、
/// ScrollViewExporter.isReady 一直是 false，结果页的「提交报告」按钮被 ButtonEvent 门闸挡住，流程走不完。
/// 这里在每次进入 Play 时自动注入一个 exporter 实例（只在编辑器生效，不写回场景文件、不进发布包）。
/// </summary>
[InitializeOnLoad]
public static class ExportTestAutoInject
{
    static ExportTestAutoInject()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
            ExportTestBootstrap.Inject();
    }

    /// <summary>
    /// 模块1结束会 LoadScene(0) 重载 MainScene，把 Play 开始时注入的 exporter 销毁；
    /// 之后进模块2结果页 GameObject.Find 找不到 → isReady 永远 false → 提交按钮被门闸卡死。
    /// 每次场景加载完补注入（已有则跳过），Moudle1Scene1 自带 exporter 时不会重复。
    /// 仅编辑器生效，不写回场景、不进发布包。
    /// </summary>
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!EditorApplication.isPlaying) return;
        // 先退订再加，避免多次场景加载累积 lambda 重复注入。
        EditorApplication.delayCall -= TryInjectAfterSceneLoad;
        EditorApplication.delayCall += TryInjectAfterSceneLoad;
    }

    static void TryInjectAfterSceneLoad()
    {
        if (EditorApplication.isPlaying)
            ExportTestBootstrap.Inject();
    }
}
#endif
