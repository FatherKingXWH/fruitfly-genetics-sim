using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 330 垃圾桶（WasteBin）诊断：为什么很黑
// 331 垃圾桶特写渲染（4 个桶 + A/B）
// 332 灯盘面光源尺寸/强度（从 Temp/bsl2_parea.txt 读 w,h,intensity）+ 重烘
// 333 垃圾桶修复（按 330 结论）
public static class Bsl2Diag330
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag330.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/diag330_20261228";
    const string BAKE_STATE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_lin_state.txt";
    const string BAKE_DONE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_lin_done.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static bool seenRunning = false;

    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }
    static string F(float v) { return v.ToString("F4", CultureInfo.InvariantCulture); }

    static List<MeshRenderer> FindBins()
    {
        var list = new List<MeshRenderer>();
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            if (r.name.EndsWith("_WasteBin", StringComparison.Ordinal)) list.Add(r);
        list.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
        return list;
    }

    // ================= 330 诊断 =================
    [MenuItem("Tools/Art/BSL2/330 Dump WasteBins")]
    static void Dump()
    {
        sb.Length = 0;
        L("== 330 dump wastebins " + DateTime.Now.ToString("s"));
        try
        {
            var bins = FindBins();
            L("  找到 " + bins.Count + " 个 WasteBin");
            foreach (var r in bins)
            {
                var mf = r.GetComponent<MeshFilter>();
                var mesh = mf != null ? mf.sharedMesh : null;
                L("------------------------------------------------------------");
                L("[OBJ] " + r.name + "  path=" + GetPath(r.transform));
                L("  active=" + r.gameObject.activeInHierarchy + " enabled=" + r.enabled
                    + " static=" + r.gameObject.isStatic + " tag=" + r.gameObject.tag + " layer=" + r.gameObject.layer);
                L("  bounds c=" + r.bounds.center.ToString("F3") + " s=" + r.bounds.size.ToString("F3"));
                L("  scaleInLightmap=" + r.scaleInLightmap.ToString("F3")
                    + " receiveGI=" + r.receiveGI + " lightProbeUsage=" + r.lightProbeUsage
                    + " probeAnchor=" + (r.probeAnchor == null ? "null" : r.probeAnchor.name));
                L("  lightmapIndex=" + r.lightmapIndex + " lightmapScaleOffset=" + r.lightmapScaleOffset.ToString("F5"));
                try { L("  lightmapTilingOffset=" + r.lightmapScaleOffset.ToString("F5")); } catch { }
                if (mesh == null) { L("  MESH null"); continue; }
                L("  mesh=" + mesh.name + " verts=" + mesh.vertexCount + " tris=" + (mesh.triangles.Length / 3)
                    + " sub=" + mesh.subMeshCount + " uv2ch=" + mesh.uv2.Length + " uvch=" + mesh.uv.Length);
                L("  meshAssetPath=" + AssetDatabase.GetAssetPath(mesh));
                if (mesh.uv2.Length == mesh.vertexCount && mesh.vertexCount > 0)
                {
                    var uv2 = mesh.uv2;
                    float umin = 1e9f, umax = -1e9f, vmin = 1e9f, vmax = -1e9f;
                    var used = new HashSet<long>();
                    for (int i = 0; i < uv2.Length; i++)
                    {
                        umin = Mathf.Min(umin, uv2[i].x); umax = Mathf.Max(umax, uv2[i].x);
                        vmin = Mathf.Min(vmin, uv2[i].y); vmax = Mathf.Max(vmax, uv2[i].y);
                        used.Add(((long)(uv2[i].x * 4096f) << 32) ^ (long)(uv2[i].y * 4096f));
                    }
                    L("  uv2 range u=[" + F(umin) + "," + F(umax) + "] v=[" + F(vmin) + "," + F(vmax) + "] 唯一纹素数=" + used.Count);
                    // 展开到光图坐标
                    var so = r.lightmapScaleOffset;
                    float lu0 = umin * so.x + so.z, lu1 = umax * so.x + so.z;
                    float lv0 = vmin * so.y + so.w, lv1 = vmax * so.y + so.w;
                    L("  光图坐标 u=[" + F(lu0) + "," + F(lu1) + "] v=[" + F(lv0) + "," + F(lv1) + "]");
                    L("  光图图集数=" + LightmapSettings.lightmaps.Length + " lightmapsMode=" + LightmapSettings.lightmapsMode);
                }
                else L("  ⚠ uv2 缺失或长度不符");

                // 法线朝向统计（是否有反了的面）
                var verts = mesh.vertices; var tris = mesh.triangles; var nrm = mesh.normals;
                if (nrm.Length == verts.Length)
                {
                    int outw = 0, inw = 0;
                    var c = mesh.bounds.center;
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        Vector3 a = verts[tris[t]], b = verts[tris[t + 1]], cc = verts[tris[t + 2]];
                        Vector3 fn = Vector3.Cross(b - a, cc - a);
                        if (fn.sqrMagnitude < 1e-12f) continue;
                        Vector3 cen = (a + b + cc) / 3f;
                        Vector3 avg = (nrm[tris[t]] + nrm[tris[t + 1]] + nrm[tris[t + 2]]);
                        float d = Vector3.Dot(fn.normalized, avg.normalized);
                        bool outward = Vector3.Dot(fn, cen - c) > 0;
                        if (d > 0) { if (outward) outw++; else inw++; }
                        else { if (outward) inw++; else outw++; }
                    }
                    L("  三角面法线：朝外=" + outw + " 朝内=" + inw + "（朝内多=法线/绕序反了）");
                }

                // 材质
                var mats = r.sharedMaterials;
                L("  材质数=" + mats.Length);
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) { L("    [" + i + "] null"); continue; }
                    string col = "", emi = "", metal = "", smooth = "";
                    if (m.HasProperty("_BaseColor")) col = m.GetColor("_BaseColor").ToString("F3");
                    if (m.HasProperty("_Color")) col += " _Color=" + m.GetColor("_Color").ToString("F3");
                    if (m.HasProperty("_EmissionColor")) emi = " emission=" + m.GetColor("_EmissionColor").ToString("F3")
                        + " keyword=" + m.IsKeywordEnabled("_EMISSION");
                    if (m.HasProperty("_Metallic")) metal = " metal=" + m.GetFloat("_Metallic").ToString("F2");
                    if (m.HasProperty("_Smoothness")) smooth = " smooth=" + m.GetFloat("_Smoothness").ToString("F2");
                    string tex = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null ? " baseMap=" + m.GetTexture("_BaseMap").name : "";
                    L("    [" + i + "] " + m.name + " shader=" + m.shader.name + col + emi + metal + smooth + tex
                        + "  path=" + AssetDatabase.GetAssetPath(m));
                }

                // 采样光图该区域亮度
                SampleLightmap(r, mesh);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[330] done -> " + LOG);
    }

    static void SampleLightmap(MeshRenderer r, Mesh mesh)
    {
        try
        {
            var lms = LightmapSettings.lightmaps;
            if (r.lightmapIndex < 0 || r.lightmapIndex >= lms.Length) { L("  光图采样：index 越界/无光图"); return; }
            var lm = lms[r.lightmapIndex];
            if (lm == null || lm.lightmapColor == null) { L("  光图采样：lightmapColor null"); return; }
            var tex = lm.lightmapColor;
            string p = AssetDatabase.GetAssetPath(tex);
            L("  光图纹理=" + tex.name + " " + tex.width + "x" + tex.height + " fmt=" + tex.format + " path=" + p);
            var so = r.lightmapScaleOffset;
            var uv2 = mesh.uv2;
            if (uv2.Length != mesh.vertexCount) return;
            // 用 ReadPixels 读回（需可读）
            var rt = new RenderTexture(tex.width, tex.height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            Graphics.Blit(tex, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t2 = new Texture2D(tex.width, tex.height, TextureFormat.RGBAFloat, false, true);
            t2.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
            t2.Apply();
            RenderTexture.active = prev;
            var px = t2.GetPixels();
            int step = Mathf.Max(1, uv2.Length / 400);
            double sum = 0, sum2 = 0; int n = 0; float mn = 1e9f, mx = -1e9f;
            for (int i = 0; i < uv2.Length; i += step)
            {
                float u = uv2[i].x * so.x + so.z, v = uv2[i].y * so.y + so.w;
                int x = Mathf.Clamp(Mathf.RoundToInt(u * tex.width), 0, tex.width - 1);
                int y = Mathf.Clamp(Mathf.RoundToInt(v * tex.height), 0, tex.height - 1);
                var c = px[y * tex.width + x];
                float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                sum += lum; sum2 += lum * lum; n++;
                mn = Mathf.Min(mn, lum); mx = Mathf.Max(mx, lum);
            }
            double mean = n > 0 ? sum / n : 0;
            double sd = n > 0 ? Math.Sqrt(Math.Max(0, sum2 / n - mean * mean)) : 0;
            L(string.Format(CultureInfo.InvariantCulture,
                "  光图采样 n={0} lum mean={1:F4} std={2:F4} min={3:F4} max={4:F4}", n, mean, sd, mn, mx));
            UnityEngine.Object.DestroyImmediate(t2); rt.Release();
        }
        catch (Exception e) { L("  光图采样失败 " + e.Message); }
    }

    static string GetPath(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    // ================= 331 垃圾桶特写渲染 =================
    [MenuItem("Tools/Art/BSL2/331 WasteBin Shots")]
    static void BinShots()
    {
        sb.Length = 0;
        L("== 331 wastebin shots " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var bins = FindBins();
            foreach (var r in bins)
            {
                var c = r.bounds.center;
                float s = Mathf.Max(r.bounds.size.x, r.bounds.size.z);
                // 从房间内侧斜前方看
                Vector3 dir = new Vector3(-Mathf.Sign(c.x) * 0.6f, 0.35f, -Mathf.Sign(c.z) * 0.8f);
                if (Mathf.Abs(c.z) < 0.5f) dir = new Vector3(-Mathf.Sign(c.x), 0.35f, 0.2f);
                dir = dir.normalized;
                Vector3 pos = c + dir * (s * 2.2f + 0.6f);
                pos.y = Mathf.Max(pos.y, 0.5f);
                Shot("bin_" + r.name + "_raw", pos, c, 40f, false);
                Shot("bin_" + r.name + "_post", pos, c, 40f, true);
                L("  shot " + r.name + " cam=" + pos.ToString("F2"));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[331] done -> " + LOG);
    }

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov, bool post)
    {
        var go = new GameObject("__f330cam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 80f;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);
            var src = Camera.main;
            var sd = src != null ? src.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null;
            var dd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (sd != null) { dd.renderShadows = sd.renderShadows; dd.antialiasing = sd.antialiasing; dd.antialiasingQuality = sd.antialiasingQuality; }
            dd.renderPostProcessing = post;
            if (post && src != null)
            {
                var vol = src.GetComponent<UnityEngine.Rendering.Volume>();
                if (vol != null && vol.sharedProfile != null)
                {
                    var v2 = go.AddComponent<UnityEngine.Rendering.Volume>();
                    v2.sharedProfile = vol.sharedProfile; v2.weight = vol.weight; v2.priority = vol.priority;
                }
            }
            int w = 1280, h = 800;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex); rt.Release();
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    // ================= 332 灯盘面光源尺寸/强度 + 重烘 =================
    [MenuItem("Tools/Art/BSL2/332 Panel Area Size Rebake")]
    static void PanelAreaSize()
    {
        sb.Length = 0;
        L("== 332 panel area size rebake " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_parea.txt";
            float w = 0.6f, h = 0.6f, intensity = 2.4f;
            if (File.Exists(argFile))
            {
                var parts = File.ReadAllText(argFile).Trim().Split(',');
                if (parts.Length >= 3)
                {
                    float.TryParse(parts[0], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out w);
                    float.TryParse(parts[1], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out h);
                    float.TryParse(parts[2], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out intensity);
                }
            }
            L(string.Format(CultureInfo.InvariantCulture, "  areaSize=({0:F2},{1:F2}) intensity={2:F3}", w, h, intensity));
            int n = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (!l.name.StartsWith("BSL2_PanelLight", StringComparison.Ordinal)) continue;
                l.type = LightType.Area;
                l.lightmapBakeType = LightmapBakeType.Baked;
                l.areaSize = new Vector2(w, h);
                l.intensity = intensity;
                l.range = 10f;
                l.shadows = LightShadows.None;
                n++;
            }
            L("  灯数=" + n);
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
            StartBake("panelAreaSize " + w.ToString("F2") + "x" + h.ToString("F2") + " i" + intensity.ToString("F2"));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[332] done -> " + LOG);
    }

    static void StartBake(string tag)
    {
        if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
        seenRunning = false;
        File.WriteAllText(BAKE_STATE, "requested " + tag + " " + DateTime.Now.ToString("s"));
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Lightmapping.Clear();
        Lightmapping.BakeAsync();
        L("  BakeAsync requested");
    }

    static void Tick()
    {
        bool run = false; try { run = Lightmapping.isRunning; } catch { }
        if (run) seenRunning = true;
        if (!run && seenRunning)
        {
            EditorApplication.update -= Tick;
            try { File.WriteAllText(BAKE_DONE, "done " + DateTime.Now.ToString("s")); } catch { }
        }
    }

    // ================= 333 垃圾桶修复：提高光图占比 + 关闭投影自遮挡 =================
    [MenuItem("Tools/Art/BSL2/333 WasteBin Lightmap Scale")]
    static void BinLightmapScale()
    {
        sb.Length = 0;
        L("== 333 wastebin lightmap scale " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_bin.txt";
            float scale = 3f;
            if (File.Exists(argFile)) float.TryParse(File.ReadAllText(argFile).Trim(), out scale);
            foreach (var r in FindBins())
            {
                r.scaleInLightmap = scale;
                L("  " + r.name + " scaleInLightmap=" + r.scaleInLightmap.ToString("F2"));
            }
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[333] done -> " + LOG);
    }

    // ================= 334 审计 bin_yellow 材质的使用者 + 天花灯盘真实尺寸 =================
    [MenuItem("Tools/Art/BSL2/334 Audit Bin Mat And Panels")]
    static void AuditBinMat()
    {
        sb.Length = 0;
        L("== 334 audit bin material users + ceiling panel size " + DateTime.Now.ToString("s"));
        try
        {
            var users = new Dictionary<string, List<string>>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    if (!m.name.StartsWith("bin_yellow", StringComparison.Ordinal)) continue;
                    if (!users.ContainsKey(m.name)) users[m.name] = new List<string>();
                    users[m.name].Add(r.name + "[" + i + "]");
                }
            }
            foreach (var kv in users)
                L("  [MAT] " + kv.Key + "  使用者(" + kv.Value.Count + "): " + string.Join(", ", kv.Value));

            // 天花灯盘真实尺寸（led_panel 材质三角形聚类）
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mats = r.sharedMaterials;
                int idx = -1;
                for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name.Contains("led_panel")) idx = i;
                if (idx < 0) continue;
                var mesh = mf.sharedMesh; var verts = mesh.vertices; var M = r.transform.localToWorldMatrix;
                var idxs = mesh.GetIndices(idx);
                // 按连通三角形分簇太慢，这里按三角形面积聚类：把三角形按包围盒 x 排序分组
                var boxes = new List<Bounds>();
                var tris = new List<Vector3[]>();
                for (int t = 0; t < idxs.Length; t += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(verts[idxs[t]]), b = M.MultiplyPoint3x4(verts[idxs[t + 1]]), c = M.MultiplyPoint3x4(verts[idxs[t + 2]]);
                    var bb = new Bounds(a, Vector3.zero); bb.Encapsulate(b); bb.Encapsulate(c);
                    tris.Add(new[] { a, b, c }); boxes.Add(bb);
                }
                L("  [PANEL] " + r.name + " sub" + idx + " tris=" + (idxs.Length / 3));
                // 输出前 12 个三角形的尺寸，帮助判断灯盘长宽
                int shown = 0;
                foreach (var bb in boxes)
                {
                    if (bb.size.x * bb.size.z < 0.05f) continue;
                    L(string.Format(CultureInfo.InvariantCulture,
                        "    tri center=({0:F3},{1:F3},{2:F3}) size=({3:F3},{4:F3},{5:F3})",
                        bb.center.x, bb.center.y, bb.center.z, bb.size.x, bb.size.y, bb.size.z));
                    if (++shown >= 16) break;
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[334] done -> " + LOG);
    }

    // ================= 335 垃圾桶黄色提亮（生成共享资产材质）+ 提高光图占比 =================
    [MenuItem("Tools/Art/BSL2/335 Fix Bin Yellow")]
    static void FixBinYellow()
    {
        sb.Length = 0;
        L("== 335 fix bin yellow " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_bin.txt";
            // 格式: r,g,b,scaleInLightmap   （线性空间基色）
            float cr = 0.72f, cg = 0.55f, cb = 0.07f, scale = 2.5f;
            if (File.Exists(argFile))
            {
                var p = File.ReadAllText(argFile).Trim().Split(',');
                if (p.Length >= 4)
                {
                    float.TryParse(p[0], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out cr);
                    float.TryParse(p[1], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out cg);
                    float.TryParse(p[2], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out cb);
                    float.TryParse(p[3], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out scale);
                }
            }
            L(string.Format(CultureInfo.InvariantCulture, "  目标基色=({0:F3},{1:F3},{2:F3}) scaleInLightmap={3:F2}", cr, cg, cb, scale));

            const string dir = "Assets/Scene/Test/Generated";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Scene/Test", "Generated");
            const string assetPath = dir + "/M_BinYellow.mat";

            Material src = null;
            foreach (var r in FindBins())
            {
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.name.StartsWith("bin_yellow", StringComparison.Ordinal)) { src = m; break; }
                if (src != null) break;
            }
            if (src == null) { L("ERR 找不到 bin_yellow 源材质"); Flush(); return; }
            L("  源材质=" + src.name + " shader=" + src.shader.name);

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(src);
                AssetDatabase.CreateAsset(mat, assetPath);
                L("  新建 " + assetPath);
            }
            else
            {
                mat.shader = src.shader;
                mat.CopyPropertiesFromMaterial(src);
                L("  复用 " + assetPath);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(cr, cg, cb, 1f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(cr, cg, cb, 1f));
            if (mat.HasProperty("_EmissionColor")) { mat.SetColor("_EmissionColor", Color.black); mat.DisableKeyword("_EMISSION"); }
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();

            int nMat = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                bool hit = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.StartsWith("bin_yellow", StringComparison.Ordinal)) continue;
                    mats[i] = mat; hit = true; nMat++;
                }
                if (hit) { r.sharedMaterials = mats; L("  替换 " + r.name); }
            }
            L("  替换材质槽数=" + nMat);

            foreach (var r in FindBins())
            {
                r.scaleInLightmap = scale;
                L("  " + r.name + " scaleInLightmap=" + scale.ToString("F2"));
            }

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[335] done -> " + LOG);
    }

    // ================= 336 灯盘网格连通聚类 + 灯位对照 =================
    [MenuItem("Tools/Art/BSL2/336 Panel Cluster Audit")]
    static void PanelCluster()
    {
        sb.Length = 0;
        L("== 336 panel cluster audit " + DateTime.Now.ToString("s"));
        try
        {
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mats = r.sharedMaterials;
                int idx = -1;
                for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name.Contains("led_panel")) idx = i;
                if (idx < 0) continue;

                var mesh = mf.sharedMesh; var verts = mesh.vertices; var M = r.transform.localToWorldMatrix;
                var idxs = mesh.GetIndices(idx);
                int nt = idxs.Length / 3;
                // 并查集：共享顶点的三角形归为同一灯盘
                var parent = new int[nt];
                for (int i = 0; i < nt; i++) parent[i] = i;
                int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
                var vertOwner = new Dictionary<int, int>();
                for (int t = 0; t < nt; t++)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        int v = idxs[t * 3 + k];
                        if (vertOwner.TryGetValue(v, out int o))
                        {
                            int ra = Find(t), rb = Find(o);
                            if (ra != rb) parent[ra] = rb;
                        }
                        else vertOwner[v] = t;
                    }
                }
                var groups = new Dictionary<int, List<int>>();
                for (int t = 0; t < nt; t++)
                {
                    int root = Find(t);
                    if (!groups.ContainsKey(root)) groups[root] = new List<int>();
                    groups[root].Add(t);
                }
                L("  [PANEL OBJ] " + r.name + " sub" + idx + " tris=" + nt + " 连通块=" + groups.Count);

                var clusters = new List<(Vector3 c, Vector3 s)>();
                foreach (var kv in groups)
                {
                    var b = new Bounds();
                    bool first = true;
                    foreach (int t in kv.Value)
                        for (int k = 0; k < 3; k++)
                        {
                            Vector3 p = M.MultiplyPoint3x4(verts[idxs[t * 3 + k]]);
                            if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                        }
                    clusters.Add((b.center, b.size));
                }
                clusters.Sort((a, b) => a.c.x.CompareTo(b.c.x) != 0 ? a.c.x.CompareTo(b.c.x) : a.c.z.CompareTo(b.c.z));
                int n = 0;
                foreach (var c in clusters)
                {
                    n++;
                    if (c.s.x * c.s.z < 0.02f) { L(string.Format(CultureInfo.InvariantCulture,
                        "    #{0} 小块 c=({1:F3},{2:F3},{3:F3}) s=({4:F3},{5:F3},{6:F3})", n, c.c.x, c.c.y, c.c.z, c.s.x, c.s.y, c.s.z)); continue; }
                    L(string.Format(CultureInfo.InvariantCulture,
                        "    #{0} 灯盘 c=({1:F3},{2:F3},{3:F3}) s=({4:F3},{5:F3},{6:F3})", n, c.c.x, c.c.y, c.c.z, c.s.x, c.s.y, c.s.z));
                }

                // 灯位
                var lights = new List<Light>();
                foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                    if (l.name.StartsWith("BSL2_PanelLight", StringComparison.Ordinal)) lights.Add(l);
                lights.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x) != 0
                    ? a.transform.position.x.CompareTo(b.transform.position.x)
                    : a.transform.position.z.CompareTo(b.transform.position.z));
                L("  [LIGHTS] " + lights.Count);
                foreach (var l in lights)
                    L(string.Format(CultureInfo.InvariantCulture,
                        "    {0} pos=({1:F3},{2:F3},{3:F3}) rot=({4:F0},{5:F0},{6:F0}) type={7} size=({8:F2},{9:F2}) i={10:F2} range={11:F1} shadow={12}",
                        l.name, l.transform.position.x, l.transform.position.y, l.transform.position.z,
                        l.transform.eulerAngles.x, l.transform.eulerAngles.y, l.transform.eulerAngles.z,
                        l.type, l.areaSize.x, l.areaSize.y, l.intensity, l.range, l.shadows));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[336] done -> " + LOG);
    }

    // ================= 337 墙顶固定机位渲染（带后处理，用于前后对比） =================
    [MenuItem("Tools/Art/BSL2/337 Wall Top Shots")]
    static void WallTopShots()
    {
        sb.Length = 0;
        L("== 337 wall top shots " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var tagFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_shot_tag.txt";
            string tag = File.Exists(tagFile) ? File.ReadAllText(tagFile).Trim() : "x";
            var cams = new (string, Vector3, Vector3, float)[]
            {
                // 模拟用户截图 3 的机位：从房间西南角看向北墙 + 东侧
                ("wt_user",   new Vector3(-4.6f, 1.65f, 2.9f),  new Vector3(1.5f, 2.1f, -3.95f), 52f),
                ("wt_north",  new Vector3(-1.0f, 2.2f, 3.5f),   new Vector3(-1.0f, 2.55f, -3.95f), 45f),
                ("wt_ne",     new Vector3(-3.0f, 2.0f, 1.5f),   new Vector3(6.9f, 2.6f, -3.95f), 42f),
                ("wt_nw",     new Vector3(3.0f, 2.0f, 1.5f),    new Vector3(-6.9f, 2.6f, -3.95f), 42f),
                ("wt_east",   new Vector3(-4.5f, 2.2f, 0.5f),   new Vector3(6.9f, 2.55f, 0.8f), 45f),
            };
            foreach (var k in cams) Shot("wall_" + k.Item1 + "_" + tag, k.Item2, k.Item3, k.Item4, true);
            L("  tag=" + tag);

            // 主相机视角（用户 Game 视图截图的机位）
            var main = Camera.main;
            if (main != null)
            {
                Vector3 p = main.transform.position;
                Vector3 f = main.transform.forward;
                L("  main cam pos=" + p.ToString("F3") + " fwd=" + f.ToString("F3") + " fov=" + main.fieldOfView.ToString("F1"));
                Shot("wall_main_" + tag, p, p + f, main.fieldOfView, true);
            }
            else L("  ⚠ Camera.main 为空");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[337] done -> " + LOG);
    }

    // ================= 338 天花/灯盘/墙顶几何高度审计（定位墙顶暗带成因） =================
    [MenuItem("Tools/Art/BSL2/338 Ceiling Height Audit")]
    static void CeilingAudit()
    {
        sb.Length = 0;
        L("== 338 ceiling height audit " + DateTime.Now.ToString("s"));
        try
        {
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                string n = r.name;
                if (!(n.Contains("Shell") || n.Contains("Ceiling") || n.Contains("Cove") || n.Contains("LightPanel") || n.Contains("Wall")))
                    continue;
                var b = r.bounds;
                L(string.Format(CultureInfo.InvariantCulture,
                    "  {0,-28} y=[{1:F3},{2:F3}] x=[{3:F2},{4:F2}] z=[{5:F2},{6:F2}] mats={7}",
                    n, b.min.y, b.max.y, b.min.x, b.max.x, b.min.z, b.max.z,
                    string.Join("|", Array.ConvertAll(r.sharedMaterials, m => m == null ? "null" : m.name))));
            }
            // 灯位高度 vs 灯盘高度
            var ys = new SortedSet<float>();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                if (l.name.StartsWith("BSL2_PanelLight", StringComparison.Ordinal)) ys.Add(l.transform.position.y);
            L("  灯位 y 集合: " + string.Join(", ", ys));
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                if (l.name.StartsWith("BSL2_PanelLight", StringComparison.Ordinal))
                {
                    // 找正上方最近的灯盘
                    float best = 1e9f; Vector3 bc = Vector3.zero;
                    foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                    {
                        if (!r.name.Contains("LightPanel")) continue;
                        var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                        var verts = mf.sharedMesh.vertices; var M = r.transform.localToWorldMatrix;
                        for (int i = 0; i < verts.Length; i += 7)
                        {
                            Vector3 p = M.MultiplyPoint3x4(verts[i]);
                            float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(l.transform.position.x, l.transform.position.z));
                            if (d < best) { best = d; bc = p; }
                        }
                    }
                    L(string.Format(CultureInfo.InvariantCulture,
                        "    {0} y={1:F3} 最近灯盘顶点 y={2:F3} 水平距={3:F3}", l.name, l.transform.position.y, bc.y, best));
                    break;
                }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[338] done -> " + LOG);
    }

    // ================= 339 通用：按名字 dump 渲染器（材质/光图/uv2） =================
    [MenuItem("Tools/Art/BSL2/339 Dump Renderer By Name")]
    static void DumpByName()
    {
        sb.Length = 0;
        L("== 339 dump renderer by name " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_name.txt";
            string key = File.Exists(argFile) ? File.ReadAllText(argFile).Trim() : "E53_Box_Label";
            L("  key=" + key);
            int hits = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.name.Contains(key, StringComparison.OrdinalIgnoreCase)) continue;
                hits++;
                var mf = r.GetComponent<MeshFilter>();
                var mesh = mf != null ? mf.sharedMesh : null;
                L("------------------------------------------------------------");
                L("[OBJ] " + r.name + " path=" + GetPath(r.transform));
                L("  active=" + r.gameObject.activeInHierarchy + " static=" + r.gameObject.isStatic);
                L("  bounds c=" + r.bounds.center.ToString("F3") + " s=" + r.bounds.size.ToString("F3"));
                L("  scaleInLightmap=" + r.scaleInLightmap.ToString("F3") + " receiveGI=" + r.receiveGI
                    + " lightmapIndex=" + r.lightmapIndex + " so=" + r.lightmapScaleOffset.ToString("F5"));
                if (mesh == null) { L("  MESH null"); continue; }
                L("  mesh=" + mesh.name + " verts=" + mesh.vertexCount + " tris=" + (mesh.triangles.Length / 3)
                    + " sub=" + mesh.subMeshCount + " uv2=" + mesh.uv2.Length);
                if (mesh.uv2.Length == mesh.vertexCount)
                {
                    var uv2 = mesh.uv2; float umin = 1e9f, umax = -1e9f, vmin = 1e9f, vmax = -1e9f;
                    for (int i = 0; i < uv2.Length; i++)
                    {
                        umin = Mathf.Min(umin, uv2[i].x); umax = Mathf.Max(umax, uv2[i].x);
                        vmin = Mathf.Min(vmin, uv2[i].y); vmax = Mathf.Max(vmax, uv2[i].y);
                    }
                    var so = r.lightmapScaleOffset;
                    L("  uv2 u=[" + F(umin) + "," + F(umax) + "] v=[" + F(vmin) + "," + F(vmax) + "]"
                        + " -> 光图 u=[" + F(umin * so.x + so.z) + "," + F(umax * so.x + so.z) + "] v=[" + F(vmin * so.y + so.w) + "," + F(vmax * so.y + so.w) + "]");
                }
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) { L("    [" + i + "] null"); continue; }
                    string col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F3") : "";
                    string tex = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null ? " baseMap=" + m.GetTexture("_BaseMap").name : "";
                    string emi = m.HasProperty("_EmissionColor") ? " emi=" + m.GetColor("_EmissionColor").ToString("F3") + " kw=" + m.IsKeywordEnabled("_EMISSION") : "";
                    L("    [" + i + "] " + m.name + " shader=" + m.shader.name + col + tex + emi);
                }
                SampleLightmap(r, mesh);
            }
            L("  命中=" + hits);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[339] done -> " + LOG);
    }

    // ================= 340 把灯盘灯抬到灯盘下表面（消除墙顶暗带） =================
    [MenuItem("Tools/Art/BSL2/340 Raise Panel Lights To Panel")]
    static void RaisePanelLights()
    {
        sb.Length = 0;
        L("== 340 raise panel lights " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_raise.txt";
            float gap = 0.008f;
            if (File.Exists(argFile)) float.TryParse(File.ReadAllText(argFile).Trim(), out gap);
            L("  灯盘下表面间隙 gap=" + gap.ToString("F4"));

            // 收集所有灯盘（led_panel 材质）三角形的世界包围盒，按 xz 归组
            var panelTris = new List<(Vector3 c, Vector3 s)>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                int si = -1;
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                    if (r.sharedMaterials[i] != null && r.sharedMaterials[i].name.Contains("led_panel")) si = i;
                if (si < 0) continue;
                var mesh = mf.sharedMesh; var verts = mesh.vertices; var M = r.transform.localToWorldMatrix;
                var idxs = mesh.GetIndices(si);
                for (int t = 0; t < idxs.Length; t += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(verts[idxs[t]]), b = M.MultiplyPoint3x4(verts[idxs[t + 1]]), c = M.MultiplyPoint3x4(verts[idxs[t + 2]]);
                    var bb = new Bounds(a, Vector3.zero); bb.Encapsulate(b); bb.Encapsulate(c);
                    if (bb.size.x > 0.3f && bb.size.z > 0.3f) panelTris.Add((bb.center, bb.size));
                }
            }
            L("  灯盘面片数=" + panelTris.Count);

            int n = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (!l.name.StartsWith("BSL2_PanelLight", StringComparison.Ordinal)) continue;
                Vector3 p = l.transform.position;
                float bestD = 1e9f; float bestY = p.y;
                foreach (var pt in panelTris)
                {
                    float d = Vector2.Distance(new Vector2(pt.c.x, pt.c.z), new Vector2(p.x, p.z));
                    if (d < bestD) { bestD = d; bestY = pt.c.y; }
                }
                if (bestD > 0.5f) { L("  ⚠ " + l.name + " 找不到灯盘（最近 " + bestD.ToString("F2") + "）"); continue; }
                float oldY = p.y;
                p.y = bestY - gap;
                l.transform.position = p;
                n++;
                if (n <= 4) L(string.Format(CultureInfo.InvariantCulture,
                    "    {0} y {1:F3} -> {2:F3}（灯盘 y={3:F3} 水平距={4:F3}）", l.name, oldY, p.y, bestY, bestD));
            }
            L("  调整灯数=" + n);
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[340] done -> " + LOG);
    }

    // ================= 341 按名字渲染特写 =================
    [MenuItem("Tools/Art/BSL2/341 Shot By Name")]
    static void ShotByName()
    {
        sb.Length = 0;
        L("== 341 shot by name " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_name.txt";
            string key = File.Exists(argFile) ? File.ReadAllText(argFile).Trim() : "E53_Box_Body";
            var tagFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_shot_tag.txt";
            string tag = File.Exists(tagFile) ? File.ReadAllText(tagFile).Trim() : "x";
            int n = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.name.Contains(key, StringComparison.OrdinalIgnoreCase)) continue;
                if (!r.gameObject.activeInHierarchy) continue;
                var c = r.bounds.center;
                float s = Mathf.Max(r.bounds.size.x, Mathf.Max(r.bounds.size.y, r.bounds.size.z));
                var main = Camera.main;
                Vector3 dir = main != null ? main.transform.position - c : new Vector3(0, 1, -1);
                dir.y = Mathf.Abs(dir.y) * 0.4f + 0.25f * dir.magnitude;
                dir = dir.normalized;
                Vector3 pos = c + dir * (s * 2.0f + 0.25f);
                Shot("shot_" + r.name + "_" + tag, pos, c, 38f, true);
                L("  shot " + r.name + " cam=" + pos.ToString("F2"));
                n++;
            }
            L("  数量=" + n);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[341] done -> " + LOG);
    }

    // ================= 342 审计某个材质名关键字的使用者 =================
    [MenuItem("Tools/Art/BSL2/342 Audit Material Users")]
    static void AuditMatUsers()
    {
        sb.Length = 0;
        L("== 342 audit material users " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_name.txt";
            string key = File.Exists(argFile) ? File.ReadAllText(argFile).Trim() : "label_white";
            L("  key=" + key);
            int n = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.name.Contains(key, StringComparison.OrdinalIgnoreCase)) continue;
                    n++;
                    string col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F3") : "";
                    L("  " + r.name + "[" + i + "] mat=" + m.name + " " + col + "  bounds c=" + r.bounds.center.ToString("F3") + " s=" + r.bounds.size.ToString("F3"));
                }
            }
            L("  命中=" + n);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[342] done -> " + LOG);
    }

    // ================= 343 分析某网格某 submesh 的连通块（找标签底板 vs 图案） =================
    [MenuItem("Tools/Art/BSL2/343 Analyze Submesh Components")]
    static void AnalyzeSubmesh()
    {
        sb.Length = 0;
        L("== 343 analyze submesh components " + DateTime.Now.ToString("s"));
        try
        {
            var nameFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_name.txt";
            string key = File.Exists(nameFile) ? File.ReadAllText(nameFile).Trim() : "E53_Box_Body";
            var subFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_sub.txt";
            int sub = 0;
            if (File.Exists(subFile)) int.TryParse(File.ReadAllText(subFile).Trim(), out sub);
            L("  key=" + key + " sub=" + sub);

            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.name.Equals(key, StringComparison.OrdinalIgnoreCase)) continue;
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var mesh = mf.sharedMesh;
                if (sub >= mesh.subMeshCount) { L("  sub 越界"); continue; }
                var idxs = mesh.GetIndices(sub);
                int nt = idxs.Length / 3;
                var parent = new int[nt];
                for (int pi = 0; pi < nt; pi++) parent[pi] = pi;
                int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
                var owner = new Dictionary<int, int>();
                for (int t = 0; t < nt; t++)
                    for (int k = 0; k < 3; k++)
                    {
                        int v = idxs[t * 3 + k];
                        if (owner.TryGetValue(v, out int o)) { int ra = Find(t), rb = Find(o); if (ra != rb) parent[ra] = rb; }
                        else owner[v] = t;
                    }
                var groups = new Dictionary<int, List<int>>();
                for (int t = 0; t < nt; t++)
                {
                    int root = Find(t);
                    if (!groups.ContainsKey(root)) groups[root] = new List<int>();
                    groups[root].Add(t);
                }
                var verts = mesh.vertices; var M = r.transform.localToWorldMatrix;
                L("  tris=" + nt + " 连通块=" + groups.Count);
                var list = new List<(Bounds b, int n, float area)>();
                foreach (var kv in groups)
                {
                    var b = new Bounds(); bool first = true; float area = 0;
                    foreach (int t in kv.Value)
                    {
                        Vector3 a = M.MultiplyPoint3x4(verts[idxs[t * 3]]), bb2 = M.MultiplyPoint3x4(verts[idxs[t * 3 + 1]]), c = M.MultiplyPoint3x4(verts[idxs[t * 3 + 2]]);
                        area += Vector3.Cross(bb2 - a, c - a).magnitude * 0.5f;
                        if (first) { b = new Bounds(a, Vector3.zero); first = false; }
                        b.Encapsulate(bb2); b.Encapsulate(c);
                    }
                    list.Add((b, kv.Value.Count, area));
                }
                list.Sort((x, y) => y.area.CompareTo(x.area));
                int i = 0;
                foreach (var it in list)
                {
                    i++;
                    if (i > 40) { L("  ... 其余 " + (list.Count - 40) + " 块省略"); break; }
                    L(string.Format(CultureInfo.InvariantCulture,
                        "    #{0} tris={1} area={2:F5} c=({3:F3},{4:F3},{5:F3}) s=({6:F3},{7:F3},{8:F3})",
                        i, it.n, it.area, it.b.center.x, it.b.center.y, it.b.center.z, it.b.size.x, it.b.size.y, it.b.size.z));
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[343] done -> " + LOG);
    }

    // ================= 344 连通块的 uv2 范围 + 光图亮度（判定是否被背面黑纹素污染） =================
    [MenuItem("Tools/Art/BSL2/344 Component UV2 And Lum")]
    static void CompUV2Lum()
    {
        sb.Length = 0;
        L("== 344 component uv2 + lightmap lum " + DateTime.Now.ToString("s"));
        try
        {
            var nameFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_name.txt";
            string key = File.Exists(nameFile) ? File.ReadAllText(nameFile).Trim() : "E53_Box_Body";
            var subFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_sub.txt";
            int sub = 1;
            if (File.Exists(subFile)) int.TryParse(File.ReadAllText(subFile).Trim(), out sub);
            int topN = 12;
            var topFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_top.txt";
            if (File.Exists(topFile)) int.TryParse(File.ReadAllText(topFile).Trim(), out topN);
            L("  key=" + key + " sub=" + sub + " topN=" + topN);

            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.name.Equals(key, StringComparison.OrdinalIgnoreCase)) continue;
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var mesh = mf.sharedMesh;
                if (sub >= mesh.subMeshCount) { L("  sub 越界"); continue; }
                var idxs = mesh.GetIndices(sub);
                int nt = idxs.Length / 3;
                var parent = new int[nt];
                for (int pi = 0; pi < nt; pi++) parent[pi] = pi;
                int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
                var owner = new Dictionary<int, int>();
                for (int t = 0; t < nt; t++)
                    for (int k = 0; k < 3; k++)
                    {
                        int v = idxs[t * 3 + k];
                        if (owner.TryGetValue(v, out int o)) { int ra = Find(t), rb = Find(o); if (ra != rb) parent[ra] = rb; }
                        else owner[v] = t;
                    }
                var groups = new Dictionary<int, List<int>>();
                for (int t = 0; t < nt; t++)
                {
                    int root = Find(t);
                    if (!groups.ContainsKey(root)) groups[root] = new List<int>();
                    groups[root].Add(t);
                }
                var verts = mesh.vertices; var M = r.transform.localToWorldMatrix;
                var uv2 = mesh.uv2; var so = r.lightmapScaleOffset;

                // 光图读回
                Texture2D pxTex = null; int lw = 0, lh = 0;
                var lms = LightmapSettings.lightmaps;
                if (r.lightmapIndex >= 0 && r.lightmapIndex < lms.Length && lms[r.lightmapIndex].lightmapColor != null)
                {
                    var src = lms[r.lightmapIndex].lightmapColor;
                    lw = src.width; lh = src.height;
                    var rt = new RenderTexture(lw, lh, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
                    Graphics.Blit(src, rt);
                    var prev = RenderTexture.active; RenderTexture.active = rt;
                    pxTex = new Texture2D(lw, lh, TextureFormat.RGBAFloat, false, true);
                    pxTex.ReadPixels(new Rect(0, 0, lw, lh), 0, 0); pxTex.Apply();
                    RenderTexture.active = prev; rt.Release();
                }

                var list = new List<(Bounds b, int n, float area, Vector2 u0, Vector2 u1, double lum, int nz)>();
                foreach (var kv in groups)
                {
                    var b = new Bounds(); bool first = true; float area = 0;
                    float u0 = 1e9f, u1 = -1e9f, v0 = 1e9f, v1 = -1e9f;
                    double sum = 0; int cnt = 0; int nz = 0;
                    foreach (int t in kv.Value)
                    {
                        Vector3 a = M.MultiplyPoint3x4(verts[idxs[t * 3]]), bb2 = M.MultiplyPoint3x4(verts[idxs[t * 3 + 1]]), c = M.MultiplyPoint3x4(verts[idxs[t * 3 + 2]]);
                        area += Vector3.Cross(bb2 - a, c - a).magnitude * 0.5f;
                        if (first) { b = new Bounds(a, Vector3.zero); first = false; }
                        b.Encapsulate(bb2); b.Encapsulate(c);
                        for (int k = 0; k < 3; k++)
                        {
                            var q = uv2[idxs[t * 3 + k]];
                            u0 = Mathf.Min(u0, q.x); u1 = Mathf.Max(u1, q.x);
                            v0 = Mathf.Min(v0, q.y); v1 = Mathf.Max(v1, q.y);
                            if (pxTex != null)
                            {
                                float lu = q.x * so.x + so.z, lv = q.y * so.y + so.w;
                                int x = Mathf.Clamp(Mathf.RoundToInt(lu * lw), 0, lw - 1);
                                int y = Mathf.Clamp(Mathf.RoundToInt(lv * lh), 0, lh - 1);
                                var col = pxTex.GetPixel(x, y);
                                sum += 0.2126 * col.r + 0.7152 * col.g + 0.0722 * col.b; cnt++;
                            }
                        }
                    }
                    list.Add((b, kv.Value.Count, area, new Vector2(u0, v0), new Vector2(u1, v1), cnt > 0 ? sum / cnt : -1, nz));
                }
                list.Sort((x, y) => y.area.CompareTo(x.area));
                int idx = 0;
                foreach (var it in list)
                {
                    idx++;
                    if (idx > topN) break;
                    L(string.Format(CultureInfo.InvariantCulture,
                        "    #{0} tris={1} area={2:F5} c=({3:F3},{4:F3},{5:F3}) s=({6:F3},{7:F3},{8:F3}) uv2=[{9:F4},{10:F4}]x[{11:F4},{12:F4}] 光图lum={13:F4}",
                        idx, it.n, it.area, it.b.center.x, it.b.center.y, it.b.center.z,
                        it.b.size.x, it.b.size.y, it.b.size.z, it.u0.x, it.u1.x, it.u0.y, it.u1.y, it.lum));
                }
                if (pxTex != null) UnityEngine.Object.DestroyImmediate(pxTex);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[344] done -> " + LOG);
    }

    // ================= 345 导出光图某区域亮度网格（判定纹素是否被污染） =================
    [MenuItem("Tools/Art/BSL2/345 Dump Lightmap Region")]
    static void DumpLmRegion()
    {
        sb.Length = 0;
        L("== 345 dump lightmap region " + DateTime.Now.ToString("s"));
        try
        {
            var nameFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_name.txt";
            string key = File.Exists(nameFile) ? File.ReadAllText(nameFile).Trim() : "E53_Box_Body";
            var subFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_sub.txt";
            int sub = 1;
            if (File.Exists(subFile)) int.TryParse(File.ReadAllText(subFile).Trim(), out sub);
            L("  key=" + key + " sub=" + sub);

            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.name.Equals(key, StringComparison.OrdinalIgnoreCase)) continue;
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var mesh = mf.sharedMesh;
                var allIdx = mesh.GetIndices(sub);
                var idxs = allIdx;
                // 可选：只取面积最大的连通块（标签底板）
                var flagFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_only.txt";
                if (File.Exists(flagFile) && File.ReadAllText(flagFile).Trim() == "1")
                {
                    int nt0 = allIdx.Length / 3;
                    var par = new int[nt0];
                    for (int pi = 0; pi < nt0; pi++) par[pi] = pi;
                    int Fd(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
                    var own = new Dictionary<int, int>();
                    for (int t = 0; t < nt0; t++)
                        for (int k = 0; k < 3; k++)
                        {
                            int v = allIdx[t * 3 + k];
                            if (own.TryGetValue(v, out int o)) { int ra = Fd(t), rb = Fd(o); if (ra != rb) par[ra] = rb; }
                            else own[v] = t;
                        }
                    var grp = new Dictionary<int, List<int>>();
                    var vv = mesh.vertices; var MM = mf.transform.localToWorldMatrix;
                    for (int t = 0; t < nt0; t++)
                    {
                        int rtx = Fd(t);
                        if (!grp.ContainsKey(rtx)) grp[rtx] = new List<int>();
                        grp[rtx].Add(t);
                    }
                    int best = -1; float bestA = -1f;
                    foreach (var kv in grp)
                    {
                        float ar = 0;
                        foreach (int t in kv.Value)
                        {
                            Vector3 a = MM.MultiplyPoint3x4(vv[allIdx[t * 3]]), b2 = MM.MultiplyPoint3x4(vv[allIdx[t * 3 + 1]]), c2 = MM.MultiplyPoint3x4(vv[allIdx[t * 3 + 2]]);
                            ar += Vector3.Cross(b2 - a, c2 - a).magnitude;
                        }
                        if (ar > bestA) { bestA = ar; best = kv.Key; }
                    }
                    var lst = new List<int>();
                    foreach (int t in grp[best]) { lst.Add(allIdx[t * 3]); lst.Add(allIdx[t * 3 + 1]); lst.Add(allIdx[t * 3 + 2]); }
                    idxs = lst.ToArray();
                    L("  只取最大连通块 tris=" + (idxs.Length / 3));
                }
                var uv2 = mesh.uv2; var so = r.lightmapScaleOffset;
                float u0 = 1e9f, u1 = -1e9f, v0 = 1e9f, v1 = -1e9f;
                for (int i = 0; i < idxs.Length; i++)
                {
                    var q = uv2[idxs[i]];
                    u0 = Mathf.Min(u0, q.x); u1 = Mathf.Max(u1, q.x);
                    v0 = Mathf.Min(v0, q.y); v1 = Mathf.Max(v1, q.y);
                }
                float lu0 = u0 * so.x + so.z, lu1 = u1 * so.x + so.z;
                float lv0 = v0 * so.y + so.w, lv1 = v1 * so.y + so.w;
                var lms = LightmapSettings.lightmaps;
                if (r.lightmapIndex < 0 || r.lightmapIndex >= lms.Length) { L("  无光图"); continue; }
                var src = lms[r.lightmapIndex].lightmapColor;
                int lw = src.width, lh = src.height;
                var rt = new RenderTexture(lw, lh, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
                Graphics.Blit(src, rt);
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var px = new Texture2D(lw, lh, TextureFormat.RGBAFloat, false, true);
                px.ReadPixels(new Rect(0, 0, lw, lh), 0, 0); px.Apply();
                RenderTexture.active = prev; rt.Release();

                int x0 = Mathf.FloorToInt(lu0 * lw) - 3, x1 = Mathf.CeilToInt(lu1 * lw) + 3;
                int y0 = Mathf.FloorToInt(lv0 * lh) - 3, y1 = Mathf.CeilToInt(lv1 * lh) + 3;
                L(string.Format(CultureInfo.InvariantCulture,
                    "  光图 {0} {1}x{2}  sub{3} 纹素范围 x=[{4},{5}] y=[{6},{7}]（岛宽 {8} 纹素，高 {9} 纹素）",
                    src.name, lw, lh, sub, x0, x1, y0, y1, x1 - x0 - 6, y1 - y0 - 6));
                for (int y = y1; y >= y0; y--)
                {
                    var line = new StringBuilder("    y=" + y.ToString().PadLeft(4) + " | ");
                    for (int x = x0; x <= x1; x++)
                    {
                        if (x < 0 || y < 0 || x >= lw || y >= lh) { line.Append("  .  "); continue; }
                        var c = px.GetPixel(x, y);
                        float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                        line.Append(lum.ToString("F2", CultureInfo.InvariantCulture).PadLeft(5));
                    }
                    L(line.ToString());
                }
                UnityEngine.Object.DestroyImmediate(px);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[345] done -> " + LOG);
    }

    // ================= 346 射线定位：从相机向目标点打射线，列出沿途所有三角形 =================
    [MenuItem("Tools/Art/BSL2/346 Raycast Identify")]
    static void RaycastIdentify()
    {
        sb.Length = 0;
        L("== 346 raycast identify " + DateTime.Now.ToString("s"));
        try
        {
            var f = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_ray.txt";
            // 格式: tx,ty,tz   （目标点）；起点默认主相机
            Vector3 target = new Vector3(-1.800f, 0.980f, -0.582f);
            if (File.Exists(f))
            {
                var p = File.ReadAllText(f).Trim().Split(',');
                if (p.Length >= 3)
                {
                    float.TryParse(p[0], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out target.x);
                    float.TryParse(p[1], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out target.y);
                    float.TryParse(p[2], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out target.z);
                }
            }
            Vector3 origin = Camera.main != null ? Camera.main.transform.position : target + new Vector3(0, 0, -1);
            Vector3 dir = (target - origin).normalized;
            L("  origin=" + origin.ToString("F3") + " target=" + target.ToString("F3") + " dir=" + dir.ToString("F3"));

            var hits = new List<(float d, string info)>();
            int skipped = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                if (!r.enabled) { skipped++; continue; }
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var mesh = mf.sharedMesh; var verts = mesh.vertices; var M = r.transform.localToWorldMatrix;
                var uv2 = mesh.uv2; var so = r.lightmapScaleOffset;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var idxs = mesh.GetIndices(s);
                    for (int t = 0; t < idxs.Length; t += 3)
                    {
                        Vector3 a = M.MultiplyPoint3x4(verts[idxs[t]]), b = M.MultiplyPoint3x4(verts[idxs[t + 1]]), c = M.MultiplyPoint3x4(verts[idxs[t + 2]]);
                        if (!RayTri(origin, dir, a, b, c, out float tt, out float bu, out float bv)) continue;
                        Vector3 hp = origin + dir * tt;
                        var mat = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null;
                        string lum = "";
                        if (uv2.Length == verts.Length)
                        {
                            Vector2 q = uv2[idxs[t]] * (1 - bu - bv) + uv2[idxs[t + 1]] * bu + uv2[idxs[t + 2]] * bv;
                            float lu = q.x * so.x + so.z, lv = q.y * so.y + so.w;
                            lum = " uv2=(" + q.x.ToString("F4", CultureInfo.InvariantCulture) + "," + q.y.ToString("F4", CultureInfo.InvariantCulture) + ")"
                                + " 光图uv=(" + lu.ToString("F5", CultureInfo.InvariantCulture) + "," + lv.ToString("F5", CultureInfo.InvariantCulture) + ")";
                        }
                        hits.Add((tt, r.name + " sub" + s + " tri" + (t / 3) + " mat=" + (mat == null ? "null" : mat.name)
                            + " hit=" + hp.ToString("F4") + lum));
                    }
                }
            }
            hits.Sort((x, y) => x.d.CompareTo(y.d));
            L("  命中数=" + hits.Count + " 跳过的禁用渲染器=" + skipped);
            int n = 0;
            foreach (var h in hits)
            {
                L(string.Format(CultureInfo.InvariantCulture, "    d={0:F4}  {1}", h.d, h.info));
                if (++n >= 14) break;
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[346] done -> " + LOG);
    }

    static bool RayTri(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float t, out float u, out float v)
    {
        t = u = v = 0;
        Vector3 e1 = b - a, e2 = c - a;
        Vector3 p = Vector3.Cross(d, e2);
        float det = Vector3.Dot(e1, p);
        if (Mathf.Abs(det) < 1e-9f) return false;
        float inv = 1f / det;
        Vector3 tv = o - a;
        float uu = Vector3.Dot(tv, p) * inv;
        if (uu < 0f || uu > 1f) return false;
        Vector3 q = Vector3.Cross(tv, e1);
        float vv = Vector3.Dot(d, q) * inv;
        if (vv < 0f || uu + vv > 1f) return false;
        t = Vector3.Dot(e2, q) * inv;
        u = uu; v = vv;
        return t > 1e-5f;
    }

    // ================= 347 连通块法线审计（找法线反了的面） =================
    [MenuItem("Tools/Art/BSL2/347 Component Normals")]
    static void CompNormals()
    {
        sb.Length = 0;
        L("== 347 component normals " + DateTime.Now.ToString("s"));
        try
        {
            var nameFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_name.txt";
            string key = File.Exists(nameFile) ? File.ReadAllText(nameFile).Trim() : "E53_Box_Body";
            var subFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_sub.txt";
            int sub = 1;
            if (File.Exists(subFile)) int.TryParse(File.ReadAllText(subFile).Trim(), out sub);
            int topN = 12;
            var topFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_top.txt";
            if (File.Exists(topFile)) int.TryParse(File.ReadAllText(topFile).Trim(), out topN);
            L("  key=" + key + " sub=" + sub + " topN=" + topN);

            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.name.Equals(key, StringComparison.OrdinalIgnoreCase)) continue;
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var mesh = mf.sharedMesh;
                if (sub >= mesh.subMeshCount) { L("  sub 越界"); continue; }
                var idxs = mesh.GetIndices(sub);
                int nt = idxs.Length / 3;
                var parent = new int[nt];
                for (int pi = 0; pi < nt; pi++) parent[pi] = pi;
                int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
                var owner = new Dictionary<int, int>();
                for (int t = 0; t < nt; t++)
                    for (int k = 0; k < 3; k++)
                    {
                        int v = idxs[t * 3 + k];
                        if (owner.TryGetValue(v, out int o)) { int ra = Find(t), rb = Find(o); if (ra != rb) parent[ra] = rb; }
                        else owner[v] = t;
                    }
                var groups = new Dictionary<int, List<int>>();
                for (int t = 0; t < nt; t++)
                {
                    int root = Find(t);
                    if (!groups.ContainsKey(root)) groups[root] = new List<int>();
                    groups[root].Add(t);
                }
                var verts = mesh.vertices; var nrm = mesh.normals; var M = r.transform.localToWorldMatrix;
                var R = M.inverse.transpose;
                var list = new List<(Bounds b, int n, float area, Vector3 geoN, Vector3 avgN)>();
                foreach (var kv in groups)
                {
                    var b = new Bounds(); bool first = true; float area = 0;
                    Vector3 geoSum = Vector3.zero, avgSum = Vector3.zero;
                    foreach (int t in kv.Value)
                    {
                        Vector3 a = M.MultiplyPoint3x4(verts[idxs[t * 3]]), bb2 = M.MultiplyPoint3x4(verts[idxs[t * 3 + 1]]), c = M.MultiplyPoint3x4(verts[idxs[t * 3 + 2]]);
                        Vector3 fn = Vector3.Cross(bb2 - a, c - a);
                        area += fn.magnitude * 0.5f;
                        geoSum += fn.normalized * fn.magnitude;
                        if (first) { b = new Bounds(a, Vector3.zero); first = false; }
                        b.Encapsulate(bb2); b.Encapsulate(c);
                        if (nrm.Length == verts.Length)
                            for (int k = 0; k < 3; k++) avgSum += R.MultiplyVector(nrm[idxs[t * 3 + k]]);
                    }
                    list.Add((b, kv.Value.Count, area, geoSum.normalized, avgSum.normalized));
                }
                list.Sort((x, y) => y.area.CompareTo(x.area));
                int idx = 0;
                foreach (var it in list)
                {
                    idx++;
                    if (idx > topN) break;
                    float dot = Vector3.Dot(it.geoN, it.avgN);
                    L(string.Format(CultureInfo.InvariantCulture,
                        "    #{0} tris={1} area={2:F5} c=({3:F3},{4:F3},{5:F3}) geoN=({6:F2},{7:F2},{8:F2}) avgN=({9:F2},{10:F2},{11:F2}) dot={12:F3}{13}",
                        idx, it.n, it.area, it.b.center.x, it.b.center.y, it.b.center.z,
                        it.geoN.x, it.geoN.y, it.geoN.z, it.avgN.x, it.avgN.y, it.avgN.z, dot,
                        dot < 0f ? "  <<< 法线与绕序相反" : ""));
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[347] done -> " + LOG);
    }

    // ================= 348 标签发黑 A/B/C：SSAO 关 / 关光图 / 关后处理 =================
    [MenuItem("Tools/Art/BSL2/348 Label Dark ABC")]
    static void LabelDarkABC()
    {
        sb.Length = 0;
        L("== 348 label dark ABC " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var nameFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_name.txt";
            string key = File.Exists(nameFile) ? File.ReadAllText(nameFile).Trim() : "E53_Box_Body";
            MeshRenderer target = null;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                if (r.name.Equals(key, StringComparison.OrdinalIgnoreCase)) { target = r; break; }
            if (target == null) { L("ERR 找不到 " + key); Flush(); return; }

            Vector3 c = target.bounds.center;
            Vector3 pos = new Vector3(-1.35f, 1.15f, -1.10f);
            L("  target=" + target.name + " cam=" + pos.ToString("F2"));

            Shot("abc_A_current", pos, c, 30f, true);

            // B: 关 SSAO
            bool ssaoWas = false;
            UnityEngine.Rendering.Universal.UniversalRendererData rp = null;
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
            {
                var pth = AssetDatabase.GUIDToAssetPath(guid);
                if (!pth.Contains("URP_Renderer", StringComparison.OrdinalIgnoreCase)) continue;
                rp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>(pth);
                L("  RendererData=" + pth);
                break;
            }
            if (rp != null)
            {
                foreach (var f in rp.rendererFeatures)
                {
                    if (f == null) continue;
                    if (f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion", StringComparison.OrdinalIgnoreCase))
                    { ssaoWas = f.isActive; f.SetActive(false); L("  SSAO feature: " + f.name + " wasActive=" + ssaoWas + " -> off"); }
                }
            }
            else L("  ⚠ 未找到 UniversalRendererData");
            Shot("abc_B_noSSAO", pos, c, 30f, true);

            // C: 关后处理
            Shot("abc_C_noPost", pos, c, 30f, false);

            // D: 关光图
            int lm = target.lightmapIndex;
            target.lightmapIndex = -1;
            Shot("abc_D_noLightmap", pos, c, 30f, true);
            target.lightmapIndex = lm;

            // 恢复 SSAO
            if (rp != null)
                foreach (var f in rp.rendererFeatures)
                    if (f != null && f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion", StringComparison.OrdinalIgnoreCase))
                        f.SetActive(ssaoWas);
            L("  SSAO 已恢复=" + ssaoWas);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[348] done -> " + LOG);
    }

    // ================= 349 永久关闭 SSAO（薄片/贴花自遮挡导致发黑） =================
    [MenuItem("Tools/Art/BSL2/349 Disable SSAO")]
    static void DisableSSAO()
    {
        sb.Length = 0;
        L("== 349 disable SSAO " + DateTime.Now.ToString("s"));
        try
        {
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
            {
                var pth = AssetDatabase.GUIDToAssetPath(guid);
                var rp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>(pth);
                if (rp == null) continue;
                bool changed = false;
                foreach (var f in rp.rendererFeatures)
                {
                    if (f == null) continue;
                    if (!f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion", StringComparison.OrdinalIgnoreCase)) continue;
                    if (f.isActive) { f.SetActive(false); changed = true; L("  " + pth + " : " + f.name + " -> off"); }
                    else L("  " + pth + " : " + f.name + " 已经是关闭");
                }
                if (changed) { EditorUtility.SetDirty(rp); AssetDatabase.SaveAssets(); L("  已保存 " + pth); }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[349] done -> " + LOG);
    }

    // ================= 350 还原开关/插座的原始 uv2（高精烘焙前必做） =================
    [MenuItem("Tools/Art/BSL2/350 Restore Switch Socket UV2")]
    static void RestoreSwitchSocket()
    {
        sb.Length = 0;
        L("== 350 restore switch/socket uv2 " + DateTime.Now.ToString("s"));
        try
        {
            const string gen = "Assets/Scene/Test/Generated/";
            // ---- 实验台开关：把带开关的原始网格还回去，停用拆出来的开关对象 ----
            var bench = FindMR("Furniture_Benches");
            var sw = FindMR("Furniture_BenchSwitches");
            if (bench != null)
            {
                var mf = bench.GetComponent<MeshFilter>();
                L("  Furniture_Benches 当前 mesh=" + (mf.sharedMesh == null ? "null" : mf.sharedMesh.name));
                var orig = AssetDatabase.LoadAssetAtPath<Mesh>(gen + "Furniture_Benches_noShelf.asset");
                if (orig == null) L("  ⚠ 找不到 " + gen + "Furniture_Benches_noShelf.asset");
                else
                {
                    mf.sharedMesh = orig;
                    L("  -> 还原 mesh=" + orig.name + " tris=" + (orig.triangles.Length / 3));
                }
            }
            if (sw != null)
            {
                sw.gameObject.SetActive(false);
                L("  Furniture_BenchSwitches 已停用");
            }

            // ---- 试剂架插座：从备份还原网格资产 ----
            string backup = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/backup_shelf_socket_20261228/Furniture_IslandShelf.asset";
            string cur = Application.dataPath + "/Scene/Test/Generated/Furniture_IslandShelf.asset";
            if (File.Exists(backup) && File.Exists(cur))
            {
                File.Copy(backup, cur, true);
                L("  Furniture_IslandShelf.asset 已从备份还原 (" + new FileInfo(cur).Length + " 字节)");
            }
            else L("  ⚠ 备份或目标缺失: backup=" + File.Exists(backup) + " cur=" + File.Exists(cur));

            AssetDatabase.Refresh();

            var shelf = FindMR("Furniture_IslandShelf");
            if (shelf != null)
            {
                var m = shelf.GetComponent<MeshFilter>().sharedMesh;
                L("  Furniture_IslandShelf mesh=" + m.name + " tris=" + (m.triangles.Length / 3) + " uv2范围 u=[" + F(m.uv2[0].x) + "]");
                // 打印 uv2 是否退化
                float u0 = 1e9f, u1 = -1e9f, v0 = 1e9f, v1 = -1e9f;
                foreach (var q in m.uv2) { u0 = Mathf.Min(u0, q.x); u1 = Mathf.Max(u1, q.x); v0 = Mathf.Min(v0, q.y); v1 = Mathf.Max(v1, q.y); }
                L("  uv2 u=[" + F(u0) + "," + F(u1) + "] v=[" + F(v0) + "," + F(v1) + "]");
            }

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[350] done -> " + LOG);
    }

    static MeshRenderer FindMR(string n)
    {
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            if (r.name == n) return r;
        return null;
    }

    // ================= 351 高精度烘焙（参数从 Temp/bsl2_hi.txt 读） =================
    [MenuItem("Tools/Art/BSL2/351 HighRes Bake")]
    static void HighResBake()
    {
        sb.Length = 0;
        L("== 351 highres bake " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_hi.txt";
            // 格式: bakeResolution,maxSize,antiAliasing
            float res = 200f; int maxSize = 4096; int aa = 16;
            if (File.Exists(argFile))
            {
                var p = File.ReadAllText(argFile).Trim().Split(',');
                if (p.Length >= 1) float.TryParse(p[0], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out res);
                if (p.Length >= 2) int.TryParse(p[1], out maxSize);
                if (p.Length >= 3) int.TryParse(p[2], out aa);
            }

            var ls = Lightmapping.lightingSettings;
            L("  当前 LightingSettings=" + (ls == null ? "null" : AssetDatabase.GetAssetPath(ls)));
            if (ls != null)
            {
                var so = new SerializedObject(ls);
                void Log(string n)
                {
                    var p = so.FindProperty(n);
                    L("    " + n + " = " + (p == null ? "<不存在>" : p.propertyType == SerializedPropertyType.Float ? p.floatValue.ToString("F2") : p.intValue.ToString()));
                }
                void SetF(string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; }
                void SetI(string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; }

                L("  改前：");
                foreach (var n in new[] { "m_BakeResolution", "m_LightmapMaxSize", "m_Padding", "m_LightmapCompression",
                    "m_AO", "m_PVRDirectSampleCount", "m_PVRSampleCount", "m_PVRBounces", "m_PVRDenoiserTypeDirect",
                    "m_PVRDenoiserTypeIndirect", "m_PVRFilteringMode", "m_BakeBackend" }) Log(n);

                SetF("m_BakeResolution", res);
                SetI("m_LightmapMaxSize", maxSize);
                SetI("m_Padding", 4);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ls);

                L("  改后：");
                foreach (var n in new[] { "m_BakeResolution", "m_LightmapMaxSize", "m_Padding" }) Log(n);
            }
            L("  当前图集数=" + LightmapSettings.lightmaps.Length);

            AssetDatabase.SaveAssets();
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            seenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested highres res=" + res.ToString("F0") + " max=" + maxSize + " " + DateTime.Now.ToString("s"));
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[351] done -> " + LOG);
    }

    // ================= 352 标签底板 uv2 指向箱体前壁纹素（薄片贴墙导致纹素无效） =================
    [MenuItem("Tools/Art/BSL2/352 Fix Label Plate UV2")]
    static void FixLabelPlateUV2()
    {
        sb.Length = 0;
        L("== 352 fix label plate uv2 " + DateTime.Now.ToString("s"));
        try
        {
            var r = FindMR("E53_Box_Body");
            if (r == null) { L("ERR 找不到 E53_Box_Body"); Flush(); return; }
            var mf = r.GetComponent<MeshFilter>();
            var src = mf.sharedMesh;
            var verts = src.vertices; var uv2 = src.uv2; var M = r.transform.localToWorldMatrix;

            List<int> plateTris = LargestComponent(src, 1, out Vector3 plateC);
            L("  底板 tris=" + (plateTris.Count / 3) + " 中心=" + plateC.ToString("F3"));

            List<int> wallTris = null; Vector3 wallC = Vector3.zero; float wallZ = 1e9f;
            var idx2 = src.GetIndices(2);
            int nt2 = idx2.Length / 3;
            var par = new int[nt2];
            for (int i = 0; i < nt2; i++) par[i] = i;
            int Fd(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
            var own = new Dictionary<int, int>();
            for (int t = 0; t < nt2; t++)
                for (int k = 0; k < 3; k++)
                {
                    int v = idx2[t * 3 + k];
                    if (own.TryGetValue(v, out int o)) { int ra = Fd(t), rb = Fd(o); if (ra != rb) par[ra] = rb; }
                    else own[v] = t;
                }
            var grp = new Dictionary<int, List<int>>();
            for (int t = 0; t < nt2; t++) { int rt = Fd(t); if (!grp.ContainsKey(rt)) grp[rt] = new List<int>(); grp[rt].Add(t); }
            foreach (var kv in grp)
            {
                var b = new Bounds(); bool first = true; float area = 0; Vector3 nsum = Vector3.zero;
                foreach (int t in kv.Value)
                {
                    Vector3 a = M.MultiplyPoint3x4(verts[idx2[t * 3]]), b2 = M.MultiplyPoint3x4(verts[idx2[t * 3 + 1]]), c2 = M.MultiplyPoint3x4(verts[idx2[t * 3 + 2]]);
                    Vector3 fn = Vector3.Cross(b2 - a, c2 - a);
                    area += fn.magnitude * 0.5f; nsum += fn;
                    if (first) { b = new Bounds(a, Vector3.zero); first = false; } else { b.Encapsulate(b2); b.Encapsulate(c2); }
                }
                if (area < 0.02f) continue;
                if (nsum.normalized.z > -0.9f) continue;
                if (b.size.x < 0.25f) continue;
                if (b.center.z < wallZ)
                {
                    wallZ = b.center.z; wallC = b.center; wallTris = new List<int>();
                    foreach (int t in kv.Value) { wallTris.Add(idx2[t * 3]); wallTris.Add(idx2[t * 3 + 1]); wallTris.Add(idx2[t * 3 + 2]); }
                }
            }
            if (wallTris == null) { L("ERR 找不到箱体前壁外表面"); Flush(); return; }
            L("  前壁 tris=" + (wallTris.Count / 3) + " 中心=" + wallC.ToString("F3"));

            Vector2 cen = Vector2.zero; int cn = 0;
            foreach (int v in wallTris) { cen += uv2[v]; cn++; }
            cen /= Mathf.Max(1, cn);
            L("  前壁 uv2 质心=(" + cen.x.ToString("F4", CultureInfo.InvariantCulture) + "," + cen.y.ToString("F4", CultureInfo.InvariantCulture) + ")");

            var mesh = UnityEngine.Object.Instantiate(src);
            mesh.name = "E53_Box_Body_labelfix";
            var nuv = new List<Vector2>(src.uv2);
            var pset = new HashSet<int>();
            foreach (int v in plateTris) pset.Add(v);
            foreach (int v in pset) nuv[v] = cen;
            mesh.SetUVs(1, nuv);
            mesh.UploadMeshData(false);

            const string path = "Assets/Scene/Test/Generated/E53_Box_Body_labelfix.asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            mf.sharedMesh = mesh;
            L("  新网格 " + path + " 顶点改写数=" + pset.Count);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[352] done -> " + LOG);
    }

    static List<int> LargestComponent(Mesh mesh, int sub, out Vector3 center)
    {
        var idxs = mesh.GetIndices(sub);
        int nt = idxs.Length / 3;
        var par = new int[nt];
        for (int i = 0; i < nt; i++) par[i] = i;
        int Fd(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
        var own = new Dictionary<int, int>();
        for (int t = 0; t < nt; t++)
            for (int k = 0; k < 3; k++)
            {
                int v = idxs[t * 3 + k];
                if (own.TryGetValue(v, out int o)) { int ra = Fd(t), rb = Fd(o); if (ra != rb) par[ra] = rb; }
                else own[v] = t;
            }
        var grp = new Dictionary<int, List<int>>();
        for (int t = 0; t < nt; t++) { int rt = Fd(t); if (!grp.ContainsKey(rt)) grp[rt] = new List<int>(); grp[rt].Add(t); }
        var verts = mesh.vertices;
        int best = -1; float bestA = -1f; Vector3 bc = Vector3.zero;
        foreach (var kv in grp)
        {
            float ar = 0; var b = new Bounds(); bool first = true;
            foreach (int t in kv.Value)
            {
                Vector3 a = verts[idxs[t * 3]], b2 = verts[idxs[t * 3 + 1]], c2 = verts[idxs[t * 3 + 2]];
                ar += Vector3.Cross(b2 - a, c2 - a).magnitude;
                if (first) { b = new Bounds(a, Vector3.zero); first = false; } else { b.Encapsulate(b2); b.Encapsulate(c2); }
            }
            if (ar > bestA) { bestA = ar; best = kv.Key; bc = b.center; }
        }
        center = bc;
        var res = new List<int>();
        foreach (int t in grp[best]) { res.Add(idxs[t * 3]); res.Add(idxs[t * 3 + 1]); res.Add(idxs[t * 3 + 2]); }
        return res;
    }

    // ================= 353 提亮标签底板材质（biohazard_orange，仅 E53 使用） =================
    [MenuItem("Tools/Art/BSL2/353 Brighten Label Plate Mat")]
    static void BrightenLabelPlate()
    {
        sb.Length = 0;
        L("== 353 brighten label plate material " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_lab.txt";
            float cr = 0.62f, cg = 0.36f, cb = 0.05f;
            if (File.Exists(argFile))
            {
                var p = File.ReadAllText(argFile).Trim().Split(',');
                if (p.Length >= 3)
                {
                    float.TryParse(p[0], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out cr);
                    float.TryParse(p[1], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out cg);
                    float.TryParse(p[2], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out cb);
                }
            }
            L(string.Format(CultureInfo.InvariantCulture, "  目标基色=({0:F3},{1:F3},{2:F3})", cr, cg, cb));
            var r = FindMR("E53_Box_Body");
            if (r == null) { L("ERR 找不到 E53_Box_Body"); Flush(); return; }
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null || !m.name.StartsWith("biohazard_orange", StringComparison.Ordinal)) continue;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(cr, cg, cb, 1f));
                if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(cr, cg, cb, 1f));
                EditorUtility.SetDirty(m);
                L("  [" + i + "] " + m.name + " -> " + new Color(cr, cg, cb, 1f).ToString("F3"));
            }
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[353] done -> " + LOG);
    }

    // ================= 354 导出材质全部属性（对比两个材质找差异） =================
    [MenuItem("Tools/Art/BSL2/354 Dump Material Props")]
    static void DumpMatProps()
    {
        sb.Length = 0;
        L("== 354 dump material props " + DateTime.Now.ToString("s"));
        try
        {
            var r = FindMR("E53_Box_Body");
            if (r == null) { L("ERR not found"); Flush(); return; }
            var mats = r.sharedMaterials;
            foreach (var m in mats)
            {
                if (m == null) continue;
                L("---- " + m.name + "  shader=" + m.shader.name + "  renderQueue=" + m.renderQueue);
                L("  keywords: " + string.Join(",", m.shaderKeywords));
                var so = new SerializedObject(m);
                var it = so.GetIterator();
                bool enter = true;
                while (it.NextVisible(enter))
                {
                    enter = false;
                    string n = it.name;
                    if (n.StartsWith("m_") || n == "Object" || n == "Prefab" || n == "GameObject") continue;
                    string v;
                    switch (it.propertyType)
                    {
                        case SerializedPropertyType.Float: v = it.floatValue.ToString("F3"); break;
                        case SerializedPropertyType.Integer: v = it.intValue.ToString(); break;
                        case SerializedPropertyType.Color: v = it.colorValue.ToString("F3"); break;
                        case SerializedPropertyType.Vector4: v = it.vector4Value.ToString("F3"); break;
                        case SerializedPropertyType.ObjectReference: v = it.objectReferenceValue == null ? "null" : it.objectReferenceValue.name; break;
                        case SerializedPropertyType.Enum: v = it.enumValueIndex.ToString(); break;
                        default: v = "<" + it.propertyType + ">"; break;
                    }
                    L("    " + n + " = " + v);
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[354] done -> " + LOG);
    }

    // ================= 355 标签材质交换测试（判定是材质问题还是几何/光图问题） =================
    [MenuItem("Tools/Art/BSL2/355 Label Material Swap Test")]
    static void LabelMatSwap()
    {
        sb.Length = 0;
        L("== 355 label material swap test " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var r = FindMR("E53_Box_Body");
            if (r == null) { L("ERR not found"); Flush(); return; }
            Vector3 c = r.bounds.center;
            Vector3 pos = new Vector3(-1.04f, 1.22f, -0.78f);
            var mats = r.sharedMaterials;
            var orig = mats[1];
            Shot("swap_A_current", pos, c, 38f, true);

            // 换成箱体黄色材质
            mats[1] = mats[2];
            r.sharedMaterials = mats;
            Shot("swap_B_yellow", pos, c, 38f, true);

            // 换成纯自发光材质
            var em = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            em.SetColor("_BaseColor", Color.black);
            em.SetColor("_EmissionColor", new Color(0.6f, 0.3f, 0.03f, 1f));
            em.EnableKeyword("_EMISSION");
            mats[1] = em;
            r.sharedMaterials = mats;
            Shot("swap_C_emissive", pos, c, 38f, true);

            // 还原
            mats[1] = orig;
            r.sharedMaterials = mats;
            L("  已还原 " + orig.name);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[355] done -> " + LOG);
    }

    // ================= 356 标签材质换成正常资产材质（biohazard_orange 渲染发黑） =================
    [MenuItem("Tools/Art/BSL2/356 Rebuild Label Material")]
    static void RebuildLabelMat()
    {
        sb.Length = 0;
        L("== 356 rebuild label material " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_lab.txt";
            float cr = 0.60f, cg = 0.34f, cb = 0.045f;
            if (File.Exists(argFile))
            {
                var p = File.ReadAllText(argFile).Trim().Split(',');
                if (p.Length >= 3)
                {
                    float.TryParse(p[0], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out cr);
                    float.TryParse(p[1], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out cg);
                    float.TryParse(p[2], System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out cb);
                }
            }
            var r = FindMR("E53_Box_Body");
            if (r == null) { L("ERR not found"); Flush(); return; }
            var mats = r.sharedMaterials;
            var src = mats[2];   // yellow__E_Island_Baked（渲染正常）
            L("  模板材质=" + src.name + " shader=" + src.shader.name);

            const string path = "Assets/Scene/Test/Generated/M_LabelOrange.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(src);
                AssetDatabase.CreateAsset(mat, path);
                L("  新建 " + path);
            }
            else
            {
                mat.shader = src.shader;
                mat.CopyPropertiesFromMaterial(src);
                L("  复用 " + path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(cr, cg, cb, 1f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(cr, cg, cb, 1f));
            if (mat.HasProperty("_EmissionColor")) { mat.SetColor("_EmissionColor", Color.black); mat.DisableKeyword("_EMISSION"); }
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();

            mats[1] = mat;
            r.sharedMaterials = mats;
            L("  slot1 -> " + mat.name + " 基色=" + new Color(cr, cg, cb, 1f).ToString("F3"));

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[356] done -> " + LOG);
    }
}
