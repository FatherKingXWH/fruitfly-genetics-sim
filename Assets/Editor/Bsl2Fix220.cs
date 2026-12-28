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

// 客户批准：不锈钢只改两个对象 / BSC 共面几何错开 1.5mm / 继续定位脏面板
// 220  Steel Matte (2 objects)  —— E35_OrbitalShaker + E30_PrecisionBalance 的 stainless 槽位换独占亚光副本
// 221  BSC Status Offset 1.5mm  —— E01/E02_BSC_Status_OK 沿法线外推，解除 0.05mm 共面
// 222  Find Dirty Panel         —— 按位置/尺寸扫描墙面小面板候选
// 223  Render Verify Shots
public static class Bsl2Fix220
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_fix220.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fix220_20261228";
    const string GEN = "Assets/Scene/Test/Generated";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static MeshRenderer FindMR(string n)
    {
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            if (r.name == n) return r;
        return null;
    }

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov, int w = 1600, int h = 900)
    {
        var go = new GameObject("__f220cam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 80f;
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
            Directory.CreateDirectory(OUT);
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex); rt.Release();
            L("  shot " + name);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    // ================= 220 两个对象的不锈钢改亚光 =================
    [MenuItem("Tools/Art/BSL2/220 Steel Matte (2 objects)")]
    static void SteelMatte()
    {
        sb.Length = 0;
        L("== 220 steel matte " + DateTime.Now.ToString("s"));
        try
        {
            string[] targets = { "E35_OrbitalShaker", "E30_PrecisionBalance" };
            foreach (var tn in targets)
            {
                var mr = FindMR(tn);
                if (mr == null) { L("  ERR " + tn + " not found"); continue; }
                var mats = mr.sharedMaterials;
                var replaced = (Material[])mats.Clone();
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    if (m.name.IndexOf("stainless", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    string path = GEN + "/M_SteelMatte_" + tn + ".mat";
                    var dup = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (dup == null)
                    {
                        dup = new Material(m);
                        AssetDatabase.CreateAsset(dup, path);
                        L("  created " + path);
                    }
                    else dup.CopyPropertiesFromMaterial(m);
                    // 拉丝亚光不锈钢：降低金属度与光滑度
                    if (dup.HasProperty("_Metallic")) dup.SetFloat("_Metallic", 0.35f);
                    if (dup.HasProperty("_Smoothness")) dup.SetFloat("_Smoothness", 0.32f);
                    if (dup.HasProperty("_Glossiness")) dup.SetFloat("_Glossiness", 0.32f);
                    EditorUtility.SetDirty(dup);
                    replaced[i] = dup;
                    L("  " + tn + " [" + i + "] " + m.name + " -> " + dup.name + " metal=0.35 smooth=0.32");
                }
                mr.sharedMaterials = replaced;
                EditorUtility.SetDirty(mr);
            }
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[220] done -> " + LOG);
    }

    // ================= 221 BSC Status_OK 几何错开 =================
    [MenuItem("Tools/Art/BSL2/221 BSC Status Offset 1.5mm")]
    static void BscOffset()
    {
        sb.Length = 0;
        L("== 221 BSC status offset " + DateTime.Now.ToString("s"));
        try
        {
            string[] names = { "E01_BSC_Status_OK", "E02_BSC_Status_OK" };
            foreach (var nm in names)
            {
                var mr = FindMR(nm);
                if (mr == null) { L("  ERR " + nm + " not found"); continue; }
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) { L("  ERR " + nm + " no mesh"); continue; }

                // 法线方向：取包围盒最薄轴（面板贴在墙上，最薄轴即法线）
                Vector3 sz = mr.bounds.size;
                Vector3 n;
                if (sz.x <= sz.y && sz.x <= sz.z) n = Vector3.right;
                else if (sz.y <= sz.x && sz.y <= sz.z) n = Vector3.up;
                else n = Vector3.forward;
                L("  " + nm + " size=" + sz.ToString("F4") + " thinAxisNormal=" + n.ToString("F1"));

                // 与对应 Controls 比较方向：Status_OK 应在 Controls 外侧（朝观察者）
                string ctrlName = nm.Replace("Status_OK", "Controls");
                var ctrl = FindMR(ctrlName);
                Vector3 dir = n;
                if (ctrl != null)
                {
                    Vector3 outward = mr.bounds.center - ctrl.bounds.center;
                    // 取该轴上的符号；差值过小则用房间外侧方向（BSC 正面朝 +Z）
                    float d = Vector3.Dot(outward, n);
                    float sgn = Mathf.Abs(d) < 1e-5f ? (n == Vector3.forward ? 1f : 1f) : Mathf.Sign(d);
                    dir = n * sgn;
                    L("  " + nm + " outward=" + outward.ToString("F4") + " axisDelta=" + d.ToString("F5") + " pushDir=" + dir.ToString("F1"));
                }
                else L("  " + nm + " (no " + ctrlName + ") pushDir=" + dir.ToString("F1"));

                Vector3 before = mr.transform.position;
                mr.transform.position = before + dir * 0.0015f;
                EditorUtility.SetDirty(mr);
                L("  " + nm + " pos " + before.ToString("F4") + " -> " + mr.transform.position.ToString("F4") + " (1.5mm)");
            }
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[221] done -> " + LOG);
    }

    // ================= 222 定位脏面板 =================
    [MenuItem("Tools/Art/BSL2/222 Find Dirty Panel")]
    static void FindPanel()
    {
        sb.Length = 0;
        L("== 222 find dirty panel " + DateTime.Now.ToString("s"));
        try
        {
            var rows = new List<string>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                float minDim = Mathf.Min(b.size.x, Mathf.Min(b.size.y, b.size.z));
                // 墙面高度、扁平小面板
                if (b.center.y < 0.85f || b.center.y > 1.85f) continue;
                if (maxDim > 0.75f || maxDim < 0.08f) continue;
                if (minDim > 0.12f) continue;
                string mats = "";
                foreach (var m in r.sharedMaterials) mats += (m == null ? "null" : m.name) + "|";
                rows.Add("  " + r.name + " center=" + b.center.ToString("F2") + " size=" + b.size.ToString("F3")
                    + " tris=" + (r.GetComponent<MeshFilter>() != null && r.GetComponent<MeshFilter>().sharedMesh != null ? r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3 : 0)
                    + " lmIdx=" + r.lightmapIndex + " mats=" + mats);
            }
            rows.Sort();
            L("[CANDIDATES] " + rows.Count);
            foreach (var s in rows) L(s);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[222] done -> " + LOG);
    }


    // ================= 224 悬浮面板特写 =================
    [MenuItem("Tools/Art/BSL2/224 Floating Panel Closeup")]
    static void PanelCloseup()
    {
        sb.Length = 0;
        L("== 224 floating panel closeup " + DateTime.Now.ToString("s"));
        try
        {
            Shot("panel_front", new Vector3(1.2f, 1.45f, 0.6f), new Vector3(3.05f, 1.40f, 0.6f), 55f);
            Shot("panel_wide", new Vector3(0.2f, 1.7f, 0.6f), new Vector3(3.05f, 1.3f, 0.6f), 70f);
            Shot("panel_oblique", new Vector3(1.6f, 1.9f, -1.8f), new Vector3(3.05f, 1.35f, 0.8f), 55f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[224] done -> " + LOG);
    }

    // ================= 223 渲染验证 =================
    [MenuItem("Tools/Art/BSL2/223 Render Verify Shots")]
    static void RenderVerify()
    {
        sb.Length = 0;
        L("== 223 render verify " + DateTime.Now.ToString("s"));
        try
        {
            var sh = FindMR("E35_OrbitalShaker");
            if (sh != null) { Vector3 c = sh.bounds.center; Shot("shaker", c + new Vector3(0.15f, 0.45f, 0.75f), c, 45f); }
            var bl = FindMR("E30_PrecisionBalance");
            if (bl != null) { Vector3 c = bl.bounds.center; Shot("balance", c + new Vector3(0.10f, 0.38f, 0.45f), c, 40f); }
            var bsc = FindMR("E02_BSC_Body");
            if (bsc != null) { Vector3 c = bsc.bounds.center; Shot("bsc_front", c + new Vector3(0.1f, -0.45f, 1.45f), c + new Vector3(0f, -0.45f, 0f), 50f); }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[223] done -> " + LOG);
    }
}
