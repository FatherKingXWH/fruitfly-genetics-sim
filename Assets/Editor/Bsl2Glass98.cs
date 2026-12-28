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

// 98：专用玻璃着色器 BSL2/Glass 的 A/B 渲染（临时材质，不保存场景）
// 99：把 BSL2/Glass 正式写入场景（材质资产化 + 保存场景），参数读 Temp/glass_tune.json
public static class Bsl2Glass98
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_glass98.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/glass98_20261227";
    const string SHADER = "BSL2/Glass";
    const string MAT_MAIN = "Assets/Scene/Test/Generated/M_Bsl2Glass.mat";
    const string MAT_WIN = "Assets/Scene/Test/Generated/M_Bsl2WindowGlass.mat";
    const string SCENE = "Assets/Scene/Test/Lab_BSL2.unity";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } Debug.Log("[Bsl2Glass98] done"); }

    [Serializable]
    public class Tune
    {
        public float[] tint = { 0.72f, 0.84f, 0.90f };
        public float alpha = 0.06f;
        public float windowAlpha = 0.03f;      // 大窗 4 层叠加补偿
        public float tintBrightness = 1.0f;
        public float edgeOpacity = 0.12f;
        public float reflectionStrength = 1.0f;
        public float f0 = 0.04f;
        public float fresnelPower = 5.0f;
        public float smoothness = 0.92f;
        public int cull = 2;                   // 2 = Back
        public int windowCull = 2;
    }

    static Tune ReadTune()
    {
        string p = System.IO.Path.Combine(Application.dataPath, "../Temp/glass_tune.json");
        if (File.Exists(p))
        {
            try { return JsonUtility.FromJson<Tune>(File.ReadAllText(p)); }
            catch (Exception e) { Debug.LogWarning("[Bsl2Glass98] json parse fail " + e.Message); }
        }
        return new Tune();
    }

    static Material MakeMat(Shader sh, float alpha, float strength, float f0, float fresPow, float smooth, float edge, int cull, float tintBright, Color tintRGB)
    {
        var m = new Material(sh);
        m.SetColor("_Tint", new Color(tintRGB.r, tintRGB.g, tintRGB.b, alpha));
        m.SetFloat("_TintBrightness", tintBright);
        m.SetFloat("_EdgeOpacity", edge);
        m.SetFloat("_ReflectionStrength", strength);
        m.SetFloat("_F0", f0);
        m.SetFloat("_FresnelPower", fresPow);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Cull", cull);
        m.SetFloat("_ZWrite", 0f);
        m.renderQueue = 3000;
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.enableInstancing = true;
        return m;
    }

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov = 55f, int w = 1920, int h = 1080)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("__g98cam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 80f;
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

    // 收集玻璃槽位
    static List<KeyValuePair<MeshRenderer, int>> CollectSlots()
    {
        var slots = new List<KeyValuePair<MeshRenderer, int>>();
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string n = mats[i].name;
                if (n == "glass_clear_v2_Baked" || n == "M_WindowGlass" || n == "M_Bsl2Glass" || n == "M_Bsl2WindowGlass")
                    slots.Add(new KeyValuePair<MeshRenderer, int>(r, i));
            }
        }
        return slots;
    }

    static bool IsWindow(MeshRenderer r) { return r.name == "Shell_Window_Glass_Clean"; }

    [MenuItem("Tools/Art/BSL2/98 Glass Custom Shader A/B")]
    public static void RunAB()
    {
        sb.Length = 0;
        try
        {
            L("== Glass98 AB " + DateTime.Now.ToString("s") + " scene=" + SceneManager.GetActiveScene().path);
            var sh = Shader.Find(SHADER);
            if (sh == null) { L("FATAL 找不到着色器 " + SHADER + "（编译失败？）"); Flush(); return; }
            L("shader ok: " + sh.name);

            var slots = CollectSlots();
            L("slots=" + slots.Count);
            var saved = new List<KeyValuePair<MeshRenderer, Material[]>>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                saved.Add(new KeyValuePair<MeshRenderer, Material[]>(r, r.sharedMaterials));

            var sash = Find("E01_BSC_Sash_Glass");
            var win = Find("Shell_Window_Glass_Clean");
            var walls = Find("Shell_Walls");
            Vector3 sashPos = Vector3.zero, sashC = Vector3.zero, winPos = Vector3.zero, winC = Vector3.zero;
            bool hasSash = false, hasWin = false;
            if (sash != null)
            {
                var b = sash.bounds; sashC = b.center; var sz = b.size;
                Vector3 n = Mathf.Abs(sz.x) < Mathf.Abs(sz.y) ? (Mathf.Abs(sz.x) < Mathf.Abs(sz.z) ? Vector3.right : Vector3.forward)
                                                              : (Mathf.Abs(sz.y) < Mathf.Abs(sz.z) ? Vector3.up : Vector3.forward);
                Vector3 roomC = walls != null ? walls.bounds.center : sashC;
                if (Vector3.Dot(n, roomC - sashC) < 0) n = -n;
                n.y = 0; n = n.normalized;
                sashPos = sashC + n * 2.6f + Vector3.up * 0.15f; hasSash = true;
            }
            if (win != null)
            {
                var b = win.bounds; winC = b.center; var sz = b.size;
                Vector3 n = Mathf.Abs(sz.x) < Mathf.Abs(sz.y) ? (Mathf.Abs(sz.x) < Mathf.Abs(sz.z) ? Vector3.right : Vector3.forward)
                                                              : (Mathf.Abs(sz.y) < Mathf.Abs(sz.z) ? Vector3.up : Vector3.forward);
                Vector3 roomC = walls != null ? walls.bounds.center : winC;
                if (Vector3.Dot(n, roomC - winC) < 0) n = -n;
                n.y = 0; n = n.normalized;
                winPos = winC + n * 3.2f + Vector3.up * (-0.1f); hasWin = true;
            }

            var temps = new List<Material>();
            bool prevAsync = EditorSettings.asyncShaderCompilation;
            EditorSettings.asyncShaderCompilation = false;
            try
            {
                Action<Material, Material> apply = (main, winM) =>
                {
                    int n = 0;
                    foreach (var kv in slots)
                    {
                        var mats = kv.Key.sharedMaterials;
                        if (kv.Value >= mats.Length) continue;
                        mats[kv.Value] = IsWindow(kv.Key) ? winM : main;
                        kv.Key.sharedMaterials = mats; n++;
                    }
                    L("    applied " + n + " slots (main a=" + main.GetColor("_Tint").a.ToString("F3")
                      + " strength=" + main.GetFloat("_ReflectionStrength").ToString("F2")
                      + " f0=" + main.GetFloat("_F0").ToString("F3")
                      + " cull=" + main.GetFloat("_Cull").ToString("F0") + ")");
                };
                Action<string> shoot = (tag) =>
                {
                    if (hasSash) Shot(tag + "_bsc", sashPos, sashC);
                    if (hasWin) Shot(tag + "_win", winPos, winC);
                };

                var tintRGB = new Color(0.72f, 0.84f, 0.90f);

                // C1 默认
                var c1 = MakeMat(sh, 0.06f, 1.0f, 0.04f, 5f, 0.92f, 0.12f, 2, 1f, tintRGB); temps.Add(c1);
                var c1w = MakeMat(sh, 0.03f, 1.0f, 0.04f, 5f, 0.92f, 0.06f, 2, 1f, tintRGB); temps.Add(c1w);
                apply(c1, c1w); L("C1 default a0.06 s1.0 f0.04 cullBack"); shoot("C1_default");

                // C2 弱反光
                var c2 = MakeMat(sh, 0.06f, 0.5f, 0.04f, 5f, 0.92f, 0.12f, 2, 1f, tintRGB); temps.Add(c2);
                var c2w = MakeMat(sh, 0.03f, 0.5f, 0.04f, 5f, 0.92f, 0.06f, 2, 1f, tintRGB); temps.Add(c2w);
                apply(c2, c2w); L("C2 strength0.5"); shoot("C2_s05");

                // C3 强反光
                var c3 = MakeMat(sh, 0.06f, 1.6f, 0.04f, 5f, 0.92f, 0.12f, 2, 1f, tintRGB); temps.Add(c3);
                var c3w = MakeMat(sh, 0.03f, 1.6f, 0.04f, 5f, 0.92f, 0.06f, 2, 1f, tintRGB); temps.Add(c3w);
                apply(c3, c3w); L("C3 strength1.6"); shoot("C3_s16");

                // C4 F0 0.10
                var c4 = MakeMat(sh, 0.06f, 1.0f, 0.10f, 5f, 0.92f, 0.12f, 2, 1f, tintRGB); temps.Add(c4);
                var c4w = MakeMat(sh, 0.03f, 1.0f, 0.10f, 5f, 0.92f, 0.06f, 2, 1f, tintRGB); temps.Add(c4w);
                apply(c4, c4w); L("C4 f0=0.10"); shoot("C4_f010");

                // C5 双面渲染（验证法线翻转后不会白板）
                var c5 = MakeMat(sh, 0.06f, 1.0f, 0.04f, 5f, 0.92f, 0.12f, 0, 1f, tintRGB); temps.Add(c5);
                var c5w = MakeMat(sh, 0.03f, 1.0f, 0.04f, 5f, 0.92f, 0.06f, 0, 1f, tintRGB); temps.Add(c5w);
                apply(c5, c5w); L("C5 cullOff(both)"); shoot("C5_cullOff");

                // C6 更通透 alpha0.03
                var c6 = MakeMat(sh, 0.03f, 1.0f, 0.04f, 5f, 0.92f, 0.12f, 2, 1f, tintRGB); temps.Add(c6);
                var c6w = MakeMat(sh, 0.015f, 1.0f, 0.04f, 5f, 0.92f, 0.06f, 2, 1f, tintRGB); temps.Add(c6w);
                apply(c6, c6w); L("C6 alpha0.03"); shoot("C6_a003");
            }
            finally
            {
                foreach (var kv in saved) kv.Key.sharedMaterials = kv.Value;
                foreach (var t in temps) UnityEngine.Object.DestroyImmediate(t);
                EditorSettings.asyncShaderCompilation = prevAsync;
                L("restored (scene NOT saved)");
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/99 Apply Custom Glass (BSL2/Glass) + Save")]
    public static void Apply()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("== Glass98 Apply " + DateTime.Now.ToString("s") + " scene=" + scene.path);
            if (scene.path != SCENE) { L("FATAL 不是 Lab_BSL2"); Flush(); return; }
            var sh = Shader.Find(SHADER);
            if (sh == null) { L("FATAL 找不到着色器 " + SHADER); Flush(); return; }

            var t = ReadTune();
            L("tune: tint=" + string.Join(",", t.tint) + " alpha=" + t.alpha + " winAlpha=" + t.windowAlpha
                + " strength=" + t.reflectionStrength + " f0=" + t.f0 + " fresPow=" + t.fresnelPower
                + " smooth=" + t.smoothness + " edge=" + t.edgeOpacity + " cull=" + t.cull + " winCull=" + t.windowCull);

            Directory.CreateDirectory("Assets/Scene/Test/Generated");
            var tintRGB = new Color(t.tint[0], t.tint[1], t.tint[2]);

            Material main = AssetDatabase.LoadAssetAtPath<Material>(MAT_MAIN);
            if (main == null) { main = new Material(sh); AssetDatabase.CreateAsset(main, MAT_MAIN); }
            main.shader = sh;
            Configure(main, tintRGB, t.alpha, t.reflectionStrength, t.f0, t.fresnelPower, t.smoothness, t.edgeOpacity, t.cull, t.tintBrightness);
            EditorUtility.SetDirty(main);

            Material winM = AssetDatabase.LoadAssetAtPath<Material>(MAT_WIN);
            if (winM == null) { winM = new Material(sh); AssetDatabase.CreateAsset(winM, MAT_WIN); }
            winM.shader = sh;
            Configure(winM, tintRGB, t.windowAlpha, t.reflectionStrength, t.f0, t.fresnelPower, t.smoothness, t.edgeOpacity * 0.5f, t.windowCull, t.tintBrightness);
            EditorUtility.SetDirty(winM);

            var slots = CollectSlots();
            int nMain = 0, nWin = 0;
            foreach (var kv in slots)
            {
                var mats = kv.Key.sharedMaterials;
                if (kv.Value >= mats.Length) continue;
                if (IsWindow(kv.Key)) { mats[kv.Value] = winM; nWin++; }
                else { mats[kv.Value] = main; nMain++; }
                kv.Key.sharedMaterials = mats;
                EditorUtility.SetDirty(kv.Key);
            }
            L("assigned main=" + nMain + " window=" + nWin);
            foreach (var kv in slots) L("  " + kv.Key.name + " slot[" + kv.Value + "]");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            L("scene saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    static void Configure(Material m, Color tintRGB, float alpha, float strength, float f0, float fresPow, float smooth, float edge, int cull, float tintBright)
    {
        m.SetColor("_Tint", new Color(tintRGB.r, tintRGB.g, tintRGB.b, alpha));
        m.SetFloat("_TintBrightness", tintBright);
        m.SetFloat("_EdgeOpacity", edge);
        m.SetFloat("_ReflectionStrength", strength);
        m.SetFloat("_F0", f0);
        m.SetFloat("_FresnelPower", fresPow);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Cull", cull);
        m.SetFloat("_ZWrite", 0f);
        m.renderQueue = 3000;
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.enableInstancing = true;
    }
}
