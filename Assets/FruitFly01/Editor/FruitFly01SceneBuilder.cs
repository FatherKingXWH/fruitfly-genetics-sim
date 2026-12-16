using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 在 Assets/FruitFly01/Scenes 下创建 01 独立入口场景。
/// 场景内容极简：一个挂 FruitFly01SceneEntry 的根物体。
/// 相机/UIComponent 由 SKFramework 预制体在运行时自动实例化，场景内不重复放。
/// </summary>
public static class FruitFly01SceneBuilder
{
    public const string SCENE_DIR = "Assets/FruitFly01/Scenes";
    public const string SCENE_PATH = SCENE_DIR + "/FruitFly01_01.unity";

    [MenuItem("FruitFly01/Scene/Create 01 Entry Scene")]
    public static void CreateScene()
    {
        if (!Directory.Exists(SCENE_DIR))
            Directory.CreateDirectory(SCENE_DIR);

        // 若当前场景有未保存改动，先保存，避免 NewScene 丢失
        var cur = SceneManager.GetActiveScene();
        if (cur.IsValid() && cur.isDirty)
            EditorSceneManager.SaveScene(cur);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var entry = new GameObject("FruitFly01_SceneEntry");
        entry.AddComponent<FruitFly01SceneEntry>();

        EditorSceneManager.SaveScene(scene, SCENE_PATH);
        AssetDatabase.SaveAssets();

        AddToBuildSettings();

        Debug.Log("[FruitFly01] entry scene created: " + SCENE_PATH + " (added to Build Settings, not first)");
    }

    static void AddToBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool exists = false;
        foreach (var s in list) if (s.path == SCENE_PATH) { exists = true; break; }
        if (!exists)
        {
            list.Add(new EditorBuildSettingsScene(SCENE_PATH, true)); // 追加末尾，不设为首个
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
