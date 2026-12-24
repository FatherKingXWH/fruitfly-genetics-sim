#if UNITY_EDITOR
// 一键生成两个实验室漫游测试场景（BSL-2 / DS3 教学实验室），各带 FPSController。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LabSceneBuilder
{
    const string DIR = "Assets/Scene/Test";
    const string FPS = "Assets/ScriptLibrary/FirstPersonCharacter_/Prefabs/FPSController.prefab";
    const string BSL2 = DIR + "/Models/BSL2_Lab_100m2.fbx";
    const string DS3 = DIR + "/Models/DS3_Lab_Room_Closed.fbx";

    [MenuItem("Tools/LabSceneBuilder/1 Import Models")]
    public static void ImportModels()
    {
        ImportOne(BSL2, true);
        ImportOne(DS3, false);
        AssetDatabase.SaveAssets();
        Debug.Log("[LabSceneBuilder] ImportModels DONE");
    }

    static void ImportOne(string path, bool anim)
    {
        if (!File.Exists(path)) { Debug.LogError("[LabSceneBuilder] missing " + path); return; }
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp != null)
        {
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            imp.importAnimation = anim;
            if (anim) imp.animationType = ModelImporterAnimationType.Generic;
            imp.globalScale = 1f;
            imp.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var obj = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (obj != null)
        {
            foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap") != null)
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", Color.white);
                        EditorUtility.SetDirty(m);
                    }
                }
            }
        }
        Debug.Log("[LabSceneBuilder] imported " + path);
    }

    [MenuItem("Tools/LabSceneBuilder/2 Build Lab_BSL2")]
    public static void BuildBSL2()
    {
        // FBX 为 Z-up，绕 X -90° 立起后地板在 y=0，平面约 14(x)×10.6(z)m
        Build("Lab_BSL2", BSL2, new Vector3(0f, 0.75f, -3.0f), new Vector3(0f, 0f, 0f), true);
    }

    [MenuItem("Tools/LabSceneBuilder/3 Build Lab_DS3")]
    public static void BuildDS3()
    {
        // 立起后地板在 y=0，平面约 18(x)×12(z)m
        Build("Lab_DS3", DS3, new Vector3(1f, 0.75f, -1.5f), new Vector3(0f, 0f, 0f), false, 0f);
    }

    [MenuItem("Tools/LabSceneBuilder/4 Open Lab_BSL2")]
    public static void OpenBSL2() { EditorSceneManager.OpenScene(DIR + "/Lab_BSL2.unity"); }

    [MenuItem("Tools/LabSceneBuilder/5 Open Lab_DS3")]
    public static void OpenDS3() { EditorSceneManager.OpenScene(DIR + "/Lab_DS3.unity"); }

    [MenuItem("Tools/LabSceneBuilder/6 Diagnose BSL2 Materials")]
    public static void DiagnoseMaterials()
    {
        var obj = AssetDatabase.LoadAssetAtPath<GameObject>(BSL2);
        if (obj == null) { Debug.LogError("[LabSceneBuilder] no BSL2 asset"); return; }
        var seen = new System.Collections.Generic.HashSet<string>();
        foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || !seen.Add(m.name)) continue;
                var mainTex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                var emiTex = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
                var emiCol = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
                var col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                Debug.Log("[LabSceneBuilder] MAT " + m.name + " shader=" + (m.shader == null ? "null" : m.shader.name) +
                          " main=" + (mainTex == null ? "null" : mainTex.name) +
                          " emiMap=" + (emiTex == null ? "null" : emiTex.name) +
                          " emiCol=" + emiCol + " col=" + col);
            }
        }
    }

    [MenuItem("Tools/LabSceneBuilder/7 Fix BSL2 Baked Lighting")]
    public static void FixBSL2Lighting()
    {
        // 按材质名后缀（如 rack_blue__E_Rooms -> LM_E_Rooms）绑定对应烘焙光照贴图到 Emission
        var obj = AssetDatabase.LoadAssetAtPath<GameObject>(BSL2);
        if (obj == null) { Debug.LogError("[LabSceneBuilder] no BSL2 asset"); return; }
        AssetDatabase.Refresh();
        string texDir = DIR + "/Models/BSL2_Textures/";
        int bound = 0, missing = 0;
        foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue;
                int idx = m.name.IndexOf("__", StringComparison.Ordinal);
                string texName = idx >= 0 ? "LM_" + m.name.Substring(idx + 2) : null;
                Texture2D tex = null;
                if (!string.IsNullOrEmpty(texName))
                    tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + texName + ".png");
                if (tex != null)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetTexture("_EmissionMap", tex);
                    m.SetColor("_EmissionColor", new Color(0.9f, 0.9f, 0.9f, 1f));
                    if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(0.8f, 0.8f, 0.8f, 1f));
                    EditorUtility.SetDirty(m);
                    bound++;
                }
                else
                {
                    // 动态件/屏幕等无烘焙图：恢复中性深色，避免白光过曝
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(0.05f, 0.05f, 0.05f, 1f));
                    if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(0.5f, 0.5f, 0.5f, 1f));
                    EditorUtility.SetDirty(m);
                    missing++;
                }
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[LabSceneBuilder] FixBSL2Lighting bound=" + bound + " neutral=" + missing);
    }

    /// <summary>URP 生效时，把 Build 内新建的 Standard 材质副本转成 URP/Lit 并保住发射贴图。</summary>
    static void UpgradeToUrpIfNeeded(Material fm)
    {
        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null) return;
        if (fm == null || fm.shader == null) return;
        if (fm.shader.name.StartsWith("Universal Render Pipeline")) return;
        if (fm.shader.name != "Standard" && fm.shader.name != "Standard (Specular setup)") return;
        var emiTex = fm.HasProperty("_EmissionMap") ? fm.GetTexture("_EmissionMap") : null;
        var emiCol = fm.HasProperty("_EmissionColor") ? fm.GetColor("_EmissionColor") : Color.black;
        var up = new UnityEditor.Rendering.Universal.StandardUpgrader("Standard");
        UnityEditor.Rendering.MaterialUpgrader.Upgrade(fm, up, UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags.None);
        if (emiTex != null)
        {
            fm.SetTexture("_EmissionMap", emiTex);
            fm.SetColor("_EmissionColor", emiCol);
            fm.EnableKeyword("_EMISSION");
        }
    }

    static void Build(string sceneName, string fbxPath, Vector3 spawn, Vector3 rotEuler, bool baked, float modelRotX = -90f)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (asset == null) { Debug.LogError("[LabSceneBuilder] no model asset: " + fbxPath); return; }
        var fpsAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FPS);
        if (fpsAsset == null) { Debug.LogError("[LabSceneBuilder] no FPS prefab: " + FPS); return; }

        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 运行时守卫：隐藏 SKFramework 旧版启动 UI（MainView），并保证只有一个 AudioListener
        var guardGo = new GameObject("LabStartupGuard");
        guardGo.AddComponent<LabStartupGuard>();
        if (sceneName == "Lab_DS3") guardGo.AddComponent<InterlockDoorController>();

        var lightGo = new GameObject("Directional Light");
        var ld = lightGo.AddComponent<Light>();
        ld.type = LightType.Directional;
        ld.intensity = baked ? 0.0f : 0.45f;
        ld.color = new Color(1f, 0.98f, 0.94f);
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = baked ? new Color(0.02f, 0.02f, 0.025f) : new Color(0.32f, 0.34f, 0.37f);
        // 天空盒 B（CC0 柔和阴天）：NewScene 会清空 RenderSettings，重建场景时必须重新挂上
        var skyMat = AssetDatabase.LoadAssetAtPath<Material>(DIR + "/Skyboxes/Sky_B_Overcast.mat");
        if (skyMat != null) RenderSettings.skybox = skyMat;
        else Debug.LogWarning("[LabSceneBuilder] skybox material missing: " + DIR + "/Skyboxes/Sky_B_Overcast.mat");

        if (!baked)
        {
            // 封闭天花板后靠室内灯盘照明，避免室内发暗
            foreach (var p in new[] { new Vector3(-6f, 2.45f, 0f), new Vector3(-1f, 2.45f, 0f),
                                     new Vector3(4.5f, 2.45f, 0f), new Vector3(-4f, 2.45f, 4f) })
            {
                var lg = new GameObject("Lab Ceiling Light");
                var lp = lg.AddComponent<Light>();
                lp.type = LightType.Point;
                lp.intensity = 0.55f;
                lp.range = 12f;
                lp.color = new Color(1f, 0.99f, 0.96f);
                lg.transform.position = p;
            }
        }

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        inst.name = sceneName + "_Model";
        inst.transform.position = Vector3.zero;
        inst.transform.rotation = Quaternion.Euler(modelRotX, 0f, 0f);

        // 隐藏 Colliders 组（88 个碰撞盒）与 26 个状态变体节点：
        // 源 GLB 用 KHR_node_visibility 隐藏它们，经 Blender 重导 FBX 后该状态会丢失变成可见的深灰盒子
        var colGrp = inst.transform.Find("Colliders");
        if (colGrp != null)
        {
            colGrp.gameObject.SetActive(false);
            foreach (var cr in colGrp.GetComponentsInChildren<Renderer>(true)) cr.enabled = false;
            foreach (var cmc in colGrp.GetComponentsInChildren<MeshCollider>(true)) cmc.enabled = false;
        }
        var hiddenSet = new HashSet<string>(UrpScenePolish.HiddenVariantNames);
        foreach (var tr in inst.GetComponentsInChildren<Transform>(true))
            if (hiddenSet.Contains(tr.name)) tr.gameObject.SetActive(false);

        int colliders = 0, hidden = 0, boundMats = 0;
        var fixedMats = new System.Collections.Generic.Dictionary<string, Material>();
        string texDir = DIR + "/Models/BSL2_Textures/";
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>();
            bool isColliderMesh = r.name.IndexOf("collider", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  r.gameObject.name.StartsWith("#", StringComparison.Ordinal);
            if (isColliderMesh) { r.enabled = false; hidden++; }
            if (mf != null && mf.sharedMesh != null)
            {
                var mc = r.gameObject.GetComponent<MeshCollider>();
                if (mc == null) { mc = r.gameObject.AddComponent<MeshCollider>(); colliders++; }
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;
            }
            if (baked)
            {
                var src = r.sharedMaterials;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    var m = src[i];
                    if (m == null) { dst[i] = null; continue; }
                    Material fm;
                    if (!fixedMats.TryGetValue(m.name, out fm))
                    {
                        fm = new Material(m);
                        fm.name = m.name + "_Baked";
                        int idx = m.name.IndexOf("__", StringComparison.Ordinal);
                        string texName = idx >= 0 ? "LM_" + m.name.Substring(idx + 2) : null;
                        Texture2D tex = !string.IsNullOrEmpty(texName)
                            ? AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + texName + ".png") : null;
                        if (tex != null)
                        {
                            fm.EnableKeyword("_EMISSION");
                            fm.SetTexture("_EmissionMap", tex);
                            fm.SetColor("_EmissionColor", new Color(0.75f, 0.75f, 0.75f, 1f));
                            if (fm.HasProperty("_Color")) fm.SetColor("_Color", new Color(0.25f, 0.25f, 0.25f, 1f));
                            if (fm.HasProperty("_BaseColor")) fm.SetColor("_BaseColor", new Color(0.25f, 0.25f, 0.25f, 1f));
                            boundMats++;
                        }
                        else
                        {
                            if (fm.HasProperty("_EmissionColor")) fm.SetColor("_EmissionColor", new Color(0.05f, 0.05f, 0.05f, 1f));
                            if (fm.HasProperty("_Color")) fm.SetColor("_Color", new Color(0.5f, 0.5f, 0.5f, 1f));
                            if (fm.HasProperty("_BaseColor")) fm.SetColor("_BaseColor", new Color(0.5f, 0.5f, 0.5f, 1f));
                        }
                        UpgradeToUrpIfNeeded(fm);
                        fixedMats[m.name] = fm;
                    }
                    dst[i] = fm;
                }
                r.sharedMaterials = dst;
            }
        }

        // 输出模型包围盒，便于校准出生点
        var bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool first = true;
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.enabled) continue;
            if (first) { bounds = r.bounds; first = false; }
            else bounds.Encapsulate(r.bounds);
        }
        Debug.Log("[LabSceneBuilder] " + sceneName + " bounds center=" + bounds.center + " size=" + bounds.size +
                  " colliders=" + colliders + " hiddenColliderMesh=" + hidden + " bakedMats=" + boundMats);

        var fps = (GameObject)PrefabUtility.InstantiatePrefab(fpsAsset);
        fps.name = "FPSController";
        fps.transform.position = spawn;
        fps.transform.rotation = Quaternion.Euler(rotEuler);
        var cam = fps.GetComponentInChildren<Camera>();
        if (cam != null) cam.tag = "MainCamera";

        var outPath = DIR + "/" + sceneName + ".unity";
        EditorSceneManager.SaveScene(sc, outPath);
        Debug.Log("[LabSceneBuilder] saved " + outPath);
    }
}
#endif
