#if UNITY_EDITOR
// URP 迁移辅助菜单（Built-in → URP 14，优先 Lab_BSL2）。
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class UrpMigration
{
    const string URP_DIR = "Assets/Settings/URP";
    const string URP_ASSET = URP_DIR + "/URP_Asset.asset";
    const string URP_RENDERER = URP_DIR + "/URP_Renderer.asset";
    const string BSL2_SCENE = "Assets/Scene/Test/Lab_BSL2.unity";
    const string DS3_SCENE = "Assets/Scene/Test/Lab_DS3.unity";

    [MenuItem("Tools/URP/2 Create URP Assets & Activate")]
    public static void CreateAndActivate()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Settings"))
            AssetDatabase.CreateFolder("Assets", "Settings");
        if (!AssetDatabase.IsValidFolder(URP_DIR))
            AssetDatabase.CreateFolder("Assets/Settings", "URP");

        var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(URP_RENDERER);
        if (rd == null)
        {
            rd = ScriptableObject.CreateInstance<UniversalRendererData>();
            rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            AssetDatabase.CreateAsset(rd, URP_RENDERER);
            Debug.Log("[URP] created renderer data, postProcessData=" + (rd.postProcessData != null));
        }

        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(URP_ASSET);
        if (asset == null)
        {
            asset = UniversalRenderPipelineAsset.Create(rd);
            AssetDatabase.CreateAsset(asset, URP_ASSET);
            Debug.Log("[URP] created pipeline asset");
        }

        // 移动端/WebGL 友好的起点（后续可再调）
        asset.supportsHDR = false;
        asset.msaaSampleCount = 1;
        asset.shadowDistance = 15f;
        asset.renderScale = 1f;
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();

        GraphicsSettings.defaultRenderPipeline = asset;
        QualitySettings.renderPipeline = asset;

        // 每个质量档的 customRenderPipeline 也指向它（否则某些质量档仍走 Built-in）
        var qsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
        var so = new SerializedObject(qsAsset);
        var arr = so.FindProperty("m_QualitySettings");
        if (arr != null)
        {
            for (int i = 0; i < arr.arraySize; i++)
            {
                var e = arr.GetArrayElementAtIndex(i);
                var p = e.FindPropertyRelative("customRenderPipeline");
                if (p != null) p.objectReferenceValue = asset;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[URP] ACTIVATED asset=" + URP_ASSET);
    }

    static void ConvertSceneMaterials(string scenePath, string tag)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        int converted = 0, skipped = 0, failed = 0;
        var done = new HashSet<int>();
        var upgrader = new UnityEditor.Rendering.Universal.StandardUpgrader("Standard");
        foreach (var r in Object.FindObjectsOfType<Renderer>(true))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue;
                if (m.shader == null) { failed++; continue; }
                if (m.shader.name.StartsWith("Universal Render Pipeline")) { skipped++; continue; }
                if (m.shader.name != "Standard" && m.shader.name != "Standard (Specular setup)") { skipped++; continue; }
                if (!done.Add(m.GetInstanceID())) continue;

                var emiTex = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
                var emiCol = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
                var bump = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
                try
                {
                    MaterialUpgrader.Upgrade(m, upgrader, MaterialUpgrader.UpgradeFlags.None);
                    if (emiTex != null)
                    {
                        m.SetTexture("_EmissionMap", emiTex);
                        m.SetColor("_EmissionColor", emiCol);
                        m.EnableKeyword("_EMISSION");
                    }
                    if (bump != null)
                    {
                        m.SetTexture("_BumpMap", bump);
                        m.EnableKeyword("_NORMALMAP");
                    }
                    EditorUtility.SetDirty(m);
                    converted++;
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[URP] convert failed " + m.name + ": " + e.Message);
                    failed++;
                }
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[URP] " + tag + " converted=" + converted + " skipped=" + skipped + " failed=" + failed);
    }

    [MenuItem("Tools/URP/3 Convert Lab_BSL2 Materials")]
    public static void ConvertBSL2() { ConvertSceneMaterials(BSL2_SCENE, "Lab_BSL2"); }

    [MenuItem("Tools/URP/4 Convert Lab_DS3 Materials")]
    public static void ConvertDS3() { ConvertSceneMaterials(DS3_SCENE, "Lab_DS3"); }

    [MenuItem("Tools/URP/7 Add URP Camera Data to FPSController Prefab")]
    public static void FixFpsPrefab()
    {
        const string path = "Assets/ScriptLibrary/FirstPersonCharacter_/Prefabs/FPSController.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        int added = 0, total = 0;
        foreach (var cam in root.GetComponentsInChildren<Camera>(true))
        {
            total++;
            var d = cam.GetComponent<UniversalAdditionalCameraData>();
            if (d == null) { d = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); added++; }
            d.renderPostProcessing = true;
        }
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("[URP] FPSController prefab cameras=" + total + " uadAdded=" + added);
    }

    /// <summary>创建 URP 全局后处理 Profile（ACES 色调映射 + 色彩微调），放 Resources 供运行时 Volume 加载。</summary>
    [MenuItem("Tools/URP/6 Create URP Post Profile")]
    public static void CreatePostProfile()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        const string path = "Assets/Resources/URP_LabPostProfile.asset";
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (prof == null)
        {
            prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, path);
        }
        if (!prof.TryGet<Tonemapping>(out var tone)) tone = prof.Add<Tonemapping>(true);
        tone.mode.overrideState = true;
        tone.mode.value = TonemappingMode.ACES;
        if (!prof.TryGet<ColorAdjustments>(out var ca)) ca = prof.Add<ColorAdjustments>(true);
        ca.postExposure.overrideState = true;
        ca.postExposure.value = 0f;
        ca.contrast.overrideState = true;
        ca.contrast.value = 8f;
        ca.saturation.overrideState = true;
        ca.saturation.value = 4f;
        EditorUtility.SetDirty(prof);
        AssetDatabase.SaveAssets();
        Debug.Log("[URP] post profile saved " + path);
    }
}
#endif
