using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 100：URP Asset 开启反射探针盒体投影 + 探针混合
// 101：玻璃器皿材质统一到 BSL2/Glass
// 102：渲染验证图（玻璃器皿 / 显微镜物镜转盘特写）
public static class Bsl2Fix100
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_fix100.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fix100_20261227";
    const string MAT_WARE = "Assets/Scene/Test/Generated/M_Bsl2Glassware.mat";
    const string SCENE = "Assets/Scene/Test/Lab_BSL2.unity";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } Debug.Log("[Bsl2Fix100] done"); }

    [MenuItem("Tools/Art/BSL2/100 URP Reflection Probe Box Projection + Blending")]
    public static void UrpProbe()
    {
        sb.Length = 0;
        try
        {
            L("== Fix100 URP probe " + DateTime.Now.ToString("s"));
            var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (rp == null) { L("FATAL no URP asset"); Flush(); return; }
            L("asset=" + rp.name + " path=" + AssetDatabase.GetAssetPath(rp));
            var so = new SerializedObject(rp);
            foreach (var n in new[] { "m_ReflectionProbeBlending", "m_ReflectionProbeBoxProjection" })
            {
                var p = so.FindProperty(n);
                if (p == null) { L("  " + n + " NOT FOUND"); continue; }
                bool before = p.boolValue;
                p.boolValue = true;
                L("  " + n + ": " + before + " -> " + p.boolValue);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rp);
            AssetDatabase.SaveAssets();
            L("saved");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/101 Glassware Materials -> BSL2/Glass")]
    public static void Glassware()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("== Fix101 glassware " + DateTime.Now.ToString("s") + " scene=" + scene.path);
            if (scene.path != SCENE) { L("FATAL 不是 Lab_BSL2"); Flush(); return; }
            var sh = Shader.Find("BSL2/Glass");
            if (sh == null) { L("FATAL 找不到 BSL2/Glass"); Flush(); return; }

            Directory.CreateDirectory("Assets/Scene/Test/Generated");
            Material ware = AssetDatabase.LoadAssetAtPath<Material>(MAT_WARE);
            if (ware == null) { ware = new Material(sh); AssetDatabase.CreateAsset(ware, MAT_WARE); }
            ware.shader = sh;
            ware.SetColor("_Tint", new Color(0.80f, 0.90f, 0.94f, 0.10f));
            ware.SetFloat("_TintBrightness", 1.0f);
            ware.SetFloat("_EdgeOpacity", 0.25f);      // 器皿要有轮廓，边缘不透明度给高一点
            ware.SetFloat("_ReflectionStrength", 1.0f);
            ware.SetFloat("_F0", 0.05f);
            ware.SetFloat("_FresnelPower", 4.0f);
            ware.SetFloat("_Smoothness", 0.92f);
            ware.SetFloat("_Cull", 2f);
            ware.SetFloat("_ZWrite", 0f);
            ware.renderQueue = 3000;
            ware.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            ware.enableInstancing = true;
            EditorUtility.SetDirty(ware);

            var names = new HashSet<string> { "flask_glass_v2_Baked", "slide_glass_v2_Baked", "borosilicate_glass_v2_Baked", "lid_clear_v2_Baked" };
            int n = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && names.Contains(mats[i].name))
                    {
                        L("  " + r.name + " slot[" + i + "] " + mats[i].name + " -> M_Bsl2Glassware");
                        mats[i] = ware; changed = true; n++;
                    }
                }
                if (changed) { r.sharedMaterials = mats; EditorUtility.SetDirty(r); }
            }
            L("replaced slots=" + n);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            L("scene saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov = 45f, int w = 1920, int h = 1080)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("__f100cam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 60f;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);
            var src = Camera.main;
            if (src != null)
            {
                var sd = src.GetComponent<UniversalAdditionalCameraData>();
                var dd = go.AddComponent<UniversalAdditionalCameraData>();
                if (sd != null)
                {
                    dd.renderPostProcessing = sd.renderPostProcessing;
                    dd.renderShadows = sd.renderShadows;
                    dd.antialiasing = sd.antialiasing;
                    dd.antialiasingQuality = sd.antialiasingQuality;
                }
            }
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex); rt.Release();
            L("  shot " + name);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    static MeshRenderer Find(string n)
    {
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            if (r.name == n) return r;
        return null;
    }

    [MenuItem("Tools/Art/BSL2/102 Render Verify Shots (glassware + microscope)")]
    public static void Shots()
    {
        sb.Length = 0;
        try
        {
            L("== Fix102 shots " + DateTime.Now.ToString("s"));
            var cam = Camera.main;
            Vector3 roomC = new Vector3(0, 1.4f, 0);

            // 显微镜物镜转盘特写（E36_Microscope）
            var mic = Find("E36_Microscope");
            if (mic != null)
            {
                Vector3 t = new Vector3(-5.790f, 1.128f, -1.244f);
                Vector3 dir = (t - roomC); dir.y = 0; dir = dir.normalized;
                Vector3 p = t - dir * 0.55f + Vector3.up * 0.12f;
                Shot("micro_turret", p, t, 40f);
                Shot("micro_whole", t - dir * 1.3f + Vector3.up * 0.25f, t + Vector3.up * 0.05f, 45f);
            }
            else L("E36_Microscope NOT FOUND");

            // 倒置显微镜
            var mic2 = Find("E13_Microscope");
            if (mic2 != null)
            {
                Vector3 t = mic2.bounds.center;
                Vector3 dir = (t - roomC); dir.y = 0; dir = dir.normalized;
                Shot("micro2", t - dir * 1.1f + Vector3.up * 0.3f, t, 45f);
            }

            // 玻璃器皿：培养基瓶 / 摇床烧瓶 / 载玻片
            foreach (var pair in new[]{
                new[]{ "E51_MediaBottle_Glass", "ware_bottle" },
                new[]{ "E35_FlasksAndClamps_Glass", "ware_flasks" },
                new[]{ "E38_Slides_Drying_Glass", "ware_slides" },
                new[]{ "E43_Tube_A3_Glass", "ware_tube" } })
            {
                var r = Find(pair[0]);
                if (r == null) { L(pair[0] + " NOT FOUND"); continue; }
                Vector3 t = r.bounds.center;
                Vector3 dir = (t - roomC); dir.y = 0; dir = dir.normalized;
                Shot(pair[1], t - dir * 0.45f + Vector3.up * 0.15f, t, 40f);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }
    // 103：显微镜物镜转换器 / 物镜金属材质修正（当前是"镜面镀铬球"观感，不像金属件）
    [MenuItem("Tools/Art/BSL2/103 Fix Microscope Turret and Objective Metal")]
    public static void TurretMetal()
    {
        sb.Length = 0;
        try
        {
            L("== Fix103 turret metal " + DateTime.Now.ToString("s"));
            var targets = new Dictionary<string, float[]>
            {
                // 名称 -> { metallic, smoothness, r, g, b }
                { "stainless_steel__E_East_Baked", new float[] { 1.0f, 0.42f, 0.56f, 0.58f, 0.60f } },
                { "objective_metal__E_North_Baked", new float[] { 1.0f, 0.45f, 0.56f, 0.58f, 0.60f } },
            };
            var done = new HashSet<string>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !targets.ContainsKey(m.name) || !done.Add(m.name)) continue;
                    var v = targets[m.name];
                    L("  " + m.name + " (used by " + r.name + ") shader=" + m.shader.name);
                    L("    before: base=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F3") : "-")
                        + " metallic=" + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F2") : "-")
                        + " smooth=" + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F2") : "-"));
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(v[2], v[3], v[4], 1f));
                    if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(v[2], v[3], v[4], 1f));
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", v[0]);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", v[1]);
                    if (m.HasProperty("_SmoothnessVar")) m.SetFloat("_SmoothnessVar", 0f);
                    if (m.HasProperty("_NormalScale")) m.SetFloat("_NormalScale", 0f);
                    if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
                    if (m.HasProperty("_NormalMap")) m.SetTexture("_NormalMap", null);
                    if (m.HasProperty("_SmoothnessMap")) m.SetTexture("_SmoothnessMap", null);
                    // URP Lit 走金属工作流（避免 specular 工作流下 F0 固定 0.2 的塑料感）
                    if (m.HasProperty("_WorkflowMode")) m.SetFloat("_WorkflowMode", 0f);
                    m.DisableKeyword("_SPECULAR_SETUP");
                    EditorUtility.SetDirty(m);
                    L("    after : base=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F3") : "-")
                        + " metallic=" + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F2") : "-")
                        + " smooth=" + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F2") : "-"));
                }
            }
            L("materials patched=" + done.Count);
            AssetDatabase.SaveAssets();
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }
    // 104：还原共享不锈钢材质 + 给显微镜物镜转盘单独建材质（避免影响圆凳等同材质物体）
    [MenuItem("Tools/Art/BSL2/104 Turret Dedicated Material (revert shared stainless)")]
    public static void TurretDedicated()
    {
        sb.Length = 0;
        try
        {
            L("== Fix104 turret dedicated " + DateTime.Now.ToString("s"));
            const string SHARED = "stainless_steel__E_East_Baked";
            const string MAT_TURRET = "Assets/Scene/Test/Generated/M_MicroscopeTurret.mat";

            // 1) 列出使用者 + 还原共享材质
            Material shared = null;
            var users = new List<string>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name == SHARED)
                    {
                        users.Add(r.name + " slot[" + i + "]");
                        if (shared == null) shared = mats[i];
                    }
            }
            L("users of " + SHARED + " = " + users.Count);
            foreach (var u in users) L("   " + u);
            if (shared == null) { L("FATAL 找不到共享材质"); Flush(); return; }

            shared.SetColor("_BaseColor", new Color(0.84f, 0.86f, 0.88f, 1f));
            shared.SetFloat("_Metallic", 0.78f);
            shared.SetFloat("_Smoothness", 0.62f);
            EditorUtility.SetDirty(shared);
            L("reverted shared: base=(0.84,0.86,0.88) metallic=0.78 smooth=0.62");

            // 2) 专用材质（复制共享材质的着色器与设置，再改金属参数）
            Directory.CreateDirectory("Assets/Scene/Test/Generated");
            Material turret = AssetDatabase.LoadAssetAtPath<Material>(MAT_TURRET);
            if (turret == null)
            {
                turret = new Material(shared);
                turret.name = "M_MicroscopeTurret";
                AssetDatabase.CreateAsset(turret, MAT_TURRET);
            }
            turret.shader = shared.shader;
            turret.SetColor("_BaseColor", new Color(0.56f, 0.58f, 0.60f, 1f));
            turret.SetFloat("_Metallic", 1.0f);
            turret.SetFloat("_Smoothness", 0.42f);
            if (turret.HasProperty("_SmoothnessVar")) turret.SetFloat("_SmoothnessVar", 0f);
            if (turret.HasProperty("_NormalScale")) turret.SetFloat("_NormalScale", 0f);
            if (turret.HasProperty("_BaseMap")) turret.SetTexture("_BaseMap", null);
            if (turret.HasProperty("_NormalMap")) turret.SetTexture("_NormalMap", null);
            if (turret.HasProperty("_SmoothnessMap")) turret.SetTexture("_SmoothnessMap", null);
            EditorUtility.SetDirty(turret);
            L("turret material: " + MAT_TURRET + " base=(0.56,0.58,0.60) metallic=1.0 smooth=0.42");

            // 3) 只赋给 E36_Microscope 的对应槽位
            int assigned = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (r.name != "E36_Microscope") continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name == SHARED) { mats[i] = turret; assigned++; L("  assigned E36_Microscope slot[" + i + "]"); }
                r.sharedMaterials = mats;
                EditorUtility.SetDirty(r);
            }
            L("assigned=" + assigned);

            AssetDatabase.SaveAssets();
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("scene saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }
}
