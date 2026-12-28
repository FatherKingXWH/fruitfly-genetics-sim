using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;

// 232 导出悬浮面板候选三角形 + 全部活动渲染器包围盒（供离线正交投影图判定）
// 233 俯视正交渲染（候选三角形用洋红覆盖）
public static class Bsl2Diag232
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag232.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/diag232_20261228";
    const string JSON = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag232.json";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static MeshRenderer FindMR(string n)
    {
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            if (r.name == n) return r;
        return null;
    }

    // 候选判定：Lab_Fittings 的 sub 0/1/4，房间内部 y 1.0~1.95
    static bool IsCandidate(int sub, Vector3 cen)
    {
        if (sub != 0 && sub != 1 && sub != 4) return false;
        bool inside = Mathf.Abs(cen.x) < 5.6f && Mathf.Abs(cen.z) < 3.4f;
        return inside && cen.y > 1.0f && cen.y < 1.95f;
    }

    [MenuItem("Tools/Art/BSL2/232 Dump Panel Candidates")]
    static void Dump()
    {
        sb.Length = 0;
        L("== 232 dump panel candidates " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("Lab_Fittings");
            if (mr == null) { L("ERR Lab_Fittings not found"); Flush(); return; }
            var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices;
            var M = mr.transform.localToWorldMatrix;
            L("[OBJ] Lab_Fittings verts=" + verts.Length + " sub=" + mesh.subMeshCount + " bounds=" + mr.bounds.ToString("F2"));

            var jb = new StringBuilder();
            jb.Append("{\"cand\":[");
            bool first = true;
            int total = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var idx = mesh.GetIndices(s);
                int n = idx.Length / 3;
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                string mname = mat == null ? "null" : mat.name;
                int cnt = 0;
                var fmin = new Vector3(1e9f, 1e9f, 1e9f);
                var fmax = new Vector3(-1e9f, -1e9f, -1e9f);
                for (int t = 0; t < n; t++)
                {
                    Vector3 a = M.MultiplyPoint3x4(verts[idx[t * 3]]);
                    Vector3 b = M.MultiplyPoint3x4(verts[idx[t * 3 + 1]]);
                    Vector3 c = M.MultiplyPoint3x4(verts[idx[t * 3 + 2]]);
                    Vector3 cen = (a + b + c) / 3f;
                    if (!IsCandidate(s, cen)) continue;
                    cnt++; total++;
                    fmin = Vector3.Min(fmin, cen); fmax = Vector3.Max(fmax, cen);
                    if (!first) jb.Append(",");
                    first = false;
                    jb.Append("[" + s.ToString(CultureInfo.InvariantCulture) + ","
                        + F(a.x) + "," + F(a.y) + "," + F(a.z) + ","
                        + F(b.x) + "," + F(b.y) + "," + F(b.z) + ","
                        + F(c.x) + "," + F(c.y) + "," + F(c.z) + "]");
                }
                if (cnt > 0)
                    L("  [sub " + s + "] " + mname + " cand=" + cnt
                        + " min=" + fmin.ToString("F3") + " max=" + fmax.ToString("F3"));
            }
            jb.Append("],\"renderers\":[");
            int rc = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                if (b.size.x < 0.05f && b.size.y < 0.05f && b.size.z < 0.05f) continue;
                if (rc > 0) jb.Append(",");
                rc++;
                string mats = "";
                foreach (var m in r.sharedMaterials) mats += (m == null ? "null" : m.name) + "|";
                jb.Append("{\"n\":\"" + r.name.Replace("\"", "'") + "\",\"c\":[" + F(b.center.x) + "," + F(b.center.y) + "," + F(b.center.z)
                    + "],\"s\":[" + F(b.size.x) + "," + F(b.size.y) + "," + F(b.size.z) + "],\"m\":\"" + mats.Replace("\"", "'") + "\"}");
            }
            jb.Append("]}");
            File.WriteAllText(JSON, jb.ToString(), new UTF8Encoding(false));
            L("[CAND TOTAL] " + total + "  renderers=" + rc);
            L("[JSON] " + JSON);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[232] done -> " + LOG);
    }

    static string F(float v) { return v.ToString("F4", CultureInfo.InvariantCulture); }

    // ================= 325 灯盘面光源调亮度（只改强度，不改类型） =================
    [MenuItem("Tools/Art/BSL2/325 Panel Area Intensity")]
    static void PanelAreaIntensity()
    {
        sb.Length = 0;
        L("== 325 panel area intensity " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_paint.txt";
            float intensity = 4.0f;
            if (File.Exists(argFile)) float.TryParse(File.ReadAllText(argFile).Trim(), out intensity);
            int n = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (!l.name.StartsWith("BSL2_PanelLight", StringComparison.Ordinal)) continue;
                l.type = LightType.Area;
                l.intensity = intensity;
                l.shadows = LightShadows.None;
                n++;
            }
            L("  灯数=" + n + " intensity=" + intensity.ToString("F2"));

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested pInt " + intensity.ToString("F2") + " " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[325] done -> " + LOG);
    }


    // ================= 324 灯盘 Spot -> 矩形面光源（根本解）+ 重烘 =================
    [MenuItem("Tools/Art/BSL2/324 Panel Spot To Area")]
    static void PanelSpotToArea()
    {
        sb.Length = 0;
        L("== 324 panel spot to area " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_parea.txt";
            float w = 1.2f, h = 0.6f, intensity = 1.5f;
            if (File.Exists(argFile))
            {
                var parts = File.ReadAllText(argFile).Trim().Split(',');
                if (parts.Length >= 3) { float.TryParse(parts[0], out w); float.TryParse(parts[1], out h); float.TryParse(parts[2], out intensity); }
            }
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  参数 areaSize=({0:F2},{1:F2}) intensity={2:F3}", w, h, intensity));

            var root = GameObject.Find("Lights");
            int converted = 0;
            var spots = new List<Light>();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                if (l.name.StartsWith("BSL2_PanelLight", StringComparison.Ordinal)) spots.Add(l);

            foreach (var l in spots)
            {
                // 直接改类型，不销毁组件（销毁会引发空引用）
                l.type = LightType.Area;
                l.lightmapBakeType = LightmapBakeType.Baked;
                l.intensity = intensity;
                l.range = 10f;
                l.shadows = LightShadows.None;
                l.areaSize = new Vector2(w, h);
                converted++;
                if (converted <= 3)
                    L("  " + l.name + " -> Area pos=" + l.transform.position.ToString("F2")
                        + " rot=" + l.transform.eulerAngles.ToString("F0")
                        + " size=(" + w.ToString("F2") + "," + h.ToString("F2") + ") type=" + l.type);
            }
            L("  转换灯数=" + converted);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested panelArea " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[324] done -> " + LOG);
    }


    // ================= 323 灯盘灯收窄角度（消除墙顶 scallop）+ 重烘 =================
    [MenuItem("Tools/Art/BSL2/323 Panel Angle Narrow")]
    static void PanelAngleNarrow()
    {
        sb.Length = 0;
        L("== 323 panel angle narrow " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_panel.txt";
            float angle = 120f, intensity = 1.55f;
            if (File.Exists(argFile))
            {
                var parts = File.ReadAllText(argFile).Trim().Split(',');
                if (parts.Length >= 2) { float.TryParse(parts[0], out angle); float.TryParse(parts[1], out intensity); }
            }
            int n = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (!l.name.StartsWith("BSL2_PanelLight", StringComparison.Ordinal)) continue;
                if (n == 0) L("  " + l.name + " spotAngle " + l.spotAngle.ToString("F0") + " -> " + angle.ToString("F0")
                    + "  intensity " + l.intensity.ToString("F2") + " -> " + intensity.ToString("F2")
                    + "  innerSpot=" + l.innerSpotAngle.ToString("F0"));
                l.spotAngle = angle;
                l.intensity = intensity;
                n++;
            }
            L("  调整灯数=" + n);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested panel " + angle.ToString("F0") + " " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[323] done -> " + LOG);
    }


    // ================= 322 灯盘灯排查（波浪真凶假设） =================
    [MenuItem("Tools/Art/BSL2/322 Panel Lights Audit")]
    static void PanelLightsAudit()
    {
        sb.Length = 0;
        L("== 322 panel lights audit " + DateTime.Now.ToString("s"));
        try
        {
            var groups = new Dictionary<string, List<Light>>();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                string k = l.name;
                int idx = k.LastIndexOf('_');
                if (idx > 0 && int.TryParse(k.Substring(idx + 1), out int _)) k = k.Substring(0, idx);
                if (!groups.ContainsKey(k)) groups[k] = new List<Light>();
                groups[k].Add(l);
            }
            L("[灯光分组]");
            foreach (var kv in groups)
            {
                var g = kv.Value;
                L("  " + kv.Key + " x" + g.Count + " type=" + g[0].type + " mode=" + g[0].lightmapBakeType
                    + " intensity=" + g[0].intensity.ToString("F2") + " range=" + g[0].range.ToString("F2")
                    + " spotAngle=" + g[0].spotAngle.ToString("F0") + " shadows=" + g[0].shadows
                    + " cullingMask=" + g[0].cullingMask + " y=" + g[0].transform.position.y.ToString("F2"));
            }

            // BSL2_PanelLight 的 x/z 间距
            var panels = new List<Light>();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                if (l.name.StartsWith("BSL2_PanelLight", StringComparison.Ordinal)) panels.Add(l);
            if (panels.Count > 0)
            {
                var xs = new List<float>(); var zs = new List<float>();
                foreach (var l in panels) { xs.Add(l.transform.position.x); zs.Add(l.transform.position.z); }
                xs.Sort(); zs.Sort();
                var dxs = new List<float>(); var dzs = new List<float>();
                for (int i = 1; i < xs.Count; i++) { float d = xs[i] - xs[i - 1]; if (d > 0.05f) dxs.Add(d); }
                for (int i = 1; i < zs.Count; i++) { float d = zs[i] - zs[i - 1]; if (d > 0.05f) dzs.Add(d); }
                dxs.Sort(); dzs.Sort();
                L("  PanelLight x 间距: min=" + (dxs.Count > 0 ? dxs[0].ToString("F2") : "-") + " 中位=" + (dxs.Count > 0 ? dxs[dxs.Count / 2].ToString("F2") : "-") + " max=" + (dxs.Count > 0 ? dxs[dxs.Count - 1].ToString("F2") : "-"));
                L("  PanelLight z 间距: min=" + (dzs.Count > 0 ? dzs[0].ToString("F2") : "-") + " 中位=" + (dzs.Count > 0 ? dzs[dzs.Count / 2].ToString("F2") : "-") + " max=" + (dzs.Count > 0 ? dzs[dzs.Count - 1].ToString("F2") : "-"));
                L("  PanelLight 位置前 8: ");
                for (int i = 0; i < panels.Count && i < 8; i++)
                    L("     " + panels[i].name + " pos=" + panels[i].transform.position.ToString("F2") + " rot=" + panels[i].transform.eulerAngles.ToString("F0") + " enabled=" + panels[i].enabled);
            }
            L("  灯总数=" + UnityEngine.Object.FindObjectsOfType<Light>(true).Length);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[322] done -> " + LOG);
    }


    // ================= 321 决定性测试：光图 vs 三平面贴图 =================
    [MenuItem("Tools/Art/BSL2/321 Wall Cause Decisive")]
    static void WallCauseDecisive()
    {
        sb.Length = 0;
        L("== 321 wall cause decisive " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Shell_Walls");
            if (mr == null) { L("ERR Shell_Walls 未找到"); Flush(); return; }
            var mats = mr.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                L("  [" + i + "] " + m.name + " shader=" + m.shader.name
                    + " baseMap=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null ? m.GetTexture("_BaseMap").name : "null")
                    + " baseColor=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F3") : "-")
                    + " kw=" + string.Join(",", m.shaderKeywords));
                var so = new SerializedObject(m);
                var it = so.GetIterator();
                while (it.NextVisible(true))
                {
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue is Texture)
                        L("      tex " + it.propertyPath + " = " + it.objectReferenceValue.name);
                    else if (it.propertyType == SerializedPropertyType.Vector4 && it.propertyPath.ToLowerInvariant().Contains("scale"))
                        L("      " + it.propertyPath + " = " + it.vector4Value.ToString("F3"));
                }
            }

            var camPos = new Vector3(-1.0f, 2.2f, 3.5f);
            var lookAt = new Vector3(-1.0f, 2.6f, -3.95f);
            PerspShot("wc0_base", camPos, lookAt, 45f);

            // A) 关光图
            int olm = mr.lightmapIndex;
            mr.lightmapIndex = -1;
            PerspShot("wc1_noLM", camPos, lookAt, 45f);
            mr.lightmapIndex = olm;

            // B) 关贴图（baseMap=null）
            var m0 = mats[0];
            var tex = m0.HasProperty("_BaseMap") ? m0.GetTexture("_BaseMap") : null;
            if (tex != null)
            {
                m0.SetTexture("_BaseMap", null);
                PerspShot("wc2_noBaseMap", camPos, lookAt, 45f);
                m0.SetTexture("_BaseMap", tex);
            }

            // C) 换纯色材质（新建临时）
            var flat = new Material(m0);
            flat.name = "__flat";
            if (flat.HasProperty("_BaseMap")) flat.SetTexture("_BaseMap", null);
            if (flat.HasProperty("_BaseColor")) flat.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.8f, 1f));
            if (flat.HasProperty("_Smoothness")) flat.SetFloat("_Smoothness", 0f);
            var arr = (Material[])mats.Clone();
            arr[0] = flat;
            mr.sharedMaterials = arr;
            PerspShot("wc3_flatMat", camPos, lookAt, 45f);
            mr.sharedMaterials = mats;
            UnityEngine.Object.DestroyImmediate(flat);
            L("  结束，材质已恢复");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[321] done -> " + LOG);
    }


    // ================= 320 天花板瓷砖接缝排查 + 关投影 A/B =================
    [MenuItem("Tools/Art/BSL2/320 Ceiling Tiles AB")]
    static void CeilingTilesAB()
    {
        sb.Length = 0;
        L("== 320 ceiling tiles AB " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var ceil = FindMR("Shell_Ceiling");
            if (ceil == null) { L("ERR Shell_Ceiling 未找到"); Flush(); return; }
            var mesh = ceil.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices; var tris = mesh.triangles;
            var M = ceil.transform.localToWorldMatrix;
            L("  Shell_Ceiling 顶点=" + verts.Length + " 三角形=" + tris.Length / 3 + " bounds=" + ceil.bounds.ToString("F2"));

            // 统计三角形尺寸分布，推断瓷砖规格
            var sizes = new List<float>();
            var cx = new SortedSet<float>(); var cz = new SortedSet<float>();
            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 a = M.MultiplyPoint3x4(verts[tris[t]]);
                Vector3 b = M.MultiplyPoint3x4(verts[tris[t + 1]]);
                Vector3 c = M.MultiplyPoint3x4(verts[tris[t + 2]]);
                Vector3 cen = (a + b + c) / 3f;
                cx.Add(Mathf.Round(cen.x * 10f) / 10f);
                cz.Add(Mathf.Round(cen.z * 10f) / 10f);
                Vector3 e1 = b - a, e2 = c - a;
                sizes.Add(Mathf.Max(e1.magnitude, Mathf.Max(e2.magnitude, (c - b).magnitude)));
            }
            sizes.Sort();
            L("  三角形最大边: min=" + sizes[0].ToString("F3") + " 中位=" + sizes[sizes.Count / 2].ToString("F3") + " max=" + sizes[sizes.Count - 1].ToString("F3"));
            L("  三角形中心唯一 x(" + cx.Count + ") 前30: " + string.Join(" ", System.Linq.Enumerable.Take(cx, 30)));
            L("  三角形中心唯一 z(" + cz.Count + ") 前30: " + string.Join(" ", System.Linq.Enumerable.Take(cz, 30)));

            // 相邻中心间距 -> 瓷砖尺寸
            var xl = new List<float>(cx); var zl = new List<float>(cz);
            var dxs = new List<float>(); var dzs = new List<float>();
            for (int i = 1; i < xl.Count; i++) { float d = xl[i] - xl[i - 1]; if (d > 0.05f) dxs.Add(d); }
            for (int i = 1; i < zl.Count; i++) { float d = zl[i] - zl[i - 1]; if (d > 0.05f) dzs.Add(d); }
            dxs.Sort(); dzs.Sort();
            if (dxs.Count > 0) L("  x 方向相邻中心间距: min=" + dxs[0].ToString("F2") + " 中位=" + dxs[dxs.Count / 2].ToString("F2") + " max=" + dxs[dxs.Count - 1].ToString("F2"));
            if (dzs.Count > 0) L("  z 方向相邻中心间距: min=" + dzs[0].ToString("F2") + " 中位=" + dzs[dzs.Count / 2].ToString("F2") + " max=" + dzs[dzs.Count - 1].ToString("F2"));

            // A/B：关天花板投影后重烘
            var soR = new SerializedObject(ceil);
            var pc = soR.FindProperty("m_CastShadows");
            int origCast = pc != null ? pc.intValue : -1;
            L("  Shell_Ceiling castShadows 原=" + origCast);
            if (pc != null) { pc.intValue = 0; soR.ApplyModifiedPropertiesWithoutUndo(); }

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested noCeilShadow " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[320] done -> " + LOG);
    }


    // ================= 319 墙面几何结构排查 =================
    [MenuItem("Tools/Art/BSL2/319 Wall Geometry")]
    static void WallGeometry()
    {
        sb.Length = 0;
        L("== 319 wall geometry " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("Shell_Walls");
            var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices; var nrm = mesh.normals; var tris = mesh.triangles; var uv2 = mesh.uv2;
            var M = mr.transform.localToWorldMatrix;
            L("  顶点=" + verts.Length + " 三角形=" + tris.Length / 3 + " uv2=" + (uv2 == null ? "null" : uv2.Length.ToString()));
            L("  bounds=" + mr.bounds.ToString("F3"));

            // 1) 所有顶点的世界坐标，按 x/z 排序看分段
            var xs = new SortedSet<float>(); var ys = new SortedSet<float>(); var zs = new SortedSet<float>();
            foreach (var v in verts) { Vector3 w = M.MultiplyPoint3x4(v); xs.Add(Mathf.Round(w.x * 100f) / 100f); ys.Add(Mathf.Round(w.y * 100f) / 100f); zs.Add(Mathf.Round(w.z * 100f) / 100f); }
            L("  唯一 x 值(" + xs.Count + "): " + string.Join(" ", System.Linq.Enumerable.Take(xs, 40)));
            L("  唯一 y 值(" + ys.Count + "): " + string.Join(" ", ys));
            L("  唯一 z 值(" + zs.Count + "): " + string.Join(" ", System.Linq.Enumerable.Take(zs, 40)));

            // 2) 北墙（z≈-4.05）三角形的 x 范围分段
            L("  [北墙 z<-3.9 的三角形]");
            int cnt = 0;
            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 a = M.MultiplyPoint3x4(verts[tris[t]]);
                Vector3 b = M.MultiplyPoint3x4(verts[tris[t + 1]]);
                Vector3 c = M.MultiplyPoint3x4(verts[tris[t + 2]]);
                Vector3 cen = (a + b + c) / 3f;
                if (cen.z > -3.9f) continue;
                if (cnt++ >= 20) break;
                Vector3 n = M.MultiplyVector(nrm[tris[t]]).normalized;
                L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "    tri{0} x[{1:F2},{2:F2}] y[{3:F2},{4:F2}] z[{5:F3},{6:F3}] n=({7:F2},{8:F2},{9:F2}) uv2=({10:F4},{11:F4})",
                    t / 3, Mathf.Min(a.x, Mathf.Min(b.x, c.x)), Mathf.Max(a.x, Mathf.Max(b.x, c.x)),
                    Mathf.Min(a.y, Mathf.Min(b.y, c.y)), Mathf.Max(a.y, Mathf.Max(b.y, c.y)),
                    Mathf.Min(a.z, Mathf.Min(b.z, c.z)), Mathf.Max(a.z, Mathf.Max(b.z, c.z)),
                    n.x, n.y, n.z, uv2[tris[t]].x, uv2[tris[t]].y));
            }

            // 3) 北墙三角形面积分布（看是不是细分过的）
            var areas = new List<float>();
            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 a = M.MultiplyPoint3x4(verts[tris[t]]);
                Vector3 b = M.MultiplyPoint3x4(verts[tris[t + 1]]);
                Vector3 c = M.MultiplyPoint3x4(verts[tris[t + 2]]);
                Vector3 cen = (a + b + c) / 3f;
                if (cen.z > -3.9f) continue;
                areas.Add(Vector3.Cross(b - a, c - a).magnitude * 0.5f);
            }
            areas.Sort();
            L("  北墙三角形数=" + areas.Count + " 面积 min=" + areas[0].ToString("F3") + " 中位=" + areas[areas.Count / 2].ToString("F3") + " max=" + areas[areas.Count - 1].ToString("F3"));

            // 4) 墙面法线是否平整：统计朝内三角形法线偏离理想方向的角度
            var center = mr.bounds.center;
            int bad = 0;
            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 cen = M.MultiplyPoint3x4((verts[tris[t]] + verts[tris[t + 1]] + verts[tris[t + 2]]) / 3f);
                if (cen.z > -3.9f) continue;
                Vector3 n = M.MultiplyVector(nrm[tris[t]]).normalized;
                if (n.z < 0.95f) bad++;
            }
            L("  北墙法线 z<0.95 的三角形=" + bad);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[319] done -> " + LOG);
    }


    // ================= 318 每面墙一条通长面光源（彻底消除 scallop）+ 重烘 =================
    [MenuItem("Tools/Art/BSL2/318 Continuous Wash Rebake")]
    static void ContinuousWash()
    {
        sb.Length = 0;
        L("== 318 continuous wash rebake " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_cont.txt";
            float dist = 0.9f, y = 2.42f, intensity = 0.30f;
            if (File.Exists(argFile))
            {
                var parts = File.ReadAllText(argFile).Trim().Split(',');
                if (parts.Length >= 3)
                { float.TryParse(parts[0], out dist); float.TryParse(parts[1], out y); float.TryParse(parts[2], out intensity); }
            }
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  参数 dist={0:F2} y={1:F2} intensity={2:F3}", dist, y, intensity));

            var old = new List<GameObject>();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                if (l.name.StartsWith("LinearWash", StringComparison.Ordinal)) old.Add(l.gameObject);
            foreach (var g in old) UnityEngine.Object.DestroyImmediate(g);
            L("  删除旧 LinearWash=" + old.Count);

            var root = GameObject.Find("Lights");
            float xMin = -6.95f, xMax = 6.95f, zMin = -4.05f, zMax = 6.45f;
            var walls = new (string, Vector3 start, Vector3 end, float yaw)[]
            {
                ("N", new Vector3(xMin + dist, y, zMin + dist), new Vector3(xMax - dist, y, zMin + dist), 180f),
                ("S", new Vector3(xMin + dist, y, zMax - dist), new Vector3(xMax - dist, y, zMax - dist), 0f),
                ("W", new Vector3(xMin + dist, y, zMin + dist), new Vector3(xMin + dist, y, zMax - dist), 270f),
                ("E", new Vector3(xMax - dist, y, zMin + dist), new Vector3(xMax - dist, y, zMax - dist), 90f),
            };
            int made = 0;
            foreach (var w in walls)
            {
                float len = Vector3.Distance(w.start, w.end);
                Vector3 mid = (w.start + w.end) * 0.5f;
                var go = new GameObject("LinearWash_" + w.Item1);
                if (root != null) go.transform.SetParent(root.transform, true);
                go.transform.position = mid;
                go.transform.rotation = Quaternion.Euler(-8f, w.yaw, 0f);
                var nl = go.AddComponent<Light>();
                nl.type = LightType.Area;
                nl.lightmapBakeType = LightmapBakeType.Baked;
                nl.color = new Color(1f, 0.98f, 0.95f);
                nl.intensity = intensity;
                nl.range = 10f;
                nl.shadows = LightShadows.None;
                nl.areaSize = new Vector2(len, 0.45f);   // 通长，无间隙
                L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "    墙 {0}: 中心={1} 长度={2:F2}m 宽度={3:F2}m", w.Item1, mid.ToString("F2"), len, len));
                made++;
            }
            L("  新建通长面光源=" + made);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested continuous " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[318] done -> " + LOG);
    }


    // ================= 317 取消烘焙 + 恢复快速参数 =================
    [MenuItem("Tools/Art/BSL2/317 Cancel And Fast Params")]
    static void CancelAndFast()
    {
        sb.Length = 0;
        L("== 317 cancel and fast params " + DateTime.Now.ToString("s"));
        try
        {
            try { if (Lightmapping.isRunning) { Lightmapping.Cancel(); L("  已取消烘焙"); } else L("  没有正在运行的烘焙"); }
            catch (Exception ex) { L("  cancel err " + ex.Message); }
            EditorApplication.update -= LinTick;

            var ls = Lightmapping.lightingSettings;
            var so = new SerializedObject(ls);
            void SetI(string n, int v) { var p = so.FindProperty(n); if (p != null) { L("    " + n + " " + p.intValue + " -> " + v); p.intValue = v; } }
            void SetF(string n, float v) { var p = so.FindProperty(n); if (p != null) { L("    " + n + " " + p.floatValue.ToString("F3") + " -> " + v.ToString("F3")); p.floatValue = v; } }
            SetF("m_BakeResolution", 40f);
            SetI("m_LightmapMaxSize", 1024);
            SetI("m_PVRDirectSampleCount", 64);
            SetI("m_PVRSampleCount", 256);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ls);

            // 墙/顶 scaleInLightmap 恢复 1
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                if (r.name.IndexOf("Shell_Walls", StringComparison.OrdinalIgnoreCase) < 0
                 && r.name.IndexOf("Shell_Ceiling", StringComparison.OrdinalIgnoreCase) < 0
                 && r.name.IndexOf("Shell_Coves", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var soR = new SerializedObject(r);
                var p = soR.FindProperty("m_ScaleInLightmap");
                if (p == null) continue;
                p.floatValue = 1.0f;
                soR.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
            L("  墙/顶 scaleInLightmap 恢复 1.0");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[317] done -> " + LOG);
    }


    // ================= 316 按墙面均匀重排线性洗墙灯 + 重烘 =================
    // 房间实测：x[-6.95,6.95] y[0,3.21] z[-4.05,6.45]
    [MenuItem("Tools/Art/BSL2/316 Rebuild Wash Uniform")]
    static void RebuildWashUniform()
    {
        sb.Length = 0;
        L("== 316 rebuild wash uniform " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_washcfg.txt";
            float spacing = 1.0f, dist = 0.9f, y = 2.42f, overlap = 1.3f, intensity = 0.30f;
            if (File.Exists(argFile))
            {
                var parts = File.ReadAllText(argFile).Trim().Split(',');
                if (parts.Length >= 5)
                {
                    float.TryParse(parts[0], out spacing);
                    float.TryParse(parts[1], out dist);
                    float.TryParse(parts[2], out y);
                    float.TryParse(parts[3], out overlap);
                    float.TryParse(parts[4], out intensity);
                }
            }
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  参数 spacing={0:F2} dist={1:F2} y={2:F2} width={3:F2} intensity={4:F3}",
                spacing, dist, y, overlap, intensity));

            // 删掉旧 LinearWash
            var old = new List<GameObject>();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                if (l.name.StartsWith("LinearWash", StringComparison.Ordinal)) old.Add(l.gameObject);
            foreach (var g in old) UnityEngine.Object.DestroyImmediate(g);
            L("  删除旧 LinearWash=" + old.Count);

            var root = GameObject.Find("Lights");
            // 房间边界（Shell_Walls 实测）
            float xMin = -6.95f, xMax = 6.95f, zMin = -4.05f, zMax = 6.45f;
            // 墙面内缩 dist：灯位；沿墙从内缩后的角点到角点
            var walls = new (string, Vector3 start, Vector3 end, Vector3 inward, float yaw)[]
            {
                ("N", new Vector3(xMin + dist, y, zMin + dist), new Vector3(xMax - dist, y, zMin + dist), new Vector3(0, 0, 1), 180f),
                ("S", new Vector3(xMin + dist, y, zMax - dist), new Vector3(xMax - dist, y, zMax - dist), new Vector3(0, 0, -1), 0f),
                ("W", new Vector3(xMin + dist, y, zMin + dist), new Vector3(xMin + dist, y, zMax - dist), new Vector3(1, 0, 0), 270f),
                ("E", new Vector3(xMax - dist, y, zMin + dist), new Vector3(xMax - dist, y, zMax - dist), new Vector3(-1, 0, 0), 90f),
            };
            int made = 0;
            foreach (var w in walls)
            {
                float len = Vector3.Distance(w.start, w.end);
                int cnt = Mathf.Max(2, Mathf.RoundToInt(len / spacing) + 1);
                float realSpacing = len / (cnt - 1);
                L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "    墙 {0}: 长度={1:F2}m 灯数={2} 实际间距={3:F3}m", w.Item1, len, cnt, realSpacing));
                for (int i = 0; i < cnt; i++)
                {
                    Vector3 p = Vector3.Lerp(w.start, w.end, cnt == 1 ? 0f : (float)i / (cnt - 1));
                    var go = new GameObject("LinearWash_" + w.Item1 + "_" + i.ToString("D2"));
                    if (root != null) go.transform.SetParent(root.transform, true);
                    go.transform.position = p;
                    // 面光朝下略朝墙：绕 y 转 yaw，再绕 x 倾 -8 度（让光擦到天花上沿）
                    go.transform.rotation = Quaternion.Euler(-8f, w.yaw, 0f);
                    var nl = go.AddComponent<Light>();
                    nl.type = LightType.Area;
                    nl.lightmapBakeType = LightmapBakeType.Baked;
                    nl.color = new Color(1f, 0.98f, 0.95f);
                    nl.intensity = intensity;
                    nl.range = 10f;
                    nl.shadows = LightShadows.None;
                    nl.areaSize = new Vector2(overlap, 0.45f);
                    made++;
                }
            }
            L("  新建 LinearWash=" + made);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested uniform " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[316] done -> " + LOG);
    }


    // ================= 315 线性洗墙灯重叠（消除 scallop）+ 重烘 =================
    [MenuItem("Tools/Art/BSL2/315 Linear Wash Overlap")]
    static void LinearWashOverlap()
    {
        sb.Length = 0;
        L("== 315 linear wash overlap " + DateTime.Now.ToString("s"));
        try
        {
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_washw.txt";
            float width = 2.4f;
            if (File.Exists(argFile)) float.TryParse(File.ReadAllText(argFile).Trim(), out width);

            var lights = new List<Light>();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                if (l.name.StartsWith("LinearWash", StringComparison.Ordinal)) lights.Add(l);
            lights.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
            L("  LinearWash 数量=" + lights.Count + " 目标宽度=" + width.ToString("F2"));

            // 按墙面分组统计间距
            var byWall = new Dictionary<string, List<Light>>();
            foreach (var l in lights)
            {
                var e = l.transform.eulerAngles;
                string wall = Mathf.Abs(Mathf.Sin(e.y * Mathf.Deg2Rad)) > 0.5f ? "NS" : "EW";
                if (!byWall.ContainsKey(wall)) byWall[wall] = new List<Light>();
                byWall[wall].Add(l);
            }
            foreach (var kv in byWall)
            {
                var ls2 = kv.Value;
                ls2.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
                L("    墙 " + kv.Key + " 灯数=" + ls2.Count);
                for (int i = 1; i < ls2.Count; i++)
                {
                    float d = Vector3.Distance(ls2[i].transform.position, ls2[i - 1].transform.position);
                    if (i <= 3 || i == ls2.Count - 1) L("      间距 " + i + " = " + d.ToString("F3"));
                }
            }

            // 面积变大，按比例降强度保持总光通量
            float oldArea = 1.8f * 0.45f, newArea = width * 0.45f;
            float newIntensity = 0.45f * oldArea / newArea;
            int n = 0;
            foreach (var l in lights)
            {
                l.areaSize = new Vector2(width, 0.45f);
                l.intensity = newIntensity;
                n++;
            }
            L("  宽度 1.80 -> " + width.ToString("F2") + "  强度 0.45 -> " + newIntensity.ToString("F3") + "  灯数=" + n);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested overlap " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[315] done -> " + LOG);
    }


    // ================= 314 用户视角（SceneView 相机）渲染 =================
    [MenuItem("Tools/Art/BSL2/314 User View Shots")]
    static void UserViewShots()
    {
        sb.Length = 0;
        L("== 314 user view shots " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var sv = UnityEditor.SceneView.lastActiveSceneView;
            if (sv == null || sv.camera == null) { L("ERR no scene view"); Flush(); return; }
            var c = sv.camera;
            L("  sv cam pos=" + c.transform.position.ToString("F3") + " fwd=" + c.transform.forward.ToString("F3")
                + " fov=" + c.fieldOfView.ToString("F1") + " px=" + c.pixelWidth + "x" + c.pixelHeight);
            Vector3 pos = c.transform.position;
            Vector3 fwd = c.transform.forward;
            PerspShot("uv_sceneview", pos, pos + fwd, c.fieldOfView);

            // 固定几个「从高处斜视远处墙顶」的机位，覆盖四面墙
            var cams = new (string, Vector3, Vector3, float)[]
            {
                ("uv_east", new Vector3(-4.5f, 2.2f, 0.5f), new Vector3(6.9f, 2.6f, 0.8f), 45f),
                ("uv_west", new Vector3(4.5f, 2.2f, 0.5f), new Vector3(-6.9f, 2.6f, 0.8f), 45f),
                ("uv_north", new Vector3(-1.0f, 2.2f, 3.5f), new Vector3(-1.0f, 2.6f, -3.95f), 45f),
                ("uv_south", new Vector3(-1.0f, 2.2f, -2.5f), new Vector3(-1.0f, 2.6f, 3.95f), 45f),
                ("uv_ne_corner", new Vector3(-3.0f, 2.0f, 1.5f), new Vector3(6.9f, 2.7f, 3.95f), 40f),
                ("uv_nw_corner", new Vector3(3.0f, 2.0f, 1.5f), new Vector3(-6.9f, 2.7f, 3.95f), 40f),
            };
            foreach (var k in cams) PerspShot(k.Item1, k.Item2, k.Item3, k.Item4);
            L("  done");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[314] done -> " + LOG);
    }


    // ================= 313 变体3：提高墙/顶纹素密度试烘 =================
    [MenuItem("Tools/Art/BSL2/313 Variant3 Resolution")]
    static void Variant3Resolution()
    {
        sb.Length = 0;
        L("== 313 variant3 resolution " + DateTime.Now.ToString("s"));
        try
        {
            var ls = Lightmapping.lightingSettings;
            var so = new SerializedObject(ls);
            void SetI(string n, int v) { var p = so.FindProperty(n); if (p != null) { L("    " + n + " " + p.intValue + " -> " + v); p.intValue = v; } }
            void SetF(string n, float v) { var p = so.FindProperty(n); if (p != null) { L("    " + n + " " + p.floatValue.ToString("F3") + " -> " + v.ToString("F3")); p.floatValue = v; } }
            SetF("m_BakeResolution", 80f);
            SetI("m_LightmapMaxSize", 2048);
            // 采样降到中等以控制时间
            SetI("m_PVRDirectSampleCount", 64);
            SetI("m_PVRSampleCount", 256);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ls);

            // 墙/顶单独放大 Scale in Lightmap
            int boosted = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                if (r.name.IndexOf("Shell_Walls", StringComparison.OrdinalIgnoreCase) < 0
                 && r.name.IndexOf("Shell_Ceiling", StringComparison.OrdinalIgnoreCase) < 0
                 && r.name.IndexOf("Shell_Coves", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var soR = new SerializedObject(r);
                var p = soR.FindProperty("m_ScaleInLightmap");
                if (p == null) continue;
                L("    " + r.name + " scaleInLM " + p.floatValue.ToString("F2") + " -> 2.00");
                p.floatValue = 2.0f;
                soR.ApplyModifiedPropertiesWithoutUndo();
                boosted++;
            }
            L("  放大渲染器=" + boosted);
            AssetDatabase.SaveAssets();

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested v3 " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[313] done -> " + LOG);
    }


    // ================= 312 变体试烘（官方诊断法） =================
    // 变体：0=基线 / 1=Filtering None / 2=BackfaceTolerance 0 / 3=间接滤波半径 1 + 开降噪
    [MenuItem("Tools/Art/BSL2/312 Variant Bake")]
    static void VariantBake()
    {
        sb.Length = 0;
        L("== 312 variant bake " + DateTime.Now.ToString("s"));
        try
        {
            int variant = 0;
            var argFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_variant.txt";
            if (File.Exists(argFile)) int.TryParse(File.ReadAllText(argFile).Trim(), out variant);
            L("  variant=" + variant);

            var ls = Lightmapping.lightingSettings;
            var so = new SerializedObject(ls);
            void SetI(string n, int v) { var p = so.FindProperty(n); if (p != null) { L("    " + n + " " + p.intValue + " -> " + v); p.intValue = v; } else L("    (no " + n + ")"); }
            void SetF(string n, float v) { var p = so.FindProperty(n); if (p != null) { L("    " + n + " " + p.floatValue.ToString("F3") + " -> " + v.ToString("F3")); p.floatValue = v; } else L("    (no " + n + ")"); }

            if (variant == 1)
            {
                // Filtering = None（官方：把 Filtering 设为 None 以便调试）
                SetI("m_PVRFilteringMode", 0);
                SetI("m_FilterMode", 0);
            }
            else if (variant == 2)
            {
                // 先把 Filtering 恢复成 Auto，保证只改一个变量
                SetI("m_PVRFilteringMode", 1);
                SetI("m_FilterMode", 1);
                // Backface Tolerance = 0（纹素只在「只能看到背面」时才判无效）
                var lp = AssetDatabase.LoadAssetAtPath<LightmapParameters>("Assets/Settings/BSL2_LightmapParams.lighting");
                var soLp = new SerializedObject(lp);
                var pb = soLp.FindProperty("backFaceTolerance");
                if (pb != null) { L("    backFaceTolerance " + pb.floatValue.ToString("F3") + " -> 0.0"); pb.floatValue = 0f; }
                else L("    (no backFaceTolerance)");
                soLp.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(lp);
            }
            else if (variant == 3)
            {
                // 间接滤波半径 5 -> 1，并开启 OIDN 降噪（Indirect + Direct）
                SetI("m_PVRFilteringMode", 2);   // Advanced
                SetF("m_PVRFilteringGaussRadiusIndirect", 1f);
                SetF("m_PVRFilteringGaussRadiusDirect", 1f);
                SetF("m_PVRFilteringGaussRadiusAO", 1f);
                SetI("m_PVRDenoiserTypeDirect", 1);     // 1 = OpenImageDenoise
                SetI("m_PVRDenoiserTypeIndirect", 1);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ls);
            AssetDatabase.SaveAssets();

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested v" + variant + " " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[312] done -> " + LOG);
    }


    // ================= 311 Filtering / 纹素有效性 / 几何厚度盘点 =================
    [MenuItem("Tools/Art/BSL2/311 Filtering Validity Audit")]
    static void FilteringValidityAudit()
    {
        sb.Length = 0;
        L("== 311 filtering validity audit " + DateTime.Now.ToString("s"));
        try
        {
            // ---- A) Filtering 现状 ----
            var ls = Lightmapping.lightingSettings;
            L("[A] LightingSettings=" + (ls == null ? "null" : AssetDatabase.GetAssetPath(ls)));
            if (ls != null)
            {
                var so = new SerializedObject(ls);
                var it = so.GetIterator();
                while (it.NextVisible(true))
                {
                    string p = it.propertyPath;
                    if (p.IndexOf("Filter", StringComparison.OrdinalIgnoreCase) < 0
                     && p.IndexOf("Denois", StringComparison.OrdinalIgnoreCase) < 0
                     && p.IndexOf("Padding", StringComparison.OrdinalIgnoreCase) < 0
                     && p.IndexOf("Margin", StringComparison.OrdinalIgnoreCase) < 0
                     && p.IndexOf("Stitch", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    string v = it.propertyType == SerializedPropertyType.Float ? it.floatValue.ToString("F3")
                             : it.propertyType == SerializedPropertyType.Integer ? it.intValue.ToString()
                             : it.propertyType == SerializedPropertyType.Boolean ? it.boolValue.ToString()
                             : it.propertyType == SerializedPropertyType.Enum ? it.enumValueIndex.ToString()
                             : "(" + it.propertyType + ")";
                    L("    " + p + " = " + v);
                }
            }

            // ---- B) 墙体/天花/灯具：是否单面、有无厚度、lightmapScale、是否投影 ----
            L("[B] 关键几何（墙/顶/灯具/灯盘）");
            string[] keys = { "Shell_Walls", "Shell_Ceiling", "Shell_Coves", "Shell_LightPanels", "led_panel" };
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                bool hit = false;
                foreach (var k in keys) if (r.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { hit = true; break; }
                if (!hit) continue;
                var soR = new SerializedObject(r);
                var pScale = soR.FindProperty("m_ScaleInLightmap");
                var pCast = soR.FindProperty("m_CastShadows");
                var pContrib = soR.FindProperty("m_ContributeGI");
                var pRecvGI = soR.FindProperty("m_ReceiveGI");
                var mesh = r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
                int tris = mesh == null ? 0 : mesh.triangles.Length / 3;
                L("    " + r.name + " bounds c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2")
                    + " tris=" + tris
                    + " scaleInLM=" + (pScale == null ? "?" : pScale.floatValue.ToString("F2"))
                    + " castShadows=" + (pCast == null ? "?" : pCast.intValue.ToString())
                    + " contributeGI=" + (pContrib == null ? "?" : pContrib.boolValue.ToString())
                    + " receiveGI=" + (pRecvGI == null ? "?" : pRecvGI.intValue.ToString()));
                if (mesh != null) L("        uv2=" + (mesh.uv2 != null ? mesh.uv2.Length.ToString() : "null") + " sub=" + mesh.subMeshCount);
            }

            // ---- C) 光照贴图 Padding / UV 边距 ----

            // ---- D) 墙体法线是否朝内（室内）----
            var walls = FindMR("Shell_Walls");
            if (walls != null)
            {
                var mesh = walls.GetComponent<MeshFilter>().sharedMesh;
                var verts = mesh.vertices; var nrm = mesh.normals; var tris = mesh.triangles;
                var M = walls.transform.localToWorldMatrix;
                int inward = 0, outward = 0, other = 0;
                var center = walls.bounds.center;
                for (int t = 0; t < tris.Length; t += 3)
                {
                    Vector3 cen = M.MultiplyPoint3x4((verts[tris[t]] + verts[tris[t + 1]] + verts[tris[t + 2]]) / 3f);
                    Vector3 n = M.MultiplyVector(nrm[tris[t]]).normalized;
                    Vector3 toCenter = (center - cen); toCenter.y = 0f;
                    if (toCenter.sqrMagnitude < 1e-6f) { other++; continue; }
                    float d = Vector3.Dot(n, toCenter.normalized);
                    if (d > 0.5f) inward++; else if (d < -0.5f) outward++; else other++;
                }
                L("[D] Shell_Walls 三角形=" + tris.Length / 3 + " 法线朝内=" + inward + " 朝外=" + outward + " 其它=" + other);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[311] done -> " + LOG);
    }


    // ================= 310 按官方文档正确设置 LP 抗锯齿 + SSAO，并重烘 =================
    [MenuItem("Tools/Art/BSL2/310 Apply Official Props Rebake")]
    static void ApplyOfficialProps()
    {
        sb.Length = 0;
        L("== 310 apply official props rebake " + DateTime.Now.ToString("s"));
        try
        {
            // ---- A) LightmapParameters.antiAliasingSamples（无 m_ 前缀）----
            string lpPath = "Assets/Settings/BSL2_LightmapParams.lighting";
            var lp = AssetDatabase.LoadAssetAtPath<LightmapParameters>(lpPath);
            if (lp == null) { lp = new LightmapParameters(); AssetDatabase.CreateAsset(lp, lpPath); L("  created " + lpPath); }
            var soLp = new SerializedObject(lp);
            var pa = soLp.FindProperty("antiAliasingSamples");
            if (pa != null)
            {
                L("  antiAliasingSamples 原=" + pa.intValue + " -> 16");
                pa.intValue = 16;   // 4x4 超采样
            }
            else L("  ERR 找不到 antiAliasingSamples");
            var pb = soLp.FindProperty("blurRadius");
            if (pb != null) L("  blurRadius=" + pb.intValue);
            var pd = soLp.FindProperty("directLightQuality");
            if (pd != null) L("  directLightQuality=" + pd.intValue);
            soLp.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(lp);
            AssetDatabase.SaveAssets();
            L("  lp.antiAliasingSamples 现=" + lp.antiAliasingSamples);

            // ---- B) SSAO：真实路径 m_Settings.Intensity 等（子字段无 m_ 前缀）----
            var rd = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>("Assets/Settings/URP/URP_Renderer.asset");
            UnityEngine.Rendering.Universal.ScriptableRendererFeature ssao = null;
            foreach (var f in rd.rendererFeatures) if (f != null && f.GetType().Name.Contains("AmbientOcclusion")) ssao = f;
            if (ssao == null) { L("  ERR 没有 SSAO feature"); }
            else
            {
                var soF = new SerializedObject(ssao);
                void SetF(string path, float v)
                {
                    var p = soF.FindProperty(path);
                    if (p == null) { L("    (无 " + path + ")"); return; }
                    L("    " + path + " " + p.floatValue.ToString("F3") + " -> " + v.ToString("F3"));
                    p.floatValue = v;
                }
                void SetI(string path, int v)
                {
                    var p = soF.FindProperty(path);
                    if (p == null) { L("    (无 " + path + ")"); return; }
                    L("    " + path + " " + p.intValue + " -> " + v);
                    p.intValue = v;
                }
                void SetB(string path, bool v)
                {
                    var p = soF.FindProperty(path);
                    if (p == null) { L("    (无 " + path + ")"); return; }
                    L("    " + path + " " + p.boolValue + " -> " + v);
                    p.boolValue = v;
                }
                // 房间尺度 12m：Radius 需要放大到米级才有意义
                SetF("m_Settings.Intensity", 1.2f);
                SetF("m_Settings.Radius", 0.35f);
                SetF("m_Settings.DirectLightingStrength", 0.25f);
                SetF("m_Settings.Falloff", 60f);
                SetI("m_Settings.SampleCount", 12);
                SetI("m_Settings.Samples", 2);       // High
                SetI("m_Settings.BlurQuality", 2);
                SetI("m_Settings.NormalSamples", 2); // High
                SetB("m_Settings.Downsample", false);
                soF.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rd);
                AssetDatabase.SaveAssets();
                L("  SSAO 已按真实属性名设置");
            }

            // ---- C) 重烘（保持低分辨率快速验证）----
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            Lightmapping.lightingSettings = ls;
            var so4 = new SerializedObject(ls);
            void SetL(string n, int v) { var p = so4.FindProperty(n); if (p != null) p.intValue = v; }
            void SetLF(string n, float v) { var p = so4.FindProperty(n); if (p != null) p.floatValue = v; }
            SetLF("m_BakeResolution", 40f);
            SetL("m_LightmapMaxSize", 1024);
            so4.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ls);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[310] done -> " + LOG);
    }


    // ================= 308 新建资产替换法应用开关 uv2 =================
    [MenuItem("Tools/Art/BSL2/308 Switch New Asset Fix")]
    static void SwitchNewAssetFix()
    {
        sb.Length = 0;
        L("== 308 switch new asset fix " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_BenchSwitches");
            var mf = mr.GetComponent<MeshFilter>();
            var orig = mf.sharedMesh;
            var so = mr.lightmapScaleOffset;
            var verts = orig.vertices;
            var M = mr.transform.localToWorldMatrix;

            var swVerts = new HashSet<int>();
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                if (mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) < 0
                 && mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = orig.GetIndices(s);
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 cen = (M.MultiplyPoint3x4(verts[idx[t]]) + M.MultiplyPoint3x4(verts[idx[t + 1]]) + M.MultiplyPoint3x4(verts[idx[t + 2]])) / 3f;
                    if (NearSwitch(cen)) { swVerts.Add(idx[t]); swVerts.Add(idx[t + 1]); swVerts.Add(idx[t + 2]); }
                }
            }
            Vector2 clean = new Vector2(0.43954f, 0.98191f);
            L("  开关顶点=" + swVerts.Count + " clean=" + clean.ToString("F5"));

            var mB = UnityEngine.Object.Instantiate(orig);
            mB.name = "Furniture_BenchSwitches_v2";
            var uv = (Vector2[])orig.uv2.Clone();
            foreach (var vi in swVerts) uv[vi] = clean;
            mB.uv2 = uv;
            mB.UploadMeshData(false);

            string p = "Assets/Scene/Test/Generated/Furniture_BenchSwitches_v2.asset";
            var oldAsset = AssetDatabase.LoadAssetAtPath<Mesh>(p);
            if (oldAsset != null) AssetDatabase.DeleteAsset(p);
            AssetDatabase.CreateAsset(mB, p);
            AssetDatabase.SaveAssets();
            mf.sharedMesh = mB;
            L("  新资产=" + p + " MeshFilter 已切换");

            PerspShot("v2_n1", new Vector3(0.250f, 1.14f, -3.432f), new Vector3(0.250f, 1.110f, -3.882f), 30f);
            PerspShot("v2_n2", new Vector3(1.450f, 1.14f, -3.432f), new Vector3(1.450f, 1.110f, -3.882f), 30f);
            PerspShot("v2_n3", new Vector3(2.050f, 1.14f, -3.432f), new Vector3(2.050f, 1.110f, -3.882f), 30f);
            PerspShot("v2_s1", new Vector3(-4.500f, 1.14f, 3.432f), new Vector3(-4.500f, 1.110f, 3.882f), 30f);
            PerspShot("v2_s2", new Vector3(0.950f, 1.14f, 3.432f), new Vector3(0.950f, 1.110f, 3.882f), 30f);
            PerspShot("v2_s3", new Vector3(1.550f, 1.14f, 3.432f), new Vector3(1.550f, 1.110f, 3.882f), 30f);
            PerspShot("v2_wide_n", new Vector3(1.4f, 1.45f, -2.2f), new Vector3(1.4f, 1.10f, -3.9f), 55f);
            PerspShot("v2_wide_s", new Vector3(0.9f, 1.45f, 2.2f), new Vector3(0.9f, 1.10f, 3.9f), 55f);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[308] done -> " + LOG);
    }


    // ================= 307 应用实验台开关 uv2 修正（保存） =================
    [MenuItem("Tools/Art/BSL2/307 Apply Switch UV Fix")]
    static void ApplySwitchUvFix()
    {
        sb.Length = 0;
        L("== 307 apply switch uv fix " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_BenchSwitches");
            var mf = mr.GetComponent<MeshFilter>();
            var orig = mf.sharedMesh;
            var so = mr.lightmapScaleOffset;
            var verts = orig.vertices;
            var M = mr.transform.localToWorldMatrix;

            var swVerts = new HashSet<int>();
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                if (mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) < 0
                 && mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = orig.GetIndices(s);
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 cen = (M.MultiplyPoint3x4(verts[idx[t]]) + M.MultiplyPoint3x4(verts[idx[t + 1]]) + M.MultiplyPoint3x4(verts[idx[t + 2]])) / 3f;
                    if (NearSwitch(cen)) { swVerts.Add(idx[t]); swVerts.Add(idx[t + 1]); swVerts.Add(idx[t + 2]); }
                }
            }
            Vector2 clean = new Vector2(0.43954f, 0.98191f);
            L("  开关顶点=" + swVerts.Count + " clean uv2=" + clean.ToString("F5")
                + " -> lmuv=" + new Vector2(clean.x * so.x + so.z, clean.y * so.y + so.w).ToString("F5"));

            var mB = UnityEngine.Object.Instantiate(orig);
            mB.name = "Furniture_BenchSwitches";
            var uv = (Vector2[])orig.uv2.Clone();
            foreach (var vi in swVerts) uv[vi] = clean;
            mB.uv2 = uv;
            mB.UploadMeshData(false);
            EditorUtility.CopySerialized(mB, orig);
            UnityEngine.Object.DestroyImmediate(mB);
            EditorUtility.SetDirty(orig);
            AssetDatabase.SaveAssets();
            L("  已写回 Furniture_BenchSwitches.asset");

            PerspShot("fin_n1", new Vector3(0.250f, 1.14f, -3.432f), new Vector3(0.250f, 1.110f, -3.882f), 30f);
            PerspShot("fin_n2", new Vector3(1.450f, 1.14f, -3.432f), new Vector3(1.450f, 1.110f, -3.882f), 30f);
            PerspShot("fin_n3", new Vector3(2.050f, 1.14f, -3.432f), new Vector3(2.050f, 1.110f, -3.882f), 30f);
            PerspShot("fin_s1", new Vector3(-4.500f, 1.14f, 3.432f), new Vector3(-4.500f, 1.110f, 3.882f), 30f);
            PerspShot("fin_s2", new Vector3(0.950f, 1.14f, 3.432f), new Vector3(0.950f, 1.110f, 3.882f), 30f);
            PerspShot("fin_s3", new Vector3(1.550f, 1.14f, 3.432f), new Vector3(1.550f, 1.110f, 3.882f), 30f);
            PerspShot("fin_wide_n", new Vector3(1.4f, 1.45f, -2.2f), new Vector3(1.4f, 1.10f, -3.9f), 55f);
            PerspShot("fin_wide_s", new Vector3(0.9f, 1.45f, 2.2f), new Vector3(0.9f, 1.10f, 3.9f), 55f);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[307] done -> " + LOG);
    }


    // ================= 306 实验台开关 uv2 三值 A/B =================
    [MenuItem("Tools/Art/BSL2/306 Switch UV AB")]
    static void SwitchUvAB()
    {
        sb.Length = 0;
        L("== 306 switch uv AB " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_BenchSwitches");
            var mf = mr.GetComponent<MeshFilter>();
            var orig = mf.sharedMesh;
            var so = mr.lightmapScaleOffset;
            var verts = orig.vertices;
            var M = mr.transform.localToWorldMatrix;

            var camPos = new Vector3(1.450f, 1.14f, -3.432f);
            var lookAt = new Vector3(1.450f, 1.110f, -3.882f);
            PerspShot("u0_current", camPos, lookAt, 30f);

            // 收集开关顶点（按 NearSwitch）
            var swVerts = new HashSet<int>();
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                if (mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) < 0
                 && mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = orig.GetIndices(s);
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 cen = (M.MultiplyPoint3x4(verts[idx[t]]) + M.MultiplyPoint3x4(verts[idx[t + 1]]) + M.MultiplyPoint3x4(verts[idx[t + 2]])) / 3f;
                    if (NearSwitch(cen)) { swVerts.Add(idx[t]); swVerts.Add(idx[t + 1]); swVerts.Add(idx[t + 2]); }
                }
            }
            L("  开关顶点=" + swVerts.Count);

            // 三个方案：整体同点 / 底板亮面板暗 / 都用 p75
            var variants = new (string, Vector2 w, Vector2 g)[]
            {
                ("A_both_p75",  new Vector2(0.43954f, 0.98191f), new Vector2(0.43954f, 0.98191f)),
                ("B_w75_g55",   new Vector2(0.43954f, 0.98191f), new Vector2(0.28024f, 0.39403f)),
                ("C_both_p90",  new Vector2(0.43954f, 0.98191f), new Vector2(0.43954f, 0.98191f)),
            };
            foreach (var v in variants)
            {
                var mB = UnityEngine.Object.Instantiate(orig);
                mB.name = orig.name + "_t";
                var uv = (Vector2[])orig.uv2.Clone();
                foreach (var vi in swVerts) uv[vi] = v.Item2;
                mB.uv2 = uv;
                mB.UploadMeshData(false);
                mf.sharedMesh = mB;
                PerspShot("u_" + v.Item1, camPos, lookAt, 30f);
                mf.sharedMesh = orig;
                UnityEngine.Object.DestroyImmediate(mB);
            }
            L("  结束");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[306] done -> " + LOG);
    }


    // ================= 305 重选实验台开关干净纹素（更亮） =================
    [MenuItem("Tools/Art/BSL2/305 Reselect Switch Texel")]
    static void ReselectSwitchTexel()
    {
        sb.Length = 0;
        L("== 305 reselect switch texel " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("Furniture_BenchSwitches");
            if (mr == null) { L("ERR Furniture_BenchSwitches 未找到"); Flush(); return; }
            var so = mr.lightmapScaleOffset;
            var lms = LightmapSettings.lightmaps;
            string lmPath = AssetDatabase.GetAssetPath(lms[mr.lightmapIndex].lightmapColor);
            var imp = AssetImporter.GetAtPath(lmPath) as TextureImporter;
            bool was = imp.isReadable;
            if (!was) { imp.isReadable = true; imp.SaveAndReimport(); }
            var ltex = AssetDatabase.LoadAssetAtPath<Texture2D>(lmPath);
            L("  lightmap=" + lmPath + " so=" + so);

            // 在整张光图里找「中性 + 亮度接近目标」的点，亮度目标取场景里白墙典型值
            var cands = new List<(float dev, float lum, float u2, float v2)>();
            for (int iy = 0; iy < 500; iy++)
                for (int ix = 0; ix < 500; ix++)
                {
                    float lu = Mathf.Lerp(0.02f, 0.98f, ix / 499f);
                    float lv = Mathf.Lerp(0.02f, 0.98f, iy / 499f);
                    Color c = ltex.GetPixelBilinear(lu, lv);
                    float sum = c.r + c.g + c.b;
                    if (sum < 0.30f) continue;
                    float cr = c.r / sum, cg = c.g / sum, cb = c.b / sum;
                    float dev = Mathf.Max(Mathf.Abs(cr - 0.3190f), Mathf.Max(Mathf.Abs(cg - 0.3333f), Mathf.Abs(cb - 0.3477f)));
                    if (dev > 0.006f) continue;
                    cands.Add((dev, sum, (lu - so.z) / so.x, (lv - so.w) / so.y));
                }
            if (!was) { imp.isReadable = false; imp.SaveAndReimport(); }
            if (cands.Count == 0) { L("ERR 无中性候选"); Flush(); return; }
            var lums = new List<float>(); foreach (var x in cands) lums.Add(x.lum);
            lums.Sort();
            L("  中性候选=" + cands.Count + " 亮度范围[" + lums[0].ToString("F3") + "," + lums[lums.Count - 1].ToString("F3") + "]");
            for (int p = 10; p <= 90; p += 10)
                L("    p" + p + " = " + lums[(int)(lums.Count * p / 100f)].ToString("F3"));

            // 底板（白）用 p75 附近；面板（灰）用 p55 附近（比底板略暗，保持层次）
            float tW = lums[(int)(lums.Count * 0.75f)], tG = lums[(int)(lums.Count * 0.55f)];
            var pickW = cands[0]; float best = 1e9f;
            foreach (var x in cands) { float sc = Mathf.Abs(x.lum - tW); if (sc < best) { best = sc; pickW = x; } }
            var pickG = cands[0]; best = 1e9f;
            foreach (var x in cands) { float sc = Mathf.Abs(x.lum - tG); if (sc < best) { best = sc; pickG = x; } }
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  底板 uv2=({0:F5},{1:F5}) lum={2:F3} dev={3:F4}", pickW.u2, pickW.v2, pickW.lum, pickW.dev));
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  面板 uv2=({0:F5},{1:F5}) lum={2:F3} dev={3:F4}", pickG.u2, pickG.v2, pickG.lum, pickG.dev));
            L("  PICKW=" + pickW.u2.ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," + pickW.v2.ToString("F5", System.Globalization.CultureInfo.InvariantCulture));
            L("  PICKG=" + pickG.u2.ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," + pickG.v2.ToString("F5", System.Globalization.CultureInfo.InvariantCulture));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[305] done -> " + LOG);
    }


    // ================= 304 拆分实验台开关 + 脏阴影修正 =================
    // 6 组开关（sub1 housing_grey，0.130x0.040x0.005）+ 底板（sub0 housing_white，0.169x0.080x0.009）
    static readonly Vector3[] SW_CENTERS =
    {
        new Vector3(0.250f, 1.110f, -3.882f), new Vector3(1.450f, 1.110f, -3.882f), new Vector3(2.050f, 1.110f, -3.882f),
        new Vector3(-4.500f, 1.110f, 3.882f), new Vector3(0.950f, 1.110f, 3.882f), new Vector3(1.550f, 1.110f, 3.882f),
    };

    static bool NearSwitch(Vector3 cen)
    {
        if (cen.y < 1.05f || cen.y > 1.18f) return false;
        foreach (var c in SW_CENTERS)
            if (Mathf.Abs(cen.x - c.x) < 0.11f && Mathf.Abs(cen.z - c.z) < 0.02f) return true;
        return false;
    }

    [MenuItem("Tools/Art/BSL2/304 Split Bench Switches")]
    static void SplitBenchSwitches()
    {
        sb.Length = 0;
        L("== 304 split bench switches " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_Benches");
            if (mr == null) { L("ERR Furniture_Benches 未找到"); Flush(); return; }
            var mf = mr.GetComponent<MeshFilter>();
            var orig = mf.sharedMesh;
            var verts = orig.vertices;
            var M = mr.transform.localToWorldMatrix;
            var so = mr.lightmapScaleOffset;

            var mA = UnityEngine.Object.Instantiate(orig); mA.name = "Furniture_Benches_noSwitches";
            var mB = UnityEngine.Object.Instantiate(orig); mB.name = "Furniture_BenchSwitches";
            int moved = 0;
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                bool target = mat != null && (mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) >= 0
                                           || mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) >= 0);
                var idx = orig.GetIndices(s);
                var keep = new List<int>(); var rem = new List<int>();
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 cen = (M.MultiplyPoint3x4(verts[idx[t]]) + M.MultiplyPoint3x4(verts[idx[t + 1]]) + M.MultiplyPoint3x4(verts[idx[t + 2]])) / 3f;
                    bool hit = target && NearSwitch(cen);
                    var dst = hit ? rem : keep;
                    dst.Add(idx[t]); dst.Add(idx[t + 1]); dst.Add(idx[t + 2]);
                    if (hit) moved++;
                }
                mA.SetTriangles(keep, s, false);
                mB.SetTriangles(rem, s, false);
                if (rem.Count > 0) L("  sub " + s + " " + mat.name + " moved=" + rem.Count / 3 + " kept=" + keep.Count / 3);
            }
            L("  拆出三角形=" + moved);
            if (moved == 0) { L("ERR 没有拆出任何三角形"); Flush(); return; }

            // ---- 脏阴影修正：把这批顶点的 uv2 全部指向同一个干净纹素 ----
            // 先在拆出的三角形原 uv2 范围内找一个中性、亮度适中的点
            var lms = LightmapSettings.lightmaps;
            string lmPath = AssetDatabase.GetAssetPath(lms[mr.lightmapIndex].lightmapColor);
            var imp = AssetImporter.GetAtPath(lmPath) as TextureImporter;
            bool was = imp.isReadable;
            if (!was) { imp.isReadable = true; imp.SaveAndReimport(); }
            var ltex = AssetDatabase.LoadAssetAtPath<Texture2D>(lmPath);
            L("  lightmap=" + lmPath + " " + ltex.width + "x" + ltex.height + " so=" + so);

            var swVerts = new HashSet<int>();
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                if (mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) < 0
                 && mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = orig.GetIndices(s);
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 cen = (M.MultiplyPoint3x4(verts[idx[t]]) + M.MultiplyPoint3x4(verts[idx[t + 1]]) + M.MultiplyPoint3x4(verts[idx[t + 2]])) / 3f;
                    if (NearSwitch(cen)) { swVerts.Add(idx[t]); swVerts.Add(idx[t + 1]); swVerts.Add(idx[t + 2]); }
                }
            }
            var us = new List<float>(); var vs = new List<float>();
            foreach (var vi in swVerts) { us.Add(orig.uv2[vi].x); vs.Add(orig.uv2[vi].y); }
            us.Sort(); vs.Sort();
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  开关顶点=" + swVerts.Count + " uv2范围 u[{0:F4},{1:F4}] v[{2:F4},{3:F4}]", us[0], us[us.Count - 1], vs[0], vs[vs.Count - 1]));

            var cands = new List<(float dev, float lum, float u2, float v2)>();
            for (int iy = 0; iy < 400; iy++)
                for (int ix = 0; ix < 400; ix++)
                {
                    float u2 = Mathf.Lerp(us[0], us[us.Count - 1], ix / 399f);
                    float v2 = Mathf.Lerp(vs[0], vs[vs.Count - 1], iy / 399f);
                    float lu = u2 * so.x + so.z, lv = v2 * so.y + so.w;
                    if (lu < 0.005f || lu > 0.995f || lv < 0.005f || lv > 0.995f) continue;
                    Color c = ltex.GetPixelBilinear(lu, lv);
                    float sum = c.r + c.g + c.b;
                    if (sum < 0.30f) continue;
                    float cr = c.r / sum, cg = c.g / sum, cb = c.b / sum;
                    float dev = Mathf.Max(Mathf.Abs(cr - 0.3190f), Mathf.Max(Mathf.Abs(cg - 0.3333f), Mathf.Abs(cb - 0.3477f)));
                    cands.Add((dev, sum, u2, v2));
                }
            if (!was) { imp.isReadable = false; imp.SaveAndReimport(); }
            if (cands.Count == 0) { L("ERR 光图无候选"); Flush(); return; }
            var lums = new List<float>(); foreach (var x in cands) lums.Add(x.lum);
            lums.Sort();
            float p40 = lums[(int)(lums.Count * 0.40f)], p70 = lums[(int)(lums.Count * 0.70f)];
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  候选=" + cands.Count + " 亮度 p40={0:F3} p70={1:F3}", p40, p70));
            // 面板底板（白）用 p70 附近，面板（灰）用 p40 附近
            var pickW = cands[0]; float best = 1e9f;
            foreach (var x in cands) { if (x.lum < p70 * 0.9f || x.lum > p70 * 1.15f) continue; if (x.dev < best) { best = x.dev; pickW = x; } }
            var pickG = cands[0]; best = 1e9f;
            foreach (var x in cands) { if (x.lum < p40 * 0.9f || x.lum > p40 * 1.15f) continue; if (x.dev < best) { best = x.dev; pickG = x; } }
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  底板 clean uv2=({0:F5},{1:F5}) lum={2:F3} dev={3:F4}", pickW.u2, pickW.v2, pickW.lum, pickW.dev));
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  面板 clean uv2=({0:F5},{1:F5}) lum={2:F3} dev={3:F4}", pickG.u2, pickG.v2, pickG.lum, pickG.dev));

            var uvB = (Vector2[])orig.uv2.Clone();
            // 底板 sub0 用 pickW，面板 sub1 用 pickG
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                bool isW = mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isG = mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isW && !isG) continue;
                var idx = orig.GetIndices(s);
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 cen = (M.MultiplyPoint3x4(verts[idx[t]]) + M.MultiplyPoint3x4(verts[idx[t + 1]]) + M.MultiplyPoint3x4(verts[idx[t + 2]])) / 3f;
                    if (!NearSwitch(cen)) continue;
                    Vector2 q = isW ? new Vector2(pickW.u2, pickW.v2) : new Vector2(pickG.u2, pickG.v2);
                    uvB[idx[t]] = q; uvB[idx[t + 1]] = q; uvB[idx[t + 2]] = q;
                }
            }
            mB.uv2 = uvB;
            mB.UploadMeshData(false);

            string pA = "Assets/Scene/Test/Generated/Furniture_Benches_noSwitches.asset";
            string pB = "Assets/Scene/Test/Generated/Furniture_BenchSwitches.asset";
            AssetDatabase.CreateAsset(mA, pA);
            AssetDatabase.CreateAsset(mB, pB);
            AssetDatabase.SaveAssets();
            L("  资产: " + pA + " / " + pB);

            // ---- 新对象 ----
            var old = GameObject.Find("Furniture_BenchSwitches");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var go = new GameObject("Furniture_BenchSwitches");
            go.transform.SetParent(mr.transform.parent, false);
            go.transform.localPosition = mr.transform.localPosition;
            go.transform.localRotation = mr.transform.localRotation;
            go.transform.localScale = mr.transform.localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mB;
            var r2 = go.AddComponent<MeshRenderer>();
            r2.sharedMaterials = mr.sharedMaterials;
            r2.lightmapIndex = mr.lightmapIndex;
            r2.lightmapScaleOffset = mr.lightmapScaleOffset;
            r2.lightProbeUsage = mr.lightProbeUsage;
            r2.reflectionProbeUsage = mr.reflectionProbeUsage;
            r2.shadowCastingMode = mr.shadowCastingMode;
            r2.receiveShadows = mr.receiveShadows;
            r2.allowOcclusionWhenDynamic = mr.allowOcclusionWhenDynamic;
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(go, UnityEditor.StaticEditorFlags.BatchingStatic
                | UnityEditor.StaticEditorFlags.OccluderStatic | UnityEditor.StaticEditorFlags.OccludeeStatic
                | UnityEditor.StaticEditorFlags.ContributeGI | UnityEditor.StaticEditorFlags.ReflectionProbeStatic);
            go.layer = mr.gameObject.layer;
            mf.sharedMesh = mA;

            // 渲染验证
            PerspShot("sp_n1", new Vector3(0.250f, 1.14f, -3.432f), new Vector3(0.250f, 1.110f, -3.882f), 30f);
            PerspShot("sp_n2", new Vector3(1.450f, 1.14f, -3.432f), new Vector3(1.450f, 1.110f, -3.882f), 30f);
            PerspShot("sp_s1", new Vector3(-4.500f, 1.14f, 3.432f), new Vector3(-4.500f, 1.110f, 3.882f), 30f);
            PerspShot("sp_s2", new Vector3(0.950f, 1.14f, 3.432f), new Vector3(0.950f, 1.110f, 3.882f), 30f);
            PerspShot("sp_wide_n", new Vector3(1.4f, 1.45f, -2.2f), new Vector3(1.4f, 1.10f, -3.9f), 55f);
            PerspShot("sp_wide_s", new Vector3(0.9f, 1.45f, 2.2f), new Vector3(0.9f, 1.10f, 3.9f), 55f);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[304] done -> " + LOG);
    }


    // ================= 303 开关现状渲染 + 脏阴影确认 =================
    [MenuItem("Tools/Art/BSL2/303 Bench Switch Shots")]
    static void BenchSwitchShots()
    {
        sb.Length = 0;
        L("== 303 bench switch shots " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            // 6 组开关中心（sub1 簇）
            // 开关面板朝房间内侧：z=-3.88 的朝 +z，z=+3.88 的朝 -z
            var centers = new (string, Vector3, Vector3)[]
            {
                ("n1", new Vector3(0.250f, 1.110f, -3.882f), new Vector3(0f, 0f, 1f)),
                ("n2", new Vector3(1.450f, 1.110f, -3.882f), new Vector3(0f, 0f, 1f)),
                ("n3", new Vector3(2.050f, 1.110f, -3.882f), new Vector3(0f, 0f, 1f)),
                ("s1", new Vector3(-4.500f, 1.110f, 3.882f), new Vector3(0f, 0f, -1f)),
                ("s2", new Vector3(0.950f, 1.110f, 3.882f), new Vector3(0f, 0f, -1f)),
                ("s3", new Vector3(1.550f, 1.110f, 3.882f), new Vector3(0f, 0f, -1f)),
            };
            foreach (var c in centers)
                PerspShot("sw_" + c.Item1, c.Item2 + c.Item3 * 0.45f + new Vector3(0f, 0.03f, 0f), c.Item2, 30f);
            // 宽景
            PerspShot("sw_wide_n", new Vector3(1.4f, 1.45f, -2.2f), new Vector3(1.4f, 1.10f, -3.9f), 55f);
            PerspShot("sw_wide_s", new Vector3(0.9f, 1.45f, 2.2f), new Vector3(0.9f, 1.10f, 3.9f), 55f);
            L("  done");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[303] done -> " + LOG);
    }


    // ================= 302 Furniture_Benches 开关定位 =================
    [MenuItem("Tools/Art/BSL2/302 Locate Bench Switches")]
    static void LocateBenchSwitches()
    {
        sb.Length = 0;
        L("== 302 locate bench switches " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_Benches");
            var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices; var uv2 = mesh.uv2;
            var M = mr.transform.localToWorldMatrix;
            var so = mr.lightmapScaleOffset;

            // 开关特征：housing_grey(sub1) 里尺寸约 0.12x0.04 的小面板。
            // 用「三角形中心按 x 聚类 + y 在 0.95~1.20」找出所有候选
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                if (mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) < 0
                 && mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = mesh.GetIndices(s);
                // 按 (x 桶 5cm, y 桶 5cm, z 桶 5cm) 聚类
                var clusters = new Dictionary<string, (Vector3 mn, Vector3 mx, int n)>();
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(verts[idx[t]]);
                    Vector3 b = M.MultiplyPoint3x4(verts[idx[t + 1]]);
                    Vector3 c = M.MultiplyPoint3x4(verts[idx[t + 2]]);
                    Vector3 cen = (a + b + c) / 3f;
                    if (cen.y < 0.95f || cen.y > 1.25f) continue;
                    string key = Mathf.RoundToInt(cen.x / 0.25f) + "_" + Mathf.RoundToInt(cen.z / 0.25f);
                    if (!clusters.ContainsKey(key)) clusters[key] = (cen, cen, 0);
                    var e = clusters[key];
                    clusters[key] = (Vector3.Min(Vector3.Min(e.mn, a), c), Vector3.Max(Vector3.Max(e.mx, a), c), e.n + 1);
                }
                L("  [sub " + s + "] " + mat.name + " y0.95~1.25 簇数=" + clusters.Count);
                var keys = new List<string>(clusters.Keys); keys.Sort();
                foreach (var k in keys)
                {
                    var e = clusters[k];
                    Vector3 sz = e.mx - e.mn;
                    // 开关特征：x 或 z 方向约 0.1~0.2，且 y 方向很薄
                    bool looksLikeSocket = (sz.x > 0.06f && sz.x < 0.35f) && sz.y < 0.12f;
                    if (!looksLikeSocket) continue;
                    L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "     簇 {0}: tris={1} min=({2:F3},{3:F3},{4:F3}) max=({5:F3},{6:F3},{7:F3}) size=({8:F3},{9:F3},{10:F3})",
                        k, e.n, e.mn.x, e.mn.y, e.mn.z, e.mx.x, e.mx.y, e.mx.z, sz.x, sz.y, sz.z));
                }
            }
            L("  so=" + so + " lm=" + mr.lightmapIndex);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[302] done -> " + LOG);
    }


    // ================= 301 水槽/门框不锈钢哑光（已保存） =================
    [MenuItem("Tools/Art/BSL2/301 Sink Door Steel Matte")]
    static void SinkDoorMatte()
    {
        sb.Length = 0;
        L("== 301 sink door steel matte " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            // (对象名, 要处理的槽位, 新材质资产名)
            var jobs = new (string obj, int[] slots, string mat)[]
            {
                ("E60_Sink_Basin", new[] { 1, 2 }, "Assets/Scene/Test/Generated/M_SinkSteel_Matte.mat"),
                ("Door_Anteroom_Lab_Frame", new[] { 1 }, "Assets/Scene/Test/Generated/M_DoorSteel_Matte.mat"),
            };
            foreach (var j in jobs)
            {
                var mr = FindMR(j.obj);
                if (mr == null) { L("  (skip " + j.obj + " 未找到)"); continue; }
                var mats = mr.sharedMaterials;
                var replaced = (Material[])mats.Clone();
                foreach (var i in j.slots)
                {
                    if (i >= mats.Length) continue;
                    var m = mats[i];
                    if (m == null) continue;
                    L("  " + j.obj + " [" + i + "] " + m.name
                        + " metal=" + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F3") : "-")
                        + " smooth=" + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F3") : "-"));
                    var dup = AssetDatabase.LoadAssetAtPath<Material>(j.mat);
                    if (dup == null) { dup = new Material(m); AssetDatabase.CreateAsset(dup, j.mat); L("     created " + j.mat); }
                    else dup.CopyPropertiesFromMaterial(m);
                    if (dup.HasProperty("_Metallic")) dup.SetFloat("_Metallic", 0.25f);
                    if (dup.HasProperty("_Smoothness")) dup.SetFloat("_Smoothness", 0.22f);
                    if (dup.HasProperty("_Glossiness")) dup.SetFloat("_Glossiness", 0.22f);
                    EditorUtility.SetDirty(dup);
                    replaced[i] = dup;
                    L("     -> 换成 " + dup.name + " metal=0.25 smooth=0.22");
                }
                mr.sharedMaterials = replaced;
                EditorUtility.SetDirty(mr);
            }
            AssetDatabase.SaveAssets();

            // 渲染验证
            var b1 = FindMR("E60_Sink_Basin");
            if (b1 != null)
            {
                Vector3 c = b1.bounds.center;
                PerspShot("sd_sink", c + new Vector3(0f, 0.2f, -1.3f), c + new Vector3(0f, 0.0f, 0f), 50f);
                PerspShot("sd_sink2", c + new Vector3(-0.7f, 0.5f, -1.1f), c + new Vector3(0f, 0.0f, 0f), 45f);
            }
            var d1 = FindMR("Door_Anteroom_Lab_Frame");
            if (d1 != null)
            {
                Vector3 c = d1.bounds.center;
                PerspShot("sd_door", c + new Vector3(-1.6f, 0.3f, 0.0f), c + new Vector3(0f, 0.0f, 0f), 55f);
                PerspShot("sd_door2", c + new Vector3(1.6f, 0.3f, 0.0f), c + new Vector3(0f, 0.0f, 0f), 55f);
            }

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[301] done -> " + LOG);
    }


    // ================= 300 三个待处理对象盘点 =================
    [MenuItem("Tools/Art/BSL2/300 Audit Three Targets")]
    static void AuditThree()
    {
        sb.Length = 0;
        L("== 300 audit three targets " + DateTime.Now.ToString("s"));
        try
        {
            // ---- A) E60_Sink_Basin / Door_Anteroom_Lab_Frame 的材质 ----
            foreach (var nm in new[] { "E60_Sink_Basin", "Door_Anteroom_Lab_Frame" })
            {
                var r = FindMR(nm);
                if (r == null) { L("[A] (未找到 " + nm + ")"); continue; }
                L("[A] " + nm + " bounds c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2")
                    + " lm=" + r.lightmapIndex + " mats=" + r.sharedMaterials.Length);
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                {
                    var m = r.sharedMaterials[i];
                    if (m == null) { L("    [" + i + "] NULL"); continue; }
                    L("    [" + i + "] " + m.name + " shader=" + m.shader.name
                        + " metal=" + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F3") : "-")
                        + " smooth=" + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F3") : "-")
                        + " gloss=" + (m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness").ToString("F3") : "-"));
                }
            }

            // ---- B) Furniture_Benches 上的开关（插座）定位 ----
            var fb = FindMR("Furniture_Benches");
            if (fb == null) { L("[B] ERR Furniture_Benches 未找到"); }
            else
            {
                var mesh = fb.GetComponent<MeshFilter>().sharedMesh;
                var verts = mesh.vertices; var uv2 = mesh.uv2;
                var M = fb.transform.localToWorldMatrix;
                L("[B] Furniture_Benches bounds c=" + fb.bounds.center.ToString("F2") + " s=" + fb.bounds.size.ToString("F2")
                    + " lm=" + fb.lightmapIndex + " so=" + fb.lightmapScaleOffset + " sub=" + mesh.subMeshCount);
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var mat = s < fb.sharedMaterials.Length ? fb.sharedMaterials[s] : null;
                    var idx = mesh.GetIndices(s);
                    if (idx.Length == 0) continue;
                    // 只看插座特征：尺寸 ~0.12x0.04、位于台面以上
                    var mn = new Vector3(1e9f, 1e9f, 1e9f); var mx = new Vector3(-1e9f, -1e9f, -1e9f);
                    for (int t = 0; t < idx.Length; t++)
                    { Vector3 w = M.MultiplyPoint3x4(verts[idx[t]]); mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w); }
                    L("    [sub " + s + "] " + (mat == null ? "NULL" : mat.name) + " tris=" + idx.Length / 3
                        + " min=" + mn.ToString("F3") + " max=" + mx.ToString("F3"));
                    if (mat != null)
                        L("        metal=" + (mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic").ToString("F3") : "-")
                            + " smooth=" + (mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness").ToString("F3") : "-"));
                }
            }

            // ---- C) 场景里所有名字含 Socket/Switch/Outlet/Power 的渲染器 ----
            L("[C] 名称匹配 Socket/Switch/Outlet/Power/Plug:");
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                string lo = r.name.ToLowerInvariant();
                if (lo.Contains("socket") || lo.Contains("switch") || lo.Contains("outlet") || lo.Contains("power") || lo.Contains("plug"))
                    L("    " + r.name + " active=" + r.gameObject.activeInHierarchy + " c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2"));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[300] done -> " + LOG);
    }


    // ================= 299 应用 sub1 修正（保存） =================
    [MenuItem("Tools/Art/BSL2/299 Apply Sub1 Fix")]
    static void ApplySub1Fix()
    {
        sb.Length = 0;
        L("== 299 apply sub1 fix " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            var mf = mr.GetComponent<MeshFilter>();
            var orig = mf.sharedMesh;
            var so = mr.lightmapScaleOffset;
            Vector2 clean = new Vector2(0.72519f, 0.81296f);

            var mB = UnityEngine.Object.Instantiate(orig);
            mB.name = "Furniture_IslandShelf";
            var uv = (Vector2[])orig.uv2.Clone();
            var idx = orig.GetIndices(1);
            for (int t = 0; t < idx.Length; t++) uv[idx[t]] = clean;
            mB.uv2 = uv;
            mB.UploadMeshData(false);
            EditorUtility.CopySerialized(mB, orig);
            UnityEngine.Object.DestroyImmediate(mB);
            EditorUtility.SetDirty(orig);
            AssetDatabase.SaveAssets();
            L("  sub1 顶点改写=" + idx.Length + " clean uv2=" + clean.ToString("F5")
                + " -> lmuv=" + new Vector2(clean.x * so.x + so.z, clean.y * so.y + so.w).ToString("F5"));

            var cams = new (string, Vector3, Vector3, float)[]
            {
                ("front", new Vector3(-0.55f, 1.02f, -0.62f), new Vector3(-0.55f, 1.01f, -0.15f), 30f),
                ("front2", new Vector3(-0.75f, 1.10f, -0.70f), new Vector3(-0.55f, 1.01f, -0.15f), 35f),
                ("back", new Vector3(-0.55f, 1.02f, 0.52f), new Vector3(-0.55f, 1.01f, 0.05f), 30f),
                ("back2", new Vector3(-0.75f, 1.10f, 0.60f), new Vector3(-0.55f, 1.01f, 0.05f), 35f),
                ("user", new Vector3(-0.35f, 1.62f, -1.75f), new Vector3(-1.30f, 1.05f, 0.00f), 55f),
                ("sock2", new Vector3(-1.75f, 1.02f, -0.62f), new Vector3(-1.75f, 1.01f, -0.15f), 30f),
                ("sock3", new Vector3(0.65f, 1.02f, -0.62f), new Vector3(0.65f, 1.01f, -0.15f), 30f),
                ("sock4", new Vector3(-2.75f, 1.02f, -0.62f), new Vector3(-2.75f, 1.01f, -0.15f), 30f),
            };
            foreach (var c in cams) PerspShot("fin_" + c.Item1, c.Item2, c.Item3, c.Item4);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[299] done -> " + LOG);
    }


    // ================= 298 重新加载场景恢复材质 =================
    [MenuItem("Tools/Art/BSL2/298 Reload Scene")]
    static void ReloadScene()
    {
        sb.Length = 0;
        L("== 298 reload scene " + DateTime.Now.ToString("s"));
        try
        {
            var scene = SceneManager.GetActiveScene();
            string path = scene.path;
            L("  path=" + path);
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var mr = FindMR("Furniture_IslandShelf");
            if (mr != null)
            {
                var names = new List<string>();
                foreach (var m in mr.sharedMaterials) names.Add(m == null ? "NULL" : m.name);
                L("  Furniture_IslandShelf 材质: " + string.Join(" | ", names));
            }
            else L("  (Furniture_IslandShelf 未找到)");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[298] done -> " + LOG);
    }


    // ================= 297 sub1 单独 A/B + 背面插座三角形定位 =================
    [MenuItem("Tools/Art/BSL2/297 Sub1 Only AB")]
    static void Sub1OnlyAB()
    {
        sb.Length = 0;
        L("== 297 sub1 only AB " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            var mf = mr.GetComponent<MeshFilter>();
            var orig = mf.sharedMesh;
            var verts = orig.vertices;
            var M = mr.transform.localToWorldMatrix;
            var so = mr.lightmapScaleOffset;

            // 定位 sub1 里靠近背面（z>0.02）的三角形，并统计 uv2 现状
            var idx = orig.GetIndices(1);
            int backCnt = 0;
            var uvSet = new SortedDictionary<string, int>();
            for (int t = 0; t < idx.Length; t += 3)
            {
                Vector3 cen = (M.MultiplyPoint3x4(verts[idx[t]]) + M.MultiplyPoint3x4(verts[idx[t + 1]]) + M.MultiplyPoint3x4(verts[idx[t + 2]])) / 3f;
                if (cen.z < 0.02f) continue;
                backCnt++;
                Vector2 q = orig.uv2[idx[t]];
                string k = q.x.ToString("F2") + "," + q.y.ToString("F2");
                if (!uvSet.ContainsKey(k)) uvSet[k] = 0;
                uvSet[k]++;
            }
            L("  sub1 背面三角形=" + backCnt + " uv2 簇数=" + uvSet.Count);
            int shown = 0;
            foreach (var kv in uvSet) { if (shown++ >= 15) break; L("     uv2(" + kv.Key + ") x" + kv.Value); }

            var camPos = new Vector3(-0.55f, 1.02f, 0.52f);
            var lookAt = new Vector3(-0.55f, 1.01f, 0.05f);
            PerspShot("m0_base", camPos, lookAt, 30f);

            Vector2 clean = new Vector2(0.72519f, 0.81296f);
            var mB = UnityEngine.Object.Instantiate(orig);
            mB.name = orig.name + "_t";
            var uv = (Vector2[])orig.uv2.Clone();
            for (int t = 0; t < idx.Length; t++) uv[idx[t]] = clean;
            mB.uv2 = uv;
            mB.UploadMeshData(false);
            mf.sharedMesh = mB;
            PerspShot("m1_sub1clean", camPos, lookAt, 30f);
            PerspShot("m1_front", new Vector3(-0.55f, 1.02f, -0.62f), new Vector3(-0.55f, 1.01f, -0.15f), 30f);
            mf.sharedMesh = orig;
            UnityEngine.Object.DestroyImmediate(mB);
            L("  结束");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[297] done -> " + LOG);
    }


    // ================= 296 Lightmap UV 通道与顶点共享检查 =================
    [MenuItem("Tools/Art/BSL2/296 Lightmap UV Channel")]
    static void LightmapUvChannel()
    {
        sb.Length = 0;
        L("== 296 lightmap uv channel " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("Furniture_IslandShelf");
            var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
            L("  mesh=" + mesh.name + " vertexCount=" + mesh.vertexCount + " subMeshCount=" + mesh.subMeshCount);
            for (int ch = 0; ch < 8; ch++)
            {
                var l = new List<Vector2>();
                mesh.GetUVs(ch, l);
                if (l.Count > 0) L("    uv" + ch + " count=" + l.Count);
            }
            // lightmap UV channel（Unity 2022 内部属性）
            var so = new SerializedObject(mesh);
            foreach (var n in new[] { "m_LightmapUV", "m_UV2", "m_UV3" })
            {
                var pr = so.FindProperty(n);
                L("    " + n + " = " + (pr == null ? "null" : (pr.propertyType == SerializedPropertyType.Integer ? pr.intValue.ToString() : pr.arraySize.ToString())));
            }
            // 各 sub 顶点是否共享
            var used = new Dictionary<int, List<int>>();
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var idx = mesh.GetIndices(s);
                var set = new HashSet<int>();
                for (int t = 0; t < idx.Length; t++) set.Add(idx[t]);
                L("    sub " + s + " 索引数=" + idx.Length + " 唯一顶点=" + set.Count);
                foreach (var v in set) { if (!used.ContainsKey(v)) used[v] = new List<int>(); used[v].Add(s); }
            }
            int shared = 0;
            var sample = new List<string>();
            foreach (var kv in used)
                if (kv.Value.Count > 1) { shared++; if (sample.Count < 10) sample.Add(kv.Key + ":" + string.Join(",", kv.Value)); }
            L("    被多个 sub 共享的顶点=" + shared + "  例: " + string.Join("  ", sample));

            // sub1 三角形顶点 uv2 现状
            var uv2 = mesh.uv2;
            var i1 = mesh.GetIndices(1);
            L("    sub1 前 9 个顶点 uv2: " + uv2[i1[0]].ToString("F5") + " " + uv2[i1[1]].ToString("F5") + " " + uv2[i1[2]].ToString("F5")
                + " | " + uv2[i1[3]].ToString("F5") + " " + uv2[i1[4]].ToString("F5") + " " + uv2[i1[5]].ToString("F5"));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[296] done -> " + LOG);
    }


    // ================= 295 背面黑晕逐项 A/B =================
    [MenuItem("Tools/Art/BSL2/295 Back Halo Source AB")]
    static void BackHaloSourceAB()
    {
        sb.Length = 0;
        L("== 295 back halo source AB " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            var camPos = new Vector3(-0.55f, 1.02f, 0.52f);
            var lookAt = new Vector3(-0.55f, 1.01f, 0.05f);
            PerspShot("k0_base", camPos, lookAt, 30f);

            // A) 关该对象光图
            int olm = mr.lightmapIndex;
            mr.lightmapIndex = -1;
            PerspShot("k1_noLM", camPos, lookAt, 30f);
            mr.lightmapIndex = olm;

            // B) 关探针
            var rp = UnityEngine.Object.FindObjectOfType<ReflectionProbe>();
            float oi = rp.intensity; rp.intensity = 0f;
            PerspShot("k2_noProbe", camPos, lookAt, 30f);
            rp.intensity = oi;

            // C) 关所有实时灯
            var lights = UnityEngine.Object.FindObjectsOfType<Light>(true);
            var en = new List<bool>();
            foreach (var l in lights) { en.Add(l.enabled); l.enabled = false; }
            PerspShot("k3_noLights", camPos, lookAt, 30f);
            for (int i = 0; i < lights.Length; i++) lights[i].enabled = en[i];

            // D) 隐藏该对象 -> 看黑晕是否跟着消失
            mr.enabled = false;
            PerspShot("k4_hideObj", camPos, lookAt, 30f);
            mr.enabled = true;

            // E) 逐 sub 关掉（换成一个空材质）
            for (int s = 0; s < mr.sharedMaterials.Length; s++)
            {
                var mat = mr.sharedMaterials[s];
                if (mat == null) continue;
                var arr = (Material[])mr.sharedMaterials.Clone();
                arr[s] = null;
                mr.sharedMaterials = arr;
                PerspShot("k5_noSub" + s, camPos, lookAt, 30f);
                mr.sharedMaterials = (Material[])arr.Clone();
                for (int k = 0; k < arr.Length; k++) arr[k] = null;
            }
            L("  结束（材质槽未恢复，见日志）");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[295] done -> " + LOG);
    }


    // ================= 294 背面：扫描 sub7 全部三角形并定位黑晕带 =================
    [MenuItem("Tools/Art/BSL2/294 Sub7 Full Scan")]
    static void Sub7FullScan()
    {
        sb.Length = 0;
        L("== 294 sub7 full scan " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("Furniture_IslandShelf");
            var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices; var uv2 = mesh.uv2;
            var M = mr.transform.localToWorldMatrix;
            int s7 = -1;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat != null && mat.name.IndexOf("cab_white", StringComparison.OrdinalIgnoreCase) >= 0) { s7 = s; break; }
            }
            var idx = mesh.GetIndices(s7);
            L("  sub7 三角形=" + idx.Length / 3);
            // 按 (y 层, z 层) 统计三角形数量与 uv2 是否 clean
            var grid = new SortedDictionary<string, (int n, int dirty)>();
            for (int t = 0; t < idx.Length; t += 3)
            {
                Vector3 a = M.MultiplyPoint3x4(verts[idx[t]]);
                Vector3 b = M.MultiplyPoint3x4(verts[idx[t + 1]]);
                Vector3 c = M.MultiplyPoint3x4(verts[idx[t + 2]]);
                Vector3 cen = (a + b + c) / 3f;
                string key = "y" + (Mathf.RoundToInt(cen.y / 0.05f) * 0.05f).ToString("F2")
                           + " z" + (Mathf.RoundToInt(cen.z / 0.05f) * 0.05f).ToString("F2");
                Vector2 q = uv2[idx[t]];
                bool clean = Mathf.Abs(q.x - 0.72519f) < 0.001f && Mathf.Abs(q.y - 0.81296f) < 0.001f;
                if (!grid.ContainsKey(key)) grid[key] = (0, 0);
                var e = grid[key];
                grid[key] = (e.n + 1, e.dirty + (clean ? 0 : 1));
            }
            foreach (var kv in grid)
                L("    " + kv.Key + "  tris=" + kv.Value.n + " dirty=" + kv.Value.dirty);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[294] done -> " + LOG);
    }


    // ================= 293 sub0/sub1 全量 uv2 A/B（背面黑晕） =================
    [MenuItem("Tools/Art/BSL2/293 Sub01 Full UV AB")]
    static void Sub01FullAB()
    {
        sb.Length = 0;
        L("== 293 sub01 full uv AB " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            var mf = mr.GetComponent<MeshFilter>();
            var orig = mf.sharedMesh;
            var M = mr.transform.localToWorldMatrix;
            var verts = orig.vertices;

            // 统计 sub0/sub1 的三角形世界范围
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                if (mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) < 0
                 && mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = orig.GetIndices(s);
                var mn = new Vector3(1e9f, 1e9f, 1e9f); var mx = new Vector3(-1e9f, -1e9f, -1e9f);
                for (int t = 0; t < idx.Length; t++)
                { Vector3 w = M.MultiplyPoint3x4(verts[idx[t]]); mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w); }
                L("  sub " + s + " " + mat.name + " 范围 min=" + mn.ToString("F3") + " max=" + mx.ToString("F3"));
            }

            var camPos = new Vector3(-0.55f, 1.02f, 0.52f);
            var lookAt = new Vector3(-0.55f, 1.01f, 0.05f);
            PerspShot("b0_orig", camPos, lookAt, 30f);

            Vector2 clean = new Vector2(0.72519f, 0.81296f);
            var mB = UnityEngine.Object.Instantiate(orig);
            mB.name = orig.name + "_t";
            var uv = (Vector2[])orig.uv2.Clone();
            int n = 0;
            for (int s = 0; s < mB.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                if (mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) < 0
                 && mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = mB.GetIndices(s);
                for (int t = 0; t < idx.Length; t++) { uv[idx[t]] = clean; n++; }
            }
            mB.uv2 = uv;
            mB.UploadMeshData(false);
            L("  改写顶点=" + n);
            mf.sharedMesh = mB;
            PerspShot("b1_sub01clean", camPos, lookAt, 30f);
            mf.sharedMesh = orig;
            UnityEngine.Object.DestroyImmediate(mB);
            L("  结束");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[293] done -> " + LOG);
    }


    // ================= 292 背面复验 =================
    [MenuItem("Tools/Art/BSL2/292 Recheck Back")]
    static void RecheckBack()
    {
        sb.Length = 0;
        L("== 292 recheck back " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            var mf = mr.GetComponent<MeshFilter>();
            var mesh = mf.sharedMesh;
            var M = mr.transform.localToWorldMatrix;
            L("  mesh=" + mesh.name + " uv2len=" + mesh.uv2.Length);
            // 统计 sub7 里 y 0.94~1.12 / z -0.26~0.16 的顶点 uv2 分布
            int s7 = -1;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat != null && mat.name.IndexOf("cab_white", StringComparison.OrdinalIgnoreCase) >= 0) { s7 = s; break; }
            }
            var idx = mesh.GetIndices(s7);
            var verts = mesh.vertices;
            int clean = 0, dirty = 0;
            var dirtyList = new List<string>();
            for (int t = 0; t < idx.Length; t += 3)
            {
                Vector3 cen = (M.MultiplyPoint3x4(verts[idx[t]]) + M.MultiplyPoint3x4(verts[idx[t + 1]]) + M.MultiplyPoint3x4(verts[idx[t + 2]])) / 3f;
                if (cen.y < 0.94f || cen.y > 1.12f) continue;
                if (cen.z < -0.26f || cen.z > 0.16f) continue;
                Vector2 q = mesh.uv2[idx[t]];
                bool isClean = Mathf.Abs(q.x - 0.72519f) < 0.001f && Mathf.Abs(q.y - 0.81296f) < 0.001f;
                if (isClean) clean++;
                else { dirty++; if (dirtyList.Count < 8) dirtyList.Add(cen.ToString("F3") + " uv2=" + q.ToString("F4")); }
            }
            L("  线槽带三角形 clean=" + clean + " dirty=" + dirty);
            foreach (var x in dirtyList) L("     " + x);

            PerspShot("rb_back", new Vector3(-0.55f, 1.02f, 0.52f), new Vector3(-0.55f, 1.01f, 0.05f), 30f);
            PerspShot("rb_back2", new Vector3(-0.75f, 1.10f, 0.60f), new Vector3(-0.55f, 1.01f, 0.05f), 35f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[292] done -> " + LOG);
    }


    // ================= 291 背面黑晕射线 =================
    [MenuItem("Tools/Art/BSL2/291 Back Halo Raycast")]
    static void BackHaloRay()
    {
        sb.Length = 0;
        L("== 291 back halo raycast " + DateTime.Now.ToString("s"));
        try
        {
            var camPos = new Vector3(-0.55f, 1.02f, 0.52f);
            var lookAt = new Vector3(-0.55f, 1.01f, 0.05f);
            float fov = 30f, aspect = 16f / 9f;
            var fwd = (lookAt - camPos).normalized;
            var right = Vector3.Cross(Vector3.up, fwd).normalized;
            var up = Vector3.Cross(fwd, right).normalized;
            float th = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            var pts = new (string, float, float)[]
            {
                ("halo_left",  320f/1600f, 290f/900f),
                ("halo_top",   480f/1600f, 180f/900f),
                ("halo_bot",   480f/1600f, 400f/900f),
                ("halo_right", 760f/1600f, 290f/900f),
                ("panel",      480f/1600f, 290f/900f),
            };
            var all = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            foreach (var pt in pts)
            {
                float nx = (pt.Item2 * 2f - 1f) * th * aspect;
                float ny = (1f - pt.Item3 * 2f) * th;
                Vector3 dir = (fwd + right * nx + up * ny).normalized;
                Ray ray = new Ray(camPos, dir);
                var hits = new List<(float, string)>();
                foreach (var r in all)
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    if (r.name.StartsWith("COL_", StringComparison.Ordinal)) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mesh = mf.sharedMesh;
                    var M = r.transform.localToWorldMatrix; var wi = M.inverse;
                    Ray lr = new Ray(wi.MultiplyPoint(ray.origin), wi.MultiplyVector(ray.direction).normalized);
                    if (!mesh.bounds.IntersectRay(lr, out float _)) continue;
                    var verts = mesh.vertices; var tris = mesh.triangles;
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        if (!RayTri(lr, verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]], out float d)) continue;
                        float wd = Vector3.Distance(M.MultiplyPoint3x4(lr.GetPoint(d)), ray.origin);
                        if (wd > 2f) continue;
                        int sub = 0, acc = 0;
                        for (int si = 0; si < mesh.subMeshCount; si++)
                        { int cnt = (int)mesh.GetIndexCount(si); if (t < acc + cnt) { sub = si; break; } acc += cnt; }
                        var mat = sub < r.sharedMaterials.Length ? r.sharedMaterials[sub] : null;
                        Vector3 wp = M.MultiplyPoint3x4(lr.GetPoint(d));
                        int vi = tris[t];
                        Vector2 q = mesh.uv2 != null && mesh.uv2.Length > vi ? mesh.uv2[vi] : Vector2.zero;
                        hits.Add((wd, r.name + " sub=" + sub + " mat=" + (mat == null ? "null" : mat.name)
                            + " hit=" + wp.ToString("F4") + " uv2=(" + q.x.ToString("F4") + "," + q.y.ToString("F4") + ")"));
                    }
                }
                hits.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                L("  [" + pt.Item1 + "] hits=" + hits.Count);
                for (int i = 0; i < hits.Count && i < 4; i++)
                    L("    d=" + hits[i].Item1.ToString("F4") + (i > 0 ? " (Δ" + ((hits[i].Item1 - hits[0].Item1) * 1000f).ToString("F2") + "mm)" : "") + "  " + hits[i].Item2);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[291] done -> " + LOG);
    }


    // ================= 290 应用 sub7 线槽带 uv2 修正（保存） =================
    [MenuItem("Tools/Art/BSL2/290 Apply Sub7 Trough Fix")]
    static void ApplySub7Fix()
    {
        sb.Length = 0;
        L("== 290 apply sub7 trough fix " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            var mf = mr.GetComponent<MeshFilter>();
            AssetDatabase.ImportAsset("Assets/Scene/Test/Generated/Furniture_IslandShelf.asset", ImportAssetOptions.ForceUpdate);
            var orig = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Scene/Test/Generated/Furniture_IslandShelf.asset");
            mf.sharedMesh = orig;
            var verts = orig.vertices;
            var M = mr.transform.localToWorldMatrix;
            var so = mr.lightmapScaleOffset;

            int s7 = -1;
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat != null && mat.name.IndexOf("cab_white", StringComparison.OrdinalIgnoreCase) >= 0) { s7 = s; break; }
            }
            var idx = orig.GetIndices(s7);
            var targetVerts = new HashSet<int>();
            for (int t = 0; t < idx.Length; t += 3)
            {
                Vector3 a = M.MultiplyPoint3x4(verts[idx[t]]);
                Vector3 b = M.MultiplyPoint3x4(verts[idx[t + 1]]);
                Vector3 c = M.MultiplyPoint3x4(verts[idx[t + 2]]);
                Vector3 cen = (a + b + c) / 3f;
                if (cen.y < 0.94f || cen.y > 1.12f) continue;
                if (cen.z < -0.26f || cen.z > 0.16f) continue;
                targetVerts.Add(idx[t]); targetVerts.Add(idx[t + 1]); targetVerts.Add(idx[t + 2]);
            }
            Vector2 clean = new Vector2(0.72519f, 0.81296f);
            L("  目标顶点=" + targetVerts.Count + " clean uv2=" + clean.ToString("F5")
                + " -> lmuv=" + new Vector2(clean.x * so.x + so.z, clean.y * so.y + so.w).ToString("F5"));

            var mB = UnityEngine.Object.Instantiate(orig);
            mB.name = "Furniture_IslandShelf";
            var uv = (Vector2[])orig.uv2.Clone();
            foreach (var vi in targetVerts) uv[vi] = clean;
            mB.uv2 = uv;
            mB.UploadMeshData(false);

            string p = "Assets/Scene/Test/Generated/Furniture_IslandShelf.asset";
            // 覆盖原资产内容（保持 GUID）
            EditorUtility.CopySerialized(mB, orig);
            UnityEngine.Object.DestroyImmediate(mB);
            EditorUtility.SetDirty(orig);
            AssetDatabase.SaveAssets();
            L("  已写回 " + p);

            var cams = new (string, Vector3, Vector3, float)[]
            {
                ("front", new Vector3(-0.55f, 1.02f, -0.62f), new Vector3(-0.55f, 1.01f, -0.15f), 30f),
                ("front2", new Vector3(-0.75f, 1.10f, -0.70f), new Vector3(-0.55f, 1.01f, -0.15f), 35f),
                ("user", new Vector3(-0.35f, 1.62f, -1.75f), new Vector3(-1.30f, 1.05f, 0.00f), 55f),
                ("back", new Vector3(-0.55f, 1.02f, 0.52f), new Vector3(-0.55f, 1.01f, 0.05f), 30f),
                ("sock2", new Vector3(-1.75f, 1.02f, -0.62f), new Vector3(-1.75f, 1.01f, -0.15f), 30f),
            };
            foreach (var c in cams) PerspShot("ok_" + c.Item1, c.Item2, c.Item3, c.Item4);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[290] done -> " + LOG);
    }


    // ================= 289 sub7 线槽区域 uv2 修正 A/B =================
    [MenuItem("Tools/Art/BSL2/289 Sub7 Trough UV AB")]
    static void Sub7TroughAB()
    {
        sb.Length = 0;
        L("== 289 sub7 trough uv AB " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            var mf = mr.GetComponent<MeshFilter>();
            AssetDatabase.ImportAsset("Assets/Scene/Test/Generated/Furniture_IslandShelf.asset", ImportAssetOptions.ForceUpdate);
            var orig = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Scene/Test/Generated/Furniture_IslandShelf.asset");
            mf.sharedMesh = orig;
            var verts = orig.vertices;
            var M = mr.transform.localToWorldMatrix;
            var so = mr.lightmapScaleOffset;
            L("  so=" + so);

            // sub7 里落在「线槽/插座带」的三角形：y 0.94~1.12, z -0.26~0.16
            int s7 = -1;
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat != null && mat.name.IndexOf("cab_white", StringComparison.OrdinalIgnoreCase) >= 0) { s7 = s; break; }
            }
            L("  sub7 index=" + s7);
            var idx = orig.GetIndices(s7);
            var targetVerts = new HashSet<int>();
            int triCnt = 0;
            for (int t = 0; t < idx.Length; t += 3)
            {
                Vector3 a = M.MultiplyPoint3x4(verts[idx[t]]);
                Vector3 b = M.MultiplyPoint3x4(verts[idx[t + 1]]);
                Vector3 c = M.MultiplyPoint3x4(verts[idx[t + 2]]);
                Vector3 cen = (a + b + c) / 3f;
                if (cen.y < 0.94f || cen.y > 1.12f) continue;
                if (cen.z < -0.26f || cen.z > 0.16f) continue;
                triCnt++;
                targetVerts.Add(idx[t]); targetVerts.Add(idx[t + 1]); targetVerts.Add(idx[t + 2]);
            }
            L("  线槽带三角形=" + triCnt + " 顶点=" + targetVerts.Count);

            var camPos = new Vector3(-0.55f, 1.02f, -0.62f);
            var lookAt = new Vector3(-0.55f, 1.01f, -0.15f);
            PerspShot("s0_orig", camPos, lookAt, 30f);

            // 在 sub7 现有 uv2 区域里找干净点：取这批顶点的 uv2 范围
            var us = new List<float>(); var vs = new List<float>();
            foreach (var vi in targetVerts) { us.Add(orig.uv2[vi].x); vs.Add(orig.uv2[vi].y); }
            us.Sort(); vs.Sort();
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  目标顶点 uv2 范围 u[{0:F4},{1:F4}] v[{2:F4},{3:F4}]", us[0], us[us.Count - 1], vs[0], vs[vs.Count - 1]));

            // 候选：282 选出的两个干净点
            var variants = new (string, Vector2)[]
            {
                ("median", new Vector2(0.72519f, 0.81296f)),
                ("w282",   new Vector2(0.79220f, 0.90667f)),
            };
            foreach (var v in variants)
            {
                var mB = UnityEngine.Object.Instantiate(orig);
                mB.name = orig.name + "_t";
                var uv = (Vector2[])orig.uv2.Clone();
                foreach (var vi in targetVerts) uv[vi] = v.Item2;
                mB.uv2 = uv;
                mB.UploadMeshData(false);
                mf.sharedMesh = mB;
                PerspShot("s_" + v.Item1, camPos, lookAt, 30f);
                mf.sharedMesh = orig;
                UnityEngine.Object.DestroyImmediate(mB);
            }
            L("  结束");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[289] done -> " + LOG);
    }


    // ================= 288 黑晕像素射线定位 =================
    [MenuItem("Tools/Art/BSL2/288 Halo Raycast")]
    static void HaloRay()
    {
        sb.Length = 0;
        L("== 288 halo raycast " + DateTime.Now.ToString("s"));
        try
        {
            var camPos = new Vector3(-0.55f, 1.02f, -0.62f);
            var lookAt = new Vector3(-0.55f, 1.01f, -0.15f);
            float fov = 30f, aspect = 16f / 9f;
            var fwd = (lookAt - camPos).normalized;
            var right = Vector3.Cross(Vector3.up, fwd).normalized;
            var up = Vector3.Cross(fwd, right).normalized;
            float th = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);

            // 全分辨率 1600x900 上的像素点
            var pts = new (string, float, float)[]
            {
                ("halo_left",  320f/1600f, 290f/900f),
                ("halo_left2", 300f/1600f, 200f/900f),
                ("halo_top",   480f/1600f, 180f/900f),
                ("halo_bot",   480f/1600f, 400f/900f),
                ("halo_right", 760f/1600f, 290f/900f),
                ("panel",      480f/1600f, 290f/900f),
                ("clean_far",  1100f/1600f, 290f/900f),
            };
            var all = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            foreach (var pt in pts)
            {
                float nx = (pt.Item2 * 2f - 1f) * th * aspect;
                float ny = (1f - pt.Item3 * 2f) * th;
                Vector3 dir = (fwd + right * nx + up * ny).normalized;
                Ray ray = new Ray(camPos, dir);
                var hits = new List<(float, string)>();
                foreach (var r in all)
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    if (r.name.StartsWith("COL_", StringComparison.Ordinal)) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mesh = mf.sharedMesh;
                    var M = r.transform.localToWorldMatrix; var wi = M.inverse;
                    Ray lr = new Ray(wi.MultiplyPoint(ray.origin), wi.MultiplyVector(ray.direction).normalized);
                    if (!mesh.bounds.IntersectRay(lr, out float _)) continue;
                    var verts = mesh.vertices; var tris = mesh.triangles;
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        if (!RayTri(lr, verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]], out float d)) continue;
                        float wd = Vector3.Distance(M.MultiplyPoint3x4(lr.GetPoint(d)), ray.origin);
                        if (wd > 2f) continue;
                        int sub = 0, acc = 0;
                        for (int si = 0; si < mesh.subMeshCount; si++)
                        { int cnt = (int)mesh.GetIndexCount(si); if (t < acc + cnt) { sub = si; break; } acc += cnt; }
                        var mat = sub < r.sharedMaterials.Length ? r.sharedMaterials[sub] : null;
                        Vector3 wp = M.MultiplyPoint3x4(lr.GetPoint(d));
                        int vi = tris[t];
                        Vector2 q = mesh.uv2 != null && mesh.uv2.Length > vi ? mesh.uv2[vi] : Vector2.zero;
                        hits.Add((wd, r.name + " sub=" + sub + " mat=" + (mat == null ? "null" : mat.name)
                            + " lm=" + r.lightmapIndex + " hit=" + wp.ToString("F4")
                            + " uv2=(" + q.x.ToString("F4") + "," + q.y.ToString("F4") + ")"));
                    }
                }
                hits.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                L("  [" + pt.Item1 + "] hits=" + hits.Count);
                for (int i = 0; i < hits.Count && i < 5; i++)
                    L("    d=" + hits[i].Item1.ToString("F4") + (i > 0 ? " (Δ" + ((hits[i].Item1 - hits[0].Item1) * 1000f).ToString("F2") + "mm)" : "") + "  " + hits[i].Item2);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[288] done -> " + LOG);
    }


    // ================= 287 干净基准下重做 uv2 A/B =================
    [MenuItem("Tools/Art/BSL2/287 Clean UV2 AB")]
    static void CleanUv2AB()
    {
        sb.Length = 0;
        L("== 287 clean uv2 AB " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            var mf = mr.GetComponent<MeshFilter>();
            AssetDatabase.ImportAsset("Assets/Scene/Test/Generated/Furniture_IslandShelf.asset", ImportAssetOptions.ForceUpdate);
            var orig = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Scene/Test/Generated/Furniture_IslandShelf.asset");
            mf.sharedMesh = orig;
            var so = mr.lightmapScaleOffset;
            L("  orig=" + orig.name + " uv2len=" + orig.uv2.Length + " so=" + so);

            var camPos = new Vector3(-0.55f, 1.02f, -0.62f);
            var lookAt = new Vector3(-0.55f, 1.01f, -0.15f);
            PerspShot("c0_orig", camPos, lookAt, 30f);

            var variants = new (string, Vector2, Vector2)[]
            {
                ("A_both_median", new Vector2(0.72519f, 0.81296f), new Vector2(0.72519f, 0.81296f)),
                ("B_w282_gmedian", new Vector2(0.79220f, 0.90667f), new Vector2(0.72519f, 0.81296f)),
                ("C_w282_g282", new Vector2(0.79220f, 0.90667f), new Vector2(0.79220f, 0.90359f)),
            };
            foreach (var v in variants)
            {
                var mB = UnityEngine.Object.Instantiate(orig);
                mB.name = orig.name + "_t";
                var uv = (Vector2[])orig.uv2.Clone();
                for (int s = 0; s < mB.subMeshCount; s++)
                {
                    var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                    if (mat == null) continue;
                    bool isW = mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isG = mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!isW && !isG) continue;
                    var idx = mB.GetIndices(s);
                    for (int t = 0; t < idx.Length; t++) uv[idx[t]] = isW ? v.Item2 : v.Item3;
                }
                mB.uv2 = uv;
                mB.UploadMeshData(false);
                mf.sharedMesh = mB;
                PerspShot("c_" + v.Item1, camPos, lookAt, 30f);
                mf.sharedMesh = orig;
                UnityEngine.Object.DestroyImmediate(mB);
            }
            L("  结束，mesh 已恢复");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[287] done -> " + LOG);
    }


    // ================= 286 黑晕来源 A/B：SSAO / 光图 / 定向光图 =================
    [MenuItem("Tools/Art/BSL2/286 Halo Source AB")]
    static void HaloSourceAB()
    {
        sb.Length = 0;
        L("== 286 halo source AB " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            var mf = mr.GetComponent<MeshFilter>();
            var mesh = mf.sharedMesh;
            var so = mr.lightmapScaleOffset;
            var camPos = new Vector3(-0.55f, 1.02f, -0.62f);
            var lookAt = new Vector3(-0.55f, 1.01f, -0.15f);

            // 恢复原始 uv2（备份已覆盖资产，重新读一遍）
            AssetDatabase.ImportAsset("Assets/Scene/Test/Generated/Furniture_IslandShelf.asset", ImportAssetOptions.ForceUpdate);
            var fresh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Scene/Test/Generated/Furniture_IslandShelf.asset");
            mf.sharedMesh = fresh;
            var uvs = fresh.uv2;
            L("  mesh=" + fresh.name + " uv2 len=" + uvs.Length + " so=" + so);
            for (int s = 0; s < fresh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                if (mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) < 0
                 && mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = fresh.GetIndices(s);
                L("  sub " + s + " " + mat.name + " uv2前3: " + uvs[idx[0]].ToString("F5") + " " + uvs[idx[1]].ToString("F5") + " " + uvs[idx[2]].ToString("F5"));
            }
            PerspShot("h0_base", camPos, lookAt, 30f);

            // A) 关 SSAO
            var rd = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>("Assets/Settings/URP/URP_Renderer.asset");
            ScriptableObject ssao = null;
            foreach (var f in rd.rendererFeatures) if (f != null && f.GetType().Name.Contains("AmbientOcclusion")) ssao = f;
            if (ssao != null)
            {
                var soF = new SerializedObject(ssao);
                var pa = soF.FindProperty("m_Settings.m_Intensity");
                float oi = pa != null ? pa.floatValue : 1f;
                if (pa != null) pa.floatValue = 0f;
                soF.ApplyModifiedPropertiesWithoutUndo();
                PerspShot("h1_noSSAO", camPos, lookAt, 30f);
                if (pa != null) pa.floatValue = oi;
                soF.ApplyModifiedPropertiesWithoutUndo();
                L("  SSAO intensity 原=" + oi);
            }
            else L("  (无 SSAO feature)");

            // B) 关光照贴图
            int olm = mr.lightmapIndex;
            mr.lightmapIndex = -1;
            PerspShot("h2_noLightmap", camPos, lookAt, 30f);
            mr.lightmapIndex = olm;

            // C) 关定向光图（directionality）
            var lms = LightmapSettings.lightmaps;
            var backup = lms[olm].lightmapDir;
            L("  lightmapDir=" + (backup == null ? "null" : backup.name));
            if (backup != null)
            {
                lms[olm].lightmapDir = null;
                PerspShot("h3_noDirMap", camPos, lookAt, 30f);
                lms[olm].lightmapDir = backup;
            }
            L("  结束");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[286] done -> " + LOG);
    }


    // ================= 285 副本网格替换法（决定性验证） =================
    [MenuItem("Tools/Art/BSL2/285 Copy Mesh UV Fix")]
    static void CopyMeshUvFix()
    {
        sb.Length = 0;
        L("== 285 copy mesh uv fix " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            var mf = mr.GetComponent<MeshFilter>();
            var orig = mf.sharedMesh;
            var so = mr.lightmapScaleOffset;

            var mB = UnityEngine.Object.Instantiate(orig);
            mB.name = "Furniture_IslandShelf_sockfix";
            var uv = (Vector2[])mB.uv2.Clone();
            int nW = 0, nG = 0;
            for (int s = 0; s < mB.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                bool isW = mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isG = mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isW && !isG) continue;
                var idx = mB.GetIndices(s);
                for (int t = 0; t < idx.Length; t++)
                {
                    uv[idx[t]] = isW ? new Vector2(0.72519f, 0.81296f) : new Vector2(0.79220f, 0.90359f);
                    if (isW) nW++; else nG++;
                }
                L("  sub " + s + " " + mat.name + " 顶点=" + idx.Length);
            }
            mB.uv2 = uv;
            string p = "Assets/Scene/Test/Generated/Furniture_IslandShelf_sockfix.asset";
            AssetDatabase.CreateAsset(mB, p);
            AssetDatabase.SaveAssets();
            L("  新资产=" + p + " white=" + nW + " grey=" + nG);

            var camPos = new Vector3(-0.55f, 1.02f, -0.62f);
            var lookAt = new Vector3(-0.55f, 1.01f, -0.15f);
            PerspShot("cp0_before", camPos, lookAt, 30f);
            mf.sharedMesh = mB;
            PerspShot("cp1_after", camPos, lookAt, 30f);
            PerspShot("cp1_front2", new Vector3(-0.75f, 1.10f, -0.70f), new Vector3(-0.55f, 1.01f, -0.15f), 35f);
            PerspShot("cp1_user", new Vector3(-0.35f, 1.62f, -1.75f), new Vector3(-1.30f, 1.05f, 0.00f), 55f);
            L("  NOTE: MeshFilter 已换成副本，未保存场景");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[285] done -> " + LOG);
    }


    // ================= 284 核对 uv2 实际值 + 三值 A/B =================
    [MenuItem("Tools/Art/BSL2/284 Verify UV2 And AB")]
    static void VerifyUv2AB()
    {
        sb.Length = 0;
        L("== 284 verify uv2 and AB " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            var mf = mr.GetComponent<MeshFilter>();
            var mesh = mf.sharedMesh;
            var so = mr.lightmapScaleOffset;
            L("  mesh=" + mesh.name + " so=" + so + " uv2 len=" + mesh.uv2.Length);
            // 打印 sub0 / sub1 前 3 个顶点的实际 uv2
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                if (mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) < 0
                 && mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = mesh.GetIndices(s);
                var uvs = mesh.uv2;
                L("  sub " + s + " " + mat.name + " 前3顶点 uv2: " + uvs[idx[0]].ToString("F5") + " " + uvs[idx[1]].ToString("F5") + " " + uvs[idx[2]].ToString("F5"));
            }

            // 三值 A/B：每次整批改 uv2 后渲染，再改下一个
            var variants = new (string, Vector2, Vector2)[]
            {
                ("A_median", new Vector2(0.72519f, 0.81296f), new Vector2(0.72519f, 0.81296f)),
                ("B_282",    new Vector2(0.79220f, 0.90667f), new Vector2(0.79220f, 0.90359f)),
                ("C_279grey",new Vector2(0.72519f, 0.81296f), new Vector2(0.79220f, 0.90359f)),
            };
            var camPos = new Vector3(-0.55f, 1.02f, -0.62f);
            var lookAt = new Vector3(-0.55f, 1.01f, -0.15f);
            var orig = (Vector2[])mesh.uv2.Clone();
            foreach (var v in variants)
            {
                var newUv = (Vector2[])orig.Clone();
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                    if (mat == null) continue;
                    bool isW = mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isG = mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!isW && !isG) continue;
                    var idx = mesh.GetIndices(s);
                    for (int t = 0; t < idx.Length; t++) newUv[idx[t]] = isW ? v.Item2 : v.Item3;
                }
                mesh.uv2 = newUv;
                mesh.UploadMeshData(false);
                PerspShot("v_" + v.Item1, camPos, lookAt, 30f);
            }
            mesh.uv2 = orig;
            mesh.UploadMeshData(false);
            L("  已恢复原 uv2");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[284] done -> " + LOG);
    }


    // ================= 283 应用 282 的 uv2（修正 281 的错误） =================
    [MenuItem("Tools/Art/BSL2/283 Apply Correct UV2")]
    static void ApplyCorrectUv2()
    {
        sb.Length = 0;
        L("== 283 apply correct uv2 " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            var mf = mr.GetComponent<MeshFilter>();
            var mesh = mf.sharedMesh;
            var so = mr.lightmapScaleOffset;
            L("  so=" + so + " lm=" + mr.lightmapIndex);

            Vector2 uvWhite = new Vector2(0.79220f, 0.90667f);   // 282: rgb 0.976/1.011/1.046
            Vector2 uvGrey = new Vector2(0.79220f, 0.90359f);    // 282: rgb 0.829/0.856/0.882
            L("  uv2 white=" + uvWhite.ToString("F5") + " -> lmuv=" + new Vector2(uvWhite.x * so.x + so.z, uvWhite.y * so.y + so.w).ToString("F5"));
            L("  uv2 grey =" + uvGrey.ToString("F5") + " -> lmuv=" + new Vector2(uvGrey.x * so.x + so.z, uvGrey.y * so.y + so.w).ToString("F5"));

            var newUv = (Vector2[])mesh.uv2.Clone();
            int nW = 0, nG = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                bool isW = mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isG = mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isW && !isG) continue;
                var idx = mesh.GetIndices(s);
                for (int t = 0; t < idx.Length; t++)
                {
                    if (isW) { newUv[idx[t]] = uvWhite; nW++; }
                    else { newUv[idx[t]] = uvGrey; nG++; }
                }
                L("  sub " + s + " " + mat.name + " 顶点=" + idx.Length);
            }
            mesh.uv2 = newUv;
            mesh.UploadMeshData(false);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
            L("  已写入 white=" + nW + " grey=" + nG);

            var cams = new (string, Vector3, Vector3, float)[]
            {
                ("front", new Vector3(-0.55f, 1.02f, -0.62f), new Vector3(-0.55f, 1.01f, -0.15f), 30f),
                ("front2", new Vector3(-0.75f, 1.10f, -0.70f), new Vector3(-0.55f, 1.01f, -0.15f), 35f),
                ("user", new Vector3(-0.35f, 1.62f, -1.75f), new Vector3(-1.30f, 1.05f, 0.00f), 55f),
                ("back", new Vector3(-0.55f, 1.02f, 0.52f), new Vector3(-0.55f, 1.01f, 0.05f), 30f),
            };
            foreach (var c in cams) PerspShot("fx2_" + c.Item1, c.Item2, c.Item3, c.Item4);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[283] done -> " + LOG);
    }


    // ================= 282 在 uv2 空间内找干净纹素（修正 280 的区域错误） =================
    [MenuItem("Tools/Art/BSL2/282 Find Clean Texel In UV2")]
    static void FindCleanUv2()
    {
        sb.Length = 0;
        L("== 282 find clean texel in uv2 " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("Furniture_IslandShelf");
            int lm = mr.lightmapIndex;
            var so = mr.lightmapScaleOffset;
            var lms = LightmapSettings.lightmaps;
            string path = AssetDatabase.GetAssetPath(lms[lm].lightmapColor);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            bool was = imp.isReadable;
            if (!was) { imp.isReadable = true; imp.SaveAndReimport(); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            L("  lightmap=" + path + " so=" + so);

            // 线槽真实 uv2 范围（277/279 实测）：u[0.6821,0.9944] v[0.2150,0.9916]
            var cands = new List<(float dev, float lum, float u2, float v2)>();
            for (int iy = 0; iy < 500; iy++)
                for (int ix = 0; ix < 500; ix++)
                {
                    float u2 = Mathf.Lerp(0.690f, 0.990f, ix / 499f);
                    float v2 = Mathf.Lerp(0.220f, 0.990f, iy / 499f);
                    float lu = u2 * so.x + so.z, lv = v2 * so.y + so.w;
                    if (lu < 0.005f || lu > 0.995f || lv < 0.005f || lv > 0.995f) continue;
                    Color c = tex.GetPixelBilinear(lu, lv);
                    float sum = c.r + c.g + c.b;
                    if (sum < 0.30f) continue;
                    float cr = c.r / sum, cg = c.g / sum, cb = c.b / sum;
                    float dev = Mathf.Max(Mathf.Abs(cr - 0.3190f), Mathf.Max(Mathf.Abs(cg - 0.3333f), Mathf.Abs(cb - 0.3477f)));
                    cands.Add((dev, sum, u2, v2));
                }
            L("  候选=" + cands.Count);
            if (cands.Count == 0) { L("ERR 无候选"); Flush(); return; }
            var lums = new List<float>(); foreach (var x in cands) lums.Add(x.lum);
            lums.Sort();
            float p30 = lums[(int)(lums.Count * 0.30f)], p50 = lums[lums.Count / 2];
            float p70 = lums[(int)(lums.Count * 0.70f)], p85 = lums[(int)(lums.Count * 0.85f)];
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  亮度分位 p30={0:F3} p50={1:F3} p70={2:F3} p85={3:F3}", p30, p50, p70, p85));

            // 线槽（白）：亮度 p70~p85 里 dev 最小的
            var pickW = cands[0]; float best = 1e9f;
            foreach (var x in cands) { if (x.lum < p70 || x.lum > p85) continue; if (x.dev < best) { best = x.dev; pickW = x; } }
            // 插座（灰）：亮度 p30~p50 里 dev 最小的
            var pickG = cands[0]; best = 1e9f;
            foreach (var x in cands) { if (x.lum < p30 || x.lum > p50) continue; if (x.dev < best) { best = x.dev; pickG = x; } }

            foreach (var t in new[] { ("线槽 white", pickW), ("插座 grey", pickG) })
            {
                float lu = t.Item2.u2 * so.x + so.z, lv = t.Item2.v2 * so.y + so.w;
                Color c = tex.GetPixelBilinear(lu, lv);
                L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "  {0}: uv2=({1:F5},{2:F5}) lmuv=({3:F5},{4:F5}) rgb=({5:F3},{6:F3},{7:F3}) lum={8:F3} dev={9:F4}",
                    t.Item1, t.Item2.u2, t.Item2.v2, lu, lv, c.r, c.g, c.b, t.Item2.lum, t.Item2.dev));
            }
            if (!was) { imp.isReadable = false; imp.SaveAndReimport(); }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[282] done -> " + LOG);
    }


    // ================= 281 应用插座/线槽光图坐标修正（保存） =================
    [MenuItem("Tools/Art/BSL2/281 Apply Socket UV Fix")]
    static void ApplySocketUvFix()
    {
        sb.Length = 0;
        L("== 281 apply socket uv fix " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            if (mr == null) { L("ERR not found"); Flush(); return; }
            var mf = mr.GetComponent<MeshFilter>();
            var mesh = mf.sharedMesh;
            var so = mr.lightmapScaleOffset;
            var uv2 = mesh.uv2;
            var verts = mesh.vertices;

            // 280 选中的干净纹素（光图 uv）
            Vector2 lmWhite = new Vector2(0.73180f, 0.96000f);   // 线槽：亮、dev 0.0027
            Vector2 lmGrey = new Vector2(0.88812f, 0.53115f);    // 插座：稍暗、dev 0.0003
            Vector2 uvWhite = new Vector2((lmWhite.x - so.z) / so.x, (lmWhite.y - so.w) / so.y);
            Vector2 uvGrey = new Vector2((lmGrey.x - so.z) / so.x, (lmGrey.y - so.w) / so.y);
            L("  so=" + so);
            L("  uv2 white=" + uvWhite.ToString("F5") + " grey=" + uvGrey.ToString("F5"));

            int nW = 0, nG = 0;
            var newUv = (Vector2[])uv2.Clone();
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                bool isW = mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isG = mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isW && !isG) continue;
                var idx = mesh.GetIndices(s);
                for (int t = 0; t < idx.Length; t++)
                {
                    if (isW) { newUv[idx[t]] = uvWhite; nW++; }
                    else { newUv[idx[t]] = uvGrey; nG++; }
                }
                L("  sub " + s + " " + mat.name + " 顶点=" + idx.Length + " -> " + (isW ? "white" : "grey"));
            }
            mesh.uv2 = newUv;
            mesh.UploadMeshData(false);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
            L("  已写入 mesh.uv2  white顶点=" + nW + " grey顶点=" + nG);

            var cams = new (string, Vector3, Vector3, float)[]
            {
                ("front", new Vector3(-0.55f, 1.02f, -0.62f), new Vector3(-0.55f, 1.01f, -0.15f), 30f),
                ("front2", new Vector3(-0.75f, 1.10f, -0.70f), new Vector3(-0.55f, 1.01f, -0.15f), 35f),
                ("user", new Vector3(-0.35f, 1.62f, -1.75f), new Vector3(-1.30f, 1.05f, 0.00f), 55f),
                ("back", new Vector3(-0.55f, 1.02f, 0.52f), new Vector3(-0.55f, 1.01f, 0.05f), 30f),
            };
            foreach (var c in cams) PerspShot("fx_" + c.Item1, c.Item2, c.Item3, c.Item4);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[281] done -> " + LOG);
    }


    // ================= 280 在光图里找亮度合适的干净纹素 =================
    [MenuItem("Tools/Art/BSL2/280 Find Clean Texel")]
    static void FindCleanTexel()
    {
        sb.Length = 0;
        L("== 280 find clean texel " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("Furniture_IslandShelf");
            int lm = mr.lightmapIndex;
            var lms = LightmapSettings.lightmaps;
            L("  lightmapIndex=" + lm + " so=" + mr.lightmapScaleOffset);
            if (lms == null || lm < 0 || lm >= lms.Length || lms[lm].lightmapColor == null) { L("ERR no lightmap"); Flush(); return; }
            string path = AssetDatabase.GetAssetPath(lms[lm].lightmapColor);
            L("  lightmap asset=" + path);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            bool was = imp.isReadable;
            if (!was) { imp.isReadable = true; imp.SaveAndReimport(); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            L("  tex " + tex.width + "x" + tex.height + " fmt=" + tex.format);

            // 线槽 uv2 范围（279 实测）：u[0.6821,0.9944] v[0.2150,0.9916]
            var cands = new List<(float dev, float lum, float u, float v)>();
            for (int iy = 0; iy < 400; iy++)
                for (int ix = 0; ix < 400; ix++)
                {
                    float u = Mathf.Lerp(0.70f, 0.97f, ix / 399f);
                    float v = Mathf.Lerp(0.25f, 0.96f, iy / 399f);
                    Color c = tex.GetPixelBilinear(u, v);
                    float sum = c.r + c.g + c.b;
                    if (sum < 0.20f) continue;
                    float cr = c.r / sum, cg = c.g / sum, cb = c.b / sum;
                    float dev = Mathf.Max(Mathf.Abs(cr - 0.3190f), Mathf.Max(Mathf.Abs(cg - 0.3333f), Mathf.Abs(cb - 0.3477f)));
                    cands.Add((dev, sum, u, v));
                }
            L("  候选纹素=" + cands.Count);
            if (cands.Count == 0) { L("ERR 无候选"); Flush(); return; }
            var lums = new List<float>(); foreach (var x in cands) lums.Add(x.lum);
            lums.Sort();
            float p50 = lums[lums.Count / 2], p75 = lums[(int)(lums.Count * 0.75f)], p90 = lums[(int)(lums.Count * 0.90f)];
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  亮度分位 p50={0:F3} p75={1:F3} p90={2:F3}", p50, p75, p90));
            // 找 dev 最小且亮度在 p75~p90 之间的点
            var pick = cands[0]; float bestScore = 1e9f;
            foreach (var x in cands)
            {
                if (x.lum < p75 || x.lum > p90) continue;
                if (x.dev < bestScore) { bestScore = x.dev; pick = x; }
            }
            Color pc = tex.GetPixelBilinear(pick.u, pick.v);
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  选中 lmuv=({0:F5},{1:F5}) rgb=({2:F3},{3:F3},{4:F3}) lum={5:F3} dev={6:F4}",
                pick.u, pick.v, pc.r, pc.g, pc.b, pick.lum, pick.dev));
            // 也给一个 p50 附近的（用于插座，稍暗以保持对比）
            var pick2 = cands[0]; bestScore = 1e9f;
            float p40 = lums[(int)(lums.Count * 0.40f)];
            foreach (var x in cands)
            {
                if (x.lum < p40 || x.lum > p50) continue;
                if (x.dev < bestScore) { bestScore = x.dev; pick2 = x; }
            }
            Color pc2 = tex.GetPixelBilinear(pick2.u, pick2.v);
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  插座用 lmuv=({0:F5},{1:F5}) rgb=({2:F3},{3:F3},{4:F3}) lum={5:F3} dev={6:F4}",
                pick2.u, pick2.v, pc2.r, pc2.g, pc2.b, pick2.lum, pick2.dev));
            if (!was) { imp.isReadable = false; imp.SaveAndReimport(); }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[280] done -> " + LOG);
    }


    // ================= 279 插座/线槽 光图坐标 A/B（不重烘） =================
    [MenuItem("Tools/Art/BSL2/279 Socket Lightmap UV AB")]
    static void SocketUvAB()
    {
        sb.Length = 0;
        L("== 279 socket lightmap uv AB " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            if (mr == null) { L("ERR not found"); Flush(); return; }
            var mf = mr.GetComponent<MeshFilter>();
            var orig = mf.sharedMesh;
            var verts = orig.vertices; var uv2 = orig.uv2;
            var M = mr.transform.localToWorldMatrix;

            // 1) 在 sub0（线槽 housing_white）里找一块远离插座的干净区域，取其 uv2 均值作为中性点
            var clean = new List<Vector2>();
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null || mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = orig.GetIndices(s);
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(verts[idx[t]]);
                    Vector3 b = M.MultiplyPoint3x4(verts[idx[t + 1]]);
                    Vector3 c = M.MultiplyPoint3x4(verts[idx[t + 2]]);
                    Vector3 cen = (a + b + c) / 3f;
                    // 收集全部线槽顶点的 uv2（后面取中位数作为中性点）
                    for (int k = 0; k < 3; k++) clean.Add(uv2[idx[t + k]]);
                }
            }
            if (clean.Count == 0) { L("ERR 没找到干净区域"); Flush(); return; }
            var us = new List<float>(); var vs = new List<float>();
            foreach (var q in clean) { us.Add(q.x); vs.Add(q.y); }
            us.Sort(); vs.Sort();
            Vector2 neutral = new Vector2(us[us.Count / 2], vs[vs.Count / 2]);
            L("  线槽 uv2 样本=" + clean.Count + " neutral uv2(中位数)=" + neutral.ToString("F5")
                + " u范围[" + us[0].ToString("F4") + "," + us[us.Count - 1].ToString("F4") + "]"
                + " v范围[" + vs[0].ToString("F4") + "," + vs[vs.Count - 1].ToString("F4") + "]");

            // 2) 统计 sub0 / sub1 覆盖的顶点
            var targetVerts = new HashSet<int>();
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null) continue;
                bool isTarget = mat.name.IndexOf("housing_white", StringComparison.OrdinalIgnoreCase) >= 0
                             || mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isTarget) continue;
                var idx = orig.GetIndices(s);
                for (int t = 0; t < idx.Length; t++) targetVerts.Add(idx[t]);
            }
            L("  目标顶点（线槽+插座）=" + targetVerts.Count);

            // 3) 建副本：把这批顶点的 uv2 全部指向 neutral
            var mB = UnityEngine.Object.Instantiate(orig);
            mB.name = orig.name + "_sockfix";
            var uvB = (Vector2[])uv2.Clone();
            foreach (var vi in targetVerts) uvB[vi] = neutral;
            mB.uv2 = uvB;
            mB.UploadMeshData(false);

            var cams = new (string, Vector3, Vector3, float)[]
            {
                ("front", new Vector3(-0.55f, 1.02f, -0.62f), new Vector3(-0.55f, 1.01f, -0.15f), 30f),
                ("front2", new Vector3(-0.75f, 1.10f, -0.70f), new Vector3(-0.55f, 1.01f, -0.15f), 35f),
                ("wide", new Vector3(-1.2f, 1.30f, -1.30f), new Vector3(-0.9f, 1.01f, -0.15f), 45f),
                ("user", new Vector3(-0.35f, 1.62f, -1.75f), new Vector3(-1.30f, 1.05f, 0.00f), 55f),
            };
            foreach (var c in cams) PerspShot("su0_" + c.Item1, c.Item2, c.Item3, c.Item4);
            mf.sharedMesh = mB;
            foreach (var c in cams) PerspShot("su1_" + c.Item1, c.Item2, c.Item3, c.Item4);
            mf.sharedMesh = orig;
            UnityEngine.Object.DestroyImmediate(mB);
            L("  已恢复原网格");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[279] done -> " + LOG);
    }


    // ================= 278 插座特写 + 光照贴图 A/B =================
    [MenuItem("Tools/Art/BSL2/278 Socket Closeup AB")]
    static void SocketCloseupAB()
    {
        sb.Length = 0;
        L("== 278 socket closeup AB " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            if (mr == null) { L("ERR not found"); Flush(); return; }
            int origLm = mr.lightmapIndex;
            // 插座在 z=-0.151（朝 -z）与 z=0.051（朝 +z），y 0.99~1.03
            var cams = new (string, Vector3, Vector3, float)[]
            {
                ("sockA_front", new Vector3(-0.55f, 1.02f, -0.62f), new Vector3(-0.55f, 1.01f, -0.15f), 30f),
                ("sockA_front2", new Vector3(-0.75f, 1.10f, -0.70f), new Vector3(-0.55f, 1.01f, -0.15f), 35f),
                ("sockB_back", new Vector3(-0.55f, 1.02f, 0.52f), new Vector3(-0.55f, 1.01f, 0.05f), 30f),
                ("sockC_wide", new Vector3(-1.2f, 1.30f, -1.30f), new Vector3(-0.9f, 1.01f, -0.15f), 45f),
            };
            foreach (var c in cams) PerspShot("sk0_" + c.Item1, c.Item2, c.Item3, c.Item4);
            mr.lightmapIndex = -1;
            foreach (var c in cams) PerspShot("sk1_" + c.Item1, c.Item2, c.Item3, c.Item4);
            mr.lightmapIndex = origLm;

            // 材质自发光颜色
            for (int i = 0; i < mr.sharedMaterials.Length; i++)
            {
                var m = mr.sharedMaterials[i];
                if (m == null) continue;
                L("  [" + i + "] " + m.name + " emCol=" + (m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor").ToString("F3") : "-")
                    + " emMap=" + (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap") != null ? m.GetTexture("_EmissionMap").name : "null")
                    + " lightMap=" + (m.HasProperty("_LightMap") && m.GetTexture("_LightMap") != null ? m.GetTexture("_LightMap").name : "null"));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[278] done -> " + LOG);
    }


    // ================= 277 试剂架插座排查 =================
    [MenuItem("Tools/Art/BSL2/277 Shelf Socket Audit")]
    static void ShelfSocketAudit()
    {
        sb.Length = 0;
        L("== 277 shelf socket audit " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_IslandShelf");
            if (mr == null) { L("ERR Furniture_IslandShelf not found"); Flush(); return; }
            var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices; var uv2 = mesh.uv2;
            var M = mr.transform.localToWorldMatrix;
            L("[OBJ] lm=" + mr.lightmapIndex + " so=" + mr.lightmapScaleOffset + " sub=" + mesh.subMeshCount
                + " uv2=" + (uv2 == null ? "null" : uv2.Length.ToString()) + " bounds c=" + mr.bounds.center.ToString("F3") + " s=" + mr.bounds.size.ToString("F3"));
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                var idx = mesh.GetIndices(s);
                if (idx.Length == 0) continue;
                var mn = new Vector3(1e9f, 1e9f, 1e9f); var mx = new Vector3(-1e9f, -1e9f, -1e9f);
                for (int t = 0; t < idx.Length; t++)
                {
                    Vector3 w = M.MultiplyPoint3x4(verts[idx[t]]);
                    mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w);
                }
                L("  [sub " + s + "] " + (mat == null ? "null" : mat.name) + " tris=" + idx.Length / 3
                    + " min=" + mn.ToString("F3") + " max=" + mx.ToString("F3"));
                if (mat != null)
                    L("      shader=" + mat.shader.name
                        + " metal=" + (mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic").ToString("F3") : "-")
                        + " smooth=" + (mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness").ToString("F3") : "-")
                        + " base=" + (mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor").ToString("F3") : "-")
                        + " baseMap=" + (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null ? mat.GetTexture("_BaseMap").name : "null")
                        + " kw=" + string.Join(",", mat.shaderKeywords));
            }
            // 插座材质（housing_grey）三角形按 x 聚类，找每个插座面板位置
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null || mat.name.IndexOf("housing_grey", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = mesh.GetIndices(s);
                var clusters = new SortedDictionary<int, (Vector3 mn, Vector3 mx, int n)>();
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(verts[idx[t]]);
                    Vector3 b = M.MultiplyPoint3x4(verts[idx[t + 1]]);
                    Vector3 c = M.MultiplyPoint3x4(verts[idx[t + 2]]);
                    Vector3 cen = (a + b + c) / 3f;
                    int key = Mathf.RoundToInt(cen.x / 0.05f);
                    if (!clusters.ContainsKey(key)) clusters[key] = (cen, cen, 0);
                    var e = clusters[key];
                    clusters[key] = (Vector3.Min(Vector3.Min(e.mn, a), c), Vector3.Max(Vector3.Max(e.mx, a), c), e.n + 1);
                }
                L("  [插座聚类 sub " + s + "] 簇数=" + clusters.Count);
                foreach (var kv in clusters)
                    L("     x~" + (kv.Key * 0.05f).ToString("F2") + " tris=" + kv.Value.n
                        + " min=" + kv.Value.mn.ToString("F3") + " max=" + kv.Value.mx.ToString("F3"));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[277] done -> " + LOG);
    }


    // ================= 275 灯具不投影 + 线性灯回 y2.45 加高 + 重烘 =================
    [MenuItem("Tools/Art/BSL2/275 Fixture NoShadow Rebake")]
    static void FixtureNoShadow()
    {
        sb.Length = 0;
        L("== 275 fixture no shadow rebake " + DateTime.Now.ToString("s"));
        try
        {
            // 1) 天花灯具不投影
            int off = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                string n = r.name;
                bool isFixture = n.IndexOf("LightPanel", StringComparison.OrdinalIgnoreCase) >= 0
                              || n.IndexOf("led_panel", StringComparison.OrdinalIgnoreCase) >= 0
                              || n.IndexOf("Panel", StringComparison.OrdinalIgnoreCase) >= 0 && n.StartsWith("Shell_", StringComparison.Ordinal);
                if (!isFixture) continue;
                var soR = new SerializedObject(r);
                var pc = soR.FindProperty("m_CastShadows");
                var pe = soR.FindProperty("m_ReceiveShadows");
                if (pc != null) pc.intValue = 0;   // Off
                if (pe != null) pe.intValue = 0;
                soR.ApplyModifiedPropertiesWithoutUndo();
                off++;
                L("  noShadow: " + n + " bounds c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2"));
            }
            L("  灯具关投影数=" + off);

            // 2) 线性灯：回到灯具下方，加高成 0.5m 的发光面，贴近天花
            int n2 = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (!l.name.StartsWith("LinearWash", StringComparison.Ordinal)) continue;
                var p = l.transform.position;
                l.transform.position = new Vector3(p.x, 2.42f, p.z);
                var e = l.transform.eulerAngles;
                l.transform.eulerAngles = new Vector3(352f, e.y, e.z);
                l.areaSize = new Vector2(1.8f, 0.45f);
                l.intensity = 0.45f;
                n2++;
            }
            L("  线性灯 y=2.42 tiltX=352 areaSize=(1.8,0.45) intensity=0.45 数量=" + n2);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[275] done -> " + LOG);
    }

    // ================= 276 导出 LightmapParameters / SSAO 属性名 =================
    [MenuItem("Tools/Art/BSL2/276 Dump LP And SSAO Props")]
    static void DumpLpSsao()
    {
        sb.Length = 0;
        L("== 276 dump LP and SSAO props " + DateTime.Now.ToString("s"));
        try
        {
            var lp = AssetDatabase.LoadAssetAtPath<LightmapParameters>("Assets/Settings/BSL2_LightmapParams.lighting");
            if (lp != null)
            {
                var so = new SerializedObject(lp);
                var it = so.GetIterator();
                L("[LightmapParameters]");
                while (it.NextVisible(true))
                    if (it.propertyType == SerializedPropertyType.Integer || it.propertyType == SerializedPropertyType.Float || it.propertyType == SerializedPropertyType.Boolean)
                        L("   " + it.propertyPath + " = " + (it.propertyType == SerializedPropertyType.Boolean ? it.boolValue.ToString() : it.propertyType == SerializedPropertyType.Integer ? it.intValue.ToString() : it.floatValue.ToString("F3")));
            }
            var rd = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>("Assets/Settings/URP/URP_Renderer.asset");
            foreach (var f in rd.rendererFeatures)
            {
                if (f == null) continue;
                L("[Feature] " + f.GetType().FullName + " / " + f.name);
                var so2 = new SerializedObject(f);
                var it2 = so2.GetIterator();
                while (it2.NextVisible(true))
                    if (it2.propertyType == SerializedPropertyType.Integer || it2.propertyType == SerializedPropertyType.Float || it2.propertyType == SerializedPropertyType.Boolean || it2.propertyType == SerializedPropertyType.Enum)
                        L("   " + it2.propertyPath + " = " + (it2.propertyType == SerializedPropertyType.Boolean ? it2.boolValue.ToString() : it2.propertyType == SerializedPropertyType.Float ? it2.floatValue.ToString("F3") : it2.intValue.ToString()));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[276] done -> " + LOG);
    }


    // ================= 274 补齐官方四项 + 提高采样重烘 =================
    [MenuItem("Tools/Art/BSL2/274 Apply Official Fixes Rebake")]
    static void ApplyOfficial()
    {
        sb.Length = 0;
        L("== 274 apply official fixes + rebake " + DateTime.Now.ToString("s"));
        try
        {
            // ---- A) Lightmap Parameters：Anti-aliasing Samples = 16 (4x4 超采样) ----
            string lpPath = "Assets/Settings/BSL2_LightmapParams.lighting";
            var lp = AssetDatabase.LoadAssetAtPath<LightmapParameters>(lpPath);
            if (lp == null)
            {
                lp = new LightmapParameters();
                AssetDatabase.CreateAsset(lp, lpPath);
                L("  created " + lpPath);
            }
            var soLp = new SerializedObject(lp);
            var pa = soLp.FindProperty("m_AntiAliasingSamples");
            if (pa != null) { pa.intValue = 16; L("  m_AntiAliasingSamples = 16"); }
            else L("  (no m_AntiAliasingSamples)");
            soLp.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(lp);

            int assigned = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                var soR = new SerializedObject(r);
                var pr = soR.FindProperty("m_LightmapParameters");
                if (pr == null) continue;
                pr.objectReferenceValue = lp;
                soR.ApplyModifiedPropertiesWithoutUndo();
                assigned++;
            }
            L("  挂 LightmapParameters 的渲染器=" + assigned);

            // ---- B) URP 双三次光照贴图采样 ----
            string urpPath = "Assets/Settings/URP/URP_Asset.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(urpPath);
            var soU = new SerializedObject(urp);
            var it = soU.GetIterator();
            var hits = new List<string>();
            while (it.NextVisible(true))
                if (it.propertyPath.IndexOf("icubic", StringComparison.OrdinalIgnoreCase) >= 0
                    || it.propertyPath.IndexOf("Lightmap", StringComparison.OrdinalIgnoreCase) >= 0)
                    hits.Add(it.propertyPath + "(" + it.propertyType + ")");
            L("  URP 里含 bicubic/Lightmap 的属性: " + (hits.Count == 0 ? "无" : string.Join(", ", hits)));
            foreach (var nm in new[] { "m_UseBicubicLightmapSampling", "m_BicubicLightmapSampling", "m_UseBicubicLightmaps" })
            {
                var pr2 = soU.FindProperty(nm);
                if (pr2 != null && pr2.propertyType == SerializedPropertyType.Boolean)
                { pr2.boolValue = true; L("  开启 " + nm); }
            }
            soU.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);

            // ---- C) SSAO Renderer Feature ----
            string rdPath = "Assets/Settings/URP/URP_Renderer.asset";
            var rd = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>(rdPath);
            bool hasSsao = false;
            foreach (var f in rd.rendererFeatures) if (f != null && f.GetType().Name.Contains("AmbientOcclusion")) hasSsao = true;
            if (!hasSsao)
            {
                var t = System.Type.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion, Unity.RenderPipelines.Universal.Runtime");
                if (t == null) L("  (找不到 ScreenSpaceAmbientOcclusion 类型)");
                else
                {
                    var feat = ScriptableObject.CreateInstance(t) as UnityEngine.Rendering.Universal.ScriptableRendererFeature;
                    feat.name = "SSAO";
                    AssetDatabase.AddObjectToAsset(feat, rd);
                    rd.rendererFeatures.Add(feat);
                    var soF = new SerializedObject(feat);
                    foreach (var nm in new[] { "m_Settings.m_Intensity", "m_Settings.m_Radius", "m_Settings.m_Samples", "m_Settings.m_Downsample", "m_Settings.m_FalloffDistance", "m_Settings.m_DirectLightingStrength", "m_Settings.m_Source" })
                    {
                        var pr3 = soF.FindProperty(nm);
                        if (pr3 == null) { L("    (no " + nm + ")"); continue; }
                        if (nm.EndsWith("m_Intensity")) pr3.floatValue = 1.0f;
                        else if (nm.EndsWith("m_Radius")) pr3.floatValue = 0.6f;
                        else if (nm.EndsWith("m_Samples")) pr3.intValue = 1;   // Medium
                        else if (nm.EndsWith("m_Downsample")) pr3.boolValue = false;
                        else if (nm.EndsWith("m_FalloffDistance")) pr3.floatValue = 30f;
                        else if (nm.EndsWith("m_DirectLightingStrength")) pr3.floatValue = 0.25f;
                        L("    " + nm + " 已设");
                    }
                    soF.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(rd);
                    AssetDatabase.SaveAssets();
                    L("  已添加 SSAO 到 " + rdPath);
                }
            }
            else L("  SSAO 已存在");

            // ---- D) 烘焙采样拉高（保持低分辨率以控制时间）----
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            Lightmapping.lightingSettings = ls;
            var so4 = new SerializedObject(ls);
            void SetI(string n, int v) { var p = so4.FindProperty(n); if (p != null) { p.intValue = v; L("  " + n + "=" + v); } else L("  (no " + n + ")"); }
            void SetF(string n, float v) { var p = so4.FindProperty(n); if (p != null) { p.floatValue = v; L("  " + n + "=" + v); } else L("  (no " + n + ")"); }
            void SetB(string n, bool v) { var p = so4.FindProperty(n); if (p != null) { p.boolValue = v; L("  " + n + "=" + v); } else L("  (no " + n + ")"); }
            SetF("m_BakeResolution", 40f);
            SetI("m_LightmapMaxSize", 1024);
            SetI("m_PVRDirectSampleCount", 256);
            SetI("m_PVRSampleCount", 1024);
            SetI("m_PVREnvironmentSampleCount", 64);
            SetI("m_PVRBounces", 4);
            SetB("m_AO", false);
            so4.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ls);
            AssetDatabase.SaveAssets();

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[274] done -> " + LOG);
    }


    // ================= 273 烘焙质量相关现状盘点 =================
    [MenuItem("Tools/Art/BSL2/273 Bake Quality Audit")]
    static void BakeAudit()
    {
        sb.Length = 0;
        L("== 273 bake quality audit " + DateTime.Now.ToString("s"));
        try
        {
            // 1) Lightmap Parameters
            var lps = new HashSet<string>();
            int withLp = 0, total = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                total++;
                var soR = new SerializedObject(r);
                var pr = soR.FindProperty("m_LightmapParameters");
                var lp = pr == null ? null : pr.objectReferenceValue;
                if (lp != null) { withLp++; lps.Add(lp.name + "(" + AssetDatabase.GetAssetPath(lp) + ")"); }
            }
            L("[LightmapParameters] 活动渲染器=" + total + " 挂了参数的=" + withLp + " 种类=" + lps.Count);
            foreach (var x in lps) L("   " + x);
            foreach (var g in AssetDatabase.FindAssets("t:LightmapParameters"))
                L("   工程内资源: " + AssetDatabase.GUIDToAssetPath(g));

            // 2) URP Asset：双三次采样
            L("");
            L("[URP ASSET]");
            foreach (var g in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var a = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(p);
                if (a == null) continue;
                var so = new SerializedObject(a);
                L("  " + p);
                foreach (var n in new[] { "m_UseBicubicLightmapSampling", "m_MainLightRenderingMode", "m_AdditionalLightsRenderingMode",
                                          "m_MSAA", "m_SupportsHDR", "m_ColorGradingMode", "m_ShadowCascadeCount" })
                {
                    var pr = so.FindProperty(n);
                    if (pr == null) L("    (no " + n + ")");
                    else if (pr.propertyType == SerializedPropertyType.Boolean) L("    " + n + " = " + pr.boolValue);
                    else if (pr.propertyType == SerializedPropertyType.Integer || pr.propertyType == SerializedPropertyType.Enum) L("    " + n + " = " + pr.intValue);
                    else if (pr.propertyType == SerializedPropertyType.Float) L("    " + n + " = " + pr.floatValue.ToString("F3"));
                }
            }

            // 3) Renderer Data / SSAO
            L("");
            L("[RENDERER DATA / SSAO]");
            foreach (var g in AssetDatabase.FindAssets("t:UniversalRendererData"))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var rd = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>(p);
                if (rd == null) continue;
                L("  " + p + " features=" + rd.rendererFeatures.Count);
                foreach (var f in rd.rendererFeatures)
                    L("     - " + (f == null ? "null" : f.GetType().Name + " / " + f.name));
            }

            // 4) 当前渲染器实际使用的 URP asset
            var rpAsset = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            L("");
            L("  currentRenderPipeline=" + (rpAsset == null ? "null" : AssetDatabase.GetAssetPath(rpAsset)));

            // 5) 灯的 Baked Shadow Angle / Radius
            L("");
            L("[BAKED SHADOW ANGLE]");
            int shown = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (shown >= 6) break;
                L("  " + l.name + " type=" + l.type + " shadows=" + l.shadows + " shadowRadius=" + l.shadowRadius.ToString("F3"));
                shown++;
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[273] done -> " + LOG);
    }


    // ================= 272 线性灯抬到贴天花并重烘 =================
    [MenuItem("Tools/Art/BSL2/272 Linear Wash Raise Rebake")]
    static void LinearWashRaise()
    {
        sb.Length = 0;
        L("== 272 linear wash raise rebake " + DateTime.Now.ToString("s"));
        try
        {
            float newY = 2.78f;
            float tiltX = 345f;
            float inten = 0.6f;
            int n = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (!l.name.StartsWith("LinearWash", StringComparison.Ordinal)) continue;
                var p = l.transform.position;
                l.transform.position = new Vector3(p.x, newY, p.z);
                var e = l.transform.eulerAngles;
                l.transform.eulerAngles = new Vector3(tiltX, e.y, e.z);
                l.intensity = inten;
                l.areaSize = new Vector2(1.8f, 0.15f);
                n++;
            }
            L("  raised=" + n + " y=" + newY + " tiltX=" + tiltX + " intensity=" + inten);
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[272] done -> " + LOG);
    }


    // ================= 270 调线性洗墙灯强度并重烘 =================
    [MenuItem("Tools/Art/BSL2/270 Linear Wash Intensity 0.6 Rebake")]
    static void LinearWashRebake()
    {
        sb.Length = 0;
        L("== 270 linear wash intensity rebake " + DateTime.Now.ToString("s"));
        try
        {
            float target = 0.6f;
            int n = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (!l.name.StartsWith("LinearWash", StringComparison.Ordinal)) continue;
                l.intensity = target; n++;
            }
            L("  set intensity=" + target + " on " + n + " lights");
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[270] done -> " + LOG);
    }

    // ================= 271 带后处理的渲染 =================
    static void PerspShotPost(string name, Vector3 pos, Vector3 lookAt, float fov)
    {
        var go = new GameObject("__f232ppcam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 80f;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);
            var src = Camera.main;
            var dd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            dd.renderPostProcessing = true;
            if (src != null)
            {
                var sd = src.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (sd != null) { dd.renderShadows = sd.renderShadows; dd.antialiasing = sd.antialiasing; dd.antialiasingQuality = sd.antialiasingQuality; }
                var vol = src.GetComponent<UnityEngine.Rendering.Volume>();
                if (vol != null && vol.sharedProfile != null)
                {
                    var v2 = go.AddComponent<UnityEngine.Rendering.Volume>();
                    v2.sharedProfile = vol.sharedProfile; v2.weight = vol.weight; v2.priority = vol.priority;
                }
            }
            int w = 1600, h = 900;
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

    [MenuItem("Tools/Art/BSL2/271 Render With Post")]
    static void RenderWithPost()
    {
        sb.Length = 0;
        L("== 271 render with post " + DateTime.Now.ToString("s"));
        try
        {
            PerspShotPost("pp_wide", new Vector3(1.089f, 2.61f, -3.31f), new Vector3(0.689f, 2.396f, -2.419f), 60f);
            PerspShotPost("pp_walltop_n", new Vector3(-1.0f, 1.55f, 0.5f), new Vector3(-1.0f, 2.55f, -3.9f), 60f);
            PerspShotPost("pp_walltop_w", new Vector3(-1.5f, 1.55f, 0.0f), new Vector3(-6.2f, 2.55f, 0.0f), 60f);
            PerspShotPost("pp_walltop_s", new Vector3(-1.0f, 1.55f, 0.5f), new Vector3(-1.0f, 2.55f, 3.9f), 60f);
            PerspShotPost("pp_walltop_e", new Vector3(-1.5f, 1.55f, 0.0f), new Vector3(3.0f, 2.55f, 0.0f), 60f);
            PerspShotPost("pp_corner", new Vector3(-3.0f, 1.55f, 1.5f), new Vector3(-6.2f, 2.5f, -3.95f), 55f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[271] done -> " + LOG);
    }


    // ================= 269 修正面光源尺寸并重启试烘 =================
    [MenuItem("Tools/Art/BSL2/269 Fix Area Size Rebake")]
    static void FixAreaSize()
    {
        sb.Length = 0;
        L("== 269 fix area size rebake " + DateTime.Now.ToString("s"));
        try
        {
            try { if (Lightmapping.isRunning) { Lightmapping.Cancel(); L("  canceled running bake"); } } catch (Exception ex) { L("  cancel err " + ex.Message); }
            EditorApplication.update -= LinTick;

            int n = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (!l.name.StartsWith("LinearWash", StringComparison.Ordinal)) continue;
                l.areaSize = new Vector2(1.8f, 0.15f);
                l.intensity = 2.0f;
                n++;
                if (n <= 3)
                {
                    var so3 = new SerializedObject(l);
                    var pa = so3.FindProperty("m_AreaSize");
                    L("  " + l.name + " type=" + l.type + " areaSize=" + l.areaSize.ToString("F2") + " intensity=" + l.intensity.ToString("F2")
                        + " m_AreaSize=" + (pa == null ? "null" : pa.vector2Value.ToString("F2")));
                }
            }
            L("  fixed=" + n);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested " + DateTime.Now.ToString("s"));
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[269] done -> " + LOG);
    }


    // ================= 267 线性洗墙灯（矩形面光源）+ 低质量试烘 =================
    const string LS_PATH = "Assets/Settings/BSL2_LightingSettings.lighting";
    const string BAKE_STATE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_lin_state.txt";
    const string BAKE_DONE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_lin_done.txt";
    static bool linSeenRunning = false;

    [MenuItem("Tools/Art/BSL2/267 Linear Wash Setup And Bake")]
    static void LinearWashSetup()
    {
        sb.Length = 0;
        L("== 267 linear wash setup + low quality bake " + DateTime.Now.ToString("s"));
        try
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scene/Test/Lab_BSL2.unity") { L("FATAL 不是 Lab_BSL2"); Flush(); return; }

            // 1) 停用旧 Spot，建同位置同朝向的矩形面光源
            var lights = new List<Light>();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                if (l.name.StartsWith("WallWash", StringComparison.Ordinal)) lights.Add(l);
            lights.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
            var root = GameObject.Find("Lights");
            int made = 0;
            foreach (var l in lights)
            {
                l.enabled = false;
                string nm = l.name.Replace("WallWash", "LinearWash");
                var old = GameObject.Find(nm);
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
                var go = new GameObject(nm);
                if (root != null) go.transform.SetParent(root.transform, true);
                go.transform.position = l.transform.position;
                go.transform.rotation = l.transform.rotation;
                var nl = go.AddComponent<Light>();
                nl.type = LightType.Area;
                nl.lightmapBakeType = LightmapBakeType.Baked;
                nl.color = l.color;
                nl.intensity = 2.0f;          // 面积 1.8x0.15=0.27m2，0.55/0.27≈2.0
                nl.range = l.range;
                nl.shadows = LightShadows.None;
                var so2 = new SerializedObject(nl);
            }
            // 用 SerializedObject 写 m_Shape / m_Arc / 尺寸
            foreach (var l in lights)
            {
                var go = GameObject.Find(l.name.Replace("WallWash", "LinearWash"));
                if (go == null) continue;
                var nl = go.GetComponent<Light>();
                var so3 = new SerializedObject(nl);
                var pw = so3.FindProperty("m_Shape");
                var ph = so3.FindProperty("m_Height");
                var pwi = so3.FindProperty("m_Width");
                L("  " + nl.name + " props: m_Shape=" + (pw == null ? "null" : pw.intValue.ToString())
                    + " m_Height=" + (ph == null ? "null" : ph.floatValue.ToString("F2"))
                    + " m_Width=" + (pwi == null ? "null" : pwi.floatValue.ToString("F2")));
                if (pw != null) pw.intValue = 0;      // 0 = Rectangle
                if (ph != null) ph.floatValue = 0.15f;
                if (pwi != null) pwi.floatValue = 1.8f;
                so3.ApplyModifiedPropertiesWithoutUndo();
                made++;
            }
            L("  停用 Spot=" + lights.Count + " 新建 LinearWash=" + made);

            // 2) 低质量参数
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            Lightmapping.lightingSettings = ls;
            var so4 = new SerializedObject(ls);
            void SetF(string n, float v) { var p = so4.FindProperty(n); if (p != null) { p.floatValue = v; L("  " + n + "=" + v); } else L("  (no " + n + ")"); }
            void SetI(string n, int v) { var p = so4.FindProperty(n); if (p != null) { p.intValue = v; L("  " + n + "=" + v); } else L("  (no " + n + ")"); }
            void SetB(string n, bool v) { var p = so4.FindProperty(n); if (p != null) { p.boolValue = v; L("  " + n + "=" + v); } else L("  (no " + n + ")"); }
            SetF("m_BakeResolution", 40f);
            SetI("m_LightmapMaxSize", 1024);
            SetI("m_PVRDirectSampleCount", 16);
            SetI("m_PVRSampleCount", 64);
            SetI("m_PVREnvironmentSampleCount", 16);
            SetI("m_PVRBounces", 2);
            SetB("m_AO", false);
            so4.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ls);
            AssetDatabase.SaveAssets();

            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));

            // 3) 启动异步烘焙
            if (File.Exists(BAKE_DONE)) File.Delete(BAKE_DONE);
            linSeenRunning = false;
            File.WriteAllText(BAKE_STATE, "requested " + DateTime.Now.ToString("s"));
            EditorApplication.update -= LinTick;
            EditorApplication.update += LinTick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(BAKE_DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[267] done -> " + LOG);
    }

    static void LinTick()
    {
        bool run = false; try { run = Lightmapping.isRunning; } catch { }
        if (run) linSeenRunning = true;
        if (!run && linSeenRunning)
        {
            EditorApplication.update -= LinTick;
            try { File.WriteAllText(BAKE_DONE, "done " + DateTime.Now.ToString("s")); } catch { }
        }
    }

    [MenuItem("Tools/Art/BSL2/268 Linear Wash Render")]
    static void LinearWashRender()
    {
        sb.Length = 0;
        L("== 268 linear wash render " + DateTime.Now.ToString("s"));
        try
        {
            PerspShot("lw_wide", new Vector3(1.089f, 2.61f, -3.31f), new Vector3(0.689f, 2.396f, -2.419f), 60f);
            PerspShot("lw_walltop_n", new Vector3(-1.0f, 1.55f, 0.5f), new Vector3(-1.0f, 2.55f, -3.9f), 60f);
            PerspShot("lw_walltop_w", new Vector3(-1.5f, 1.55f, 0.0f), new Vector3(-6.2f, 2.55f, 0.0f), 60f);
            PerspShot("lw_walltop_s", new Vector3(-1.0f, 1.55f, 0.5f), new Vector3(-1.0f, 2.55f, 3.9f), 60f);
            PerspShot("lw_walltop_e", new Vector3(-1.5f, 1.55f, 0.0f), new Vector3(3.0f, 2.55f, 0.0f), 60f);
            PerspShot("lw_corner", new Vector3(-3.0f, 1.55f, 1.5f), new Vector3(-6.2f, 2.5f, -3.95f), 55f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[268] done -> " + LOG);
    }


    // ================= 266 洗墙灯与烘焙设置清单 =================
    [MenuItem("Tools/Art/BSL2/266 WallWash And Bake Settings")]
    static void DumpWash()
    {
        sb.Length = 0;
        L("== 266 wallwash and bake settings " + DateTime.Now.ToString("s"));
        try
        {
            var ws = new List<Light>();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                if (l.name.StartsWith("WallWash", StringComparison.Ordinal)) ws.Add(l);
            ws.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
            L("[WallWash] count=" + ws.Count);
            foreach (var l in ws)
                L("  " + l.name + " type=" + l.type + " mode=" + l.lightmapBakeType
                    + " pos=" + l.transform.position.ToString("F2") + " rot=" + l.transform.eulerAngles.ToString("F1")
                    + " range=" + l.range.ToString("F2") + " spotAngle=" + l.spotAngle.ToString("F0")
                    + " intensity=" + l.intensity.ToString("F2") + " color=" + l.color.ToString("F2")
                    + " shadows=" + l.shadows + " parent=" + (l.transform.parent == null ? "-" : l.transform.parent.name));

            L("");
            L("[ALL LIGHTS]");
            var cnt = new Dictionary<string, int>();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                string k = (l.name.StartsWith("WallWash", StringComparison.Ordinal) ? "WallWash" : l.name) + "/" + l.type + "/" + l.lightmapBakeType;
                if (!cnt.ContainsKey(k)) cnt[k] = 0; cnt[k]++;
            }
            foreach (var kv in cnt) L("  " + kv.Key + " x" + kv.Value);

            L("");
            L("[LIGHTING SETTINGS]");
            var ls = Lightmapping.lightingSettings;
            if (ls != null)
            {
                L("  asset=" + AssetDatabase.GetAssetPath(ls));
                var so2 = new SerializedObject(ls);
                var it2 = so2.GetIterator();
                while (it2.NextVisible(true))
                {
                    if (it2.propertyType == SerializedPropertyType.Float || it2.propertyType == SerializedPropertyType.Integer)
                        L("   " + it2.propertyPath + " = " + (it2.propertyType == SerializedPropertyType.Integer ? it2.intValue.ToString() : it2.floatValue.ToString("F3")));
                    else if (it2.propertyType == SerializedPropertyType.Boolean)
                        L("   " + it2.propertyPath + " = " + it2.boolValue);
                    else if (it2.propertyType == SerializedPropertyType.Enum)
                        L("   " + it2.propertyPath + " = " + it2.enumValueIndex);
                }
            }
            else L("  (null)");
            L("  LightmapSettings.lightmaps=" + (LightmapSettings.lightmaps == null ? 0 : LightmapSettings.lightmaps.Length)
                + " mode=" + LightmapSettings.lightmapsMode + " env=" + RenderSettings.ambientMode
                + " envInt=" + RenderSettings.ambientIntensity.ToString("F2")
                + " envColor=" + RenderSettings.ambientLight.ToString("F3"));
            L("  scene=" + SceneManager.GetActiveScene().path);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[266] done -> " + LOG);
    }


    // ================= 265 镜子法线排查 + 紫斑遮盖片重建 =================
    [MenuItem("Tools/Art/BSL2/265 Mirror Normals And Purple Cover")]
    static void MirrorNormals()
    {
        sb.Length = 0;
        L("== 265 mirror normals + purple cover " + DateTime.Now.ToString("s"));
        try
        {
            var wall = FindMR("E60_Dispensers_Wall");
            var mesh = wall.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices; var nrm = mesh.normals; var tan = mesh.tangents;
            var M = wall.transform.localToWorldMatrix;
            var idx = mesh.GetIndices(3);
            L("  mirror sub3 tris=" + idx.Length / 3);
            for (int t = 0; t < idx.Length; t += 3)
            {
                var sb2 = new System.Text.StringBuilder();
                for (int k = 0; k < 3; k++)
                {
                    int vi = idx[t + k];
                    Vector3 wp = M.MultiplyPoint3x4(verts[vi]);
                    Vector3 wn = M.MultiplyVector(nrm[vi]).normalized;
                    sb2.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        " v{0} p=({1:F3},{2:F3},{3:F3}) n=({4:F2},{5:F2},{6:F2})", vi, wp.x, wp.y, wp.z, wn.x, wn.y, wn.z));
                }
                L("   tri" + (t / 3) + sb2.ToString());
            }
            var mm = wall.sharedMaterials[3];
            L("  M_Mirror: bump=" + (mm.HasProperty("_BumpMap") && mm.GetTexture("_BumpMap") != null ? mm.GetTexture("_BumpMap").name : "null")
                + " normalMap=" + (mm.HasProperty("_NormalMap") && mm.GetTexture("_NormalMap") != null ? mm.GetTexture("_NormalMap").name : "null")
                + " metallicMap=" + (mm.HasProperty("_MetallicGlossMap") && mm.GetTexture("_MetallicGlossMap") != null ? mm.GetTexture("_MetallicGlossMap").name : "null")
                + " occlusion=" + (mm.HasProperty("_OcclusionMap") && mm.GetTexture("_OcclusionMap") != null ? mm.GetTexture("_OcclusionMap").name : "null")
                + " kw=" + string.Join(",", mm.shaderKeywords));

            // 紫斑遮盖片：世界 x[2.39,2.53] y[1.635,1.695]
            var basin = FindMR("E60_Sink_Basin");
            var so = basin.lightmapScaleOffset;
            int lm = basin.lightmapIndex;
            string lmp = "Assets/Scene/Test/Lab_BSL2/Lightmap-1_comp_light.exr";
            var imp = AssetImporter.GetAtPath(lmp) as TextureImporter;
            bool was = imp.isReadable;
            if (!was) { imp.isReadable = true; imp.SaveAndReimport(); }
            var ltex = AssetDatabase.LoadAssetAtPath<Texture2D>(lmp);
            Vector2 lmUv = new Vector2(0.3971f, 0.8809f);
            var samples = new List<(float dev, float lum, Vector2 uv)>();
            for (int a = -60; a <= 60; a += 4)
                for (int b = -60; b <= 60; b += 4)
                {
                    Vector2 u = lmUv + new Vector2(a * 0.0004f, b * 0.0004f);
                    if (u.x < 0.01f || u.x > 0.99f || u.y < 0.01f || u.y > 0.99f) continue;
                    Color c = ltex.GetPixelBilinear(u.x, u.y);
                    float sum = c.r + c.g + c.b;
                    if (sum < 0.05f) continue;
                    float dev = Mathf.Max(Mathf.Abs(c.r / sum - 0.3190f), Mathf.Max(Mathf.Abs(c.g / sum - 0.3333f), Mathf.Abs(c.b / sum - 0.3477f)));
                    samples.Add((dev, sum, u));
                }
            float medLum = 0f;
            if (samples.Count > 0) { var ls = new List<float>(); foreach (var x in samples) ls.Add(x.lum); ls.Sort(); medLum = ls[ls.Count / 2]; }
            Vector2 pick = lmUv; float bestScore = 1e9f;
            foreach (var x in samples)
            {
                float score = x.dev * 10f + Mathf.Abs(x.lum - medLum) / Mathf.Max(medLum, 1e-3f);
                if (x.dev < 0.012f && score < bestScore) { bestScore = score; pick = x.uv; }
            }
            Color pc = ltex.GetPixelBilinear(pick.x, pick.y);
            L("  紫斑 lmuv=" + lmUv.ToString("F4") + " 采样=" + samples.Count + " 中值亮度=" + medLum.ToString("F3") + " 选中=" + pick.ToString("F5") + " rgb=" + pc.ToString("F3"));
            if (!was) { imp.isReadable = false; imp.SaveAndReimport(); }

            Vector2 coverUv2 = new Vector2((pick.x - so.z) / so.x, (pick.y - so.w) / so.y);
            var old = GameObject.Find("E60_PurpleCover");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            float x0 = 2.39f, x1 = 2.53f, y0 = 1.635f, y1 = 1.695f, z = 3.938f - 0.003f;
            var m2 = new Mesh { name = "E60_PurpleCover" };
            m2.vertices = new[] { new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z) };
            m2.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m2.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m2.uv = new[] { Vector2.zero, new Vector2(1, 0), Vector2.one, new Vector2(0, 1) };
            m2.uv2 = new[] { coverUv2, coverUv2, coverUv2, coverUv2 };
            m2.tangents = new[] { new Vector4(-1, 0, 0, 1), new Vector4(-1, 0, 0, 1), new Vector4(-1, 0, 0, 1), new Vector4(-1, 0, 0, 1) };
            m2.RecalculateBounds();
            AssetDatabase.CreateAsset(m2, "Assets/Scene/Test/Generated/E60_PurpleCover.asset");
            var go = new GameObject("E60_PurpleCover");
            go.transform.SetParent(basin.transform.parent, true);
            go.AddComponent<MeshFilter>().sharedMesh = m2;
            var r2 = go.AddComponent<MeshRenderer>();
            r2.sharedMaterial = basin.sharedMaterials[0];
            r2.lightmapIndex = lm;
            r2.lightmapScaleOffset = so;
            r2.lightProbeUsage = basin.lightProbeUsage;
            r2.reflectionProbeUsage = basin.reflectionProbeUsage;
            r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            L("  cover bounds c=" + r2.bounds.center.ToString("F3") + " s=" + r2.bounds.size.ToString("F3"));

            PerspShot("mn_purple", new Vector3(2.44f, 1.65f, 3.10f), new Vector3(2.44f, 1.65f, 3.90f), 35f);
            PerspShot("mn_mirror", new Vector3(2.49f, 1.88f, 2.95f), new Vector3(2.49f, 1.88f, 3.94f), 45f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[265] done -> " + LOG);
    }


    // ================= 264 导出探针立方体面 + 紫斑重定位 =================
    [MenuItem("Tools/Art/BSL2/264 Dump Cube Faces")]
    static void DumpCube()
    {
        sb.Length = 0;
        L("== 264 dump cube faces " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var rp = UnityEngine.Object.FindObjectOfType<ReflectionProbe>();
            var cube = rp.customBakedTexture as Cubemap;
            if (cube == null) { L("ERR no cubemap"); Flush(); return; }
            L("  cube " + cube.name + " " + cube.width + " fmt=" + cube.format + " mips=" + cube.mipmapCount + " readable=" + cube.isReadable);
            string[] names = { "+X", "-X", "+Y", "-Y", "+Z", "-Z" };
            for (int f = 0; f < 6; f++)
            {
                var px = cube.GetPixels((CubemapFace)f, 0);
                int w = cube.width;
                var tex = new Texture2D(w, w, TextureFormat.RGBA32, false);
                var conv = new Color[px.Length];
                for (int i = 0; i < px.Length; i++)
                {
                    var c = px[i];
                    conv[i] = new Color(Mathf.Clamp01(c.r / (c.r + 0.6f)), Mathf.Clamp01(c.g / (c.g + 0.6f)), Mathf.Clamp01(c.b / (c.b + 0.6f)), 1f);
                }
                tex.SetPixels(conv); tex.Apply();
                File.WriteAllBytes(Path.Combine(OUT, "cube_" + names[f].Replace("+", "p").Replace("-", "m") + ".png"), tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                float mr = 0, mg = 0, mb = 0;
                for (int i = 0; i < px.Length; i++) { mr += px[i].r; mg += px[i].g; mb += px[i].b; }
                L("  face " + names[f] + " mean=(" + (mr / px.Length).ToString("F3") + "," + (mg / px.Length).ToString("F3") + "," + (mb / px.Length).ToString("F3") + ")");
            }

            // 镜子：关盒体投影
            var cam2 = new Vector3(2.49f, 1.88f, 2.95f);
            var look2 = new Vector3(2.49f, 1.88f, 3.94f);
            bool ob = rp.boxProjection;
            rp.boxProjection = false;
            PerspShot("cube_mirror_noBox", cam2, look2, 45f);
            rp.boxProjection = ob;
            float oi = rp.intensity; rp.intensity = 1.0f;
            PerspShot("cube_mirror_int1", cam2, look2, 45f);
            rp.intensity = oi;

            // 紫斑正确位置：世界 (2.457, 1.662)
            var basin = FindMR("E60_Sink_Basin");
            var so = basin.lightmapScaleOffset;
            var mesh = basin.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices; var uv2 = mesh.uv2; var M = basin.transform.localToWorldMatrix;
            var wi = M.inverse;
            Ray ray = new Ray(new Vector3(2.457f, 1.662f, 3.10f), Vector3.forward);
            Ray lr = new Ray(wi.MultiplyPoint(ray.origin), wi.MultiplyVector(ray.direction).normalized);
            float best = 1e9f; int bt = -1;
            var tris = mesh.triangles;
            for (int t = 0; t < tris.Length; t += 3)
            {
                if (!RayTri(lr, verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]], out float d)) continue;
                if (d < best) { best = d; bt = t; }
            }
            L("  purple2 tri=" + bt + " dist=" + best.ToString("F3"));
            if (bt >= 0)
            {
                Vector3 wp = M.MultiplyPoint3x4(lr.GetPoint(best));
                L("  purple2 world=" + wp.ToString("F4"));
                for (int k = 0; k < 3; k++)
                {
                    Vector2 q = uv2[tris[bt + k]];
                    L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "    v{0} uv2=({1:F5},{2:F5}) lmuv=({3:F5},{4:F5})", tris[bt + k], q.x, q.y, q.x * so.x + so.z, q.y * so.y + so.w));
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[264] done -> " + LOG);
    }


    // ================= 263 复验镜子 + 紫斑精确定位 =================
    [MenuItem("Tools/Art/BSL2/263 Recheck Mirror Purple")]
    static void Recheck()
    {
        sb.Length = 0;
        L("== 263 recheck mirror purple " + DateTime.Now.ToString("s"));
        try
        {
            var wall = FindMR("E60_Dispensers_Wall");
            L("  E60_Dispensers_Wall reflectionProbeUsage=" + wall.reflectionProbeUsage
                + " lightProbeUsage=" + wall.lightProbeUsage + " layer=" + wall.gameObject.layer);
            var rp = UnityEngine.Object.FindObjectOfType<ReflectionProbe>();
            L("  probe pos=" + rp.transform.position.ToString("F2") + " size=" + rp.size.ToString("F2")
                + " blend=" + rp.blendDistance.ToString("F2") + " importance=" + rp.importance
                + " cullingMask=" + rp.cullingMask + " intensity=" + rp.intensity.ToString("F2"));
            L("  renderer bounds c=" + wall.bounds.center.ToString("F2") + " s=" + wall.bounds.size.ToString("F2"));

            PerspShot("rc_mirror", new Vector3(2.49f, 1.88f, 2.95f), new Vector3(2.49f, 1.88f, 3.94f), 45f);

            // 紫斑：按 fx_purple 图像坐标 (1030,210) 反推
            var camPos = new Vector3(2.44f, 1.65f, 3.10f);
            var lookAt = new Vector3(2.44f, 1.65f, 3.90f);
            float fov = 35f, aspect = 16f / 9f;
            var fwd = (lookAt - camPos).normalized;
            var right = Vector3.Cross(Vector3.up, fwd).normalized;
            var up = Vector3.Cross(fwd, right).normalized;
            float th = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            var pts = new (string, float, float)[]
            {
                ("p0", 1030f/1600f, 210f/900f), ("pL", 990f/1600f, 210f/900f), ("pR", 1070f/1600f, 210f/900f),
                ("pU", 1030f/1600f, 190f/900f), ("pD", 1030f/1600f, 230f/900f),
            };
            var all = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            foreach (var pt in pts)
            {
                float nx = (pt.Item2 * 2f - 1f) * th * aspect;
                float ny = (1f - pt.Item3 * 2f) * th;
                Vector3 dir = (fwd + right * nx + up * ny).normalized;
                Ray ray = new Ray(camPos, dir);
                var hits = new List<(float, string)>();
                foreach (var r in all)
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    if (r.name.StartsWith("COL_", StringComparison.Ordinal)) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mesh = mf.sharedMesh;
                    var M = r.transform.localToWorldMatrix; var wi = M.inverse;
                    Ray lr = new Ray(wi.MultiplyPoint(ray.origin), wi.MultiplyVector(ray.direction).normalized);
                    if (!mesh.bounds.IntersectRay(lr, out float _)) continue;
                    var verts = mesh.vertices; var tris = mesh.triangles;
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        if (!RayTri(lr, verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]], out float d)) continue;
                        float wd = Vector3.Distance(M.MultiplyPoint3x4(lr.GetPoint(d)), ray.origin);
                        if (wd > 3f) continue;
                        int sub = 0, acc = 0;
                        for (int si = 0; si < mesh.subMeshCount; si++)
                        { int cnt = (int)mesh.GetIndexCount(si); if (t < acc + cnt) { sub = si; break; } acc += cnt; }
                        var mat = sub < r.sharedMaterials.Length ? r.sharedMaterials[sub] : null;
                        Vector3 wp = M.MultiplyPoint3x4(lr.GetPoint(d));
                        hits.Add((wd, r.name + " sub=" + sub + " mat=" + (mat == null ? "null" : mat.name)
                            + " lm=" + r.lightmapIndex + " hit=" + wp.ToString("F4")));
                    }
                }
                hits.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                L("  [" + pt.Item1 + "] hits=" + hits.Count);
                for (int i = 0; i < hits.Count && i < 3; i++)
                    L("    d=" + hits[i].Item1.ToString("F4") + (i > 0 ? " (Δ" + ((hits[i].Item1 - hits[0].Item1) * 1000f).ToString("F1") + "mm)" : "") + "  " + hits[i].Item2);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[263] done -> " + LOG);
    }


    // ================= 262 修探针盒子 + 紫斑遮盖片 =================
    [MenuItem("Tools/Art/BSL2/262 Fix Probe Box And Purple")]
    static void FixProbeAndPurple()
    {
        sb.Length = 0;
        L("== 262 fix probe box and purple " + DateTime.Now.ToString("s"));
        try
        {
            // ---- 1) 探针盒子覆盖整个房间 ----
            var rp = UnityEngine.Object.FindObjectOfType<ReflectionProbe>();
            Vector3 oSize = rp.size; Vector3 oPos = rp.transform.position; float oBlend = rp.blendDistance;
            L("  probe before: pos=" + oPos.ToString("F2") + " size=" + oSize.ToString("F2") + " blend=" + oBlend.ToString("F2"));
            // 实测房间：Shell_Walls x[-6.95,6.95] y[0,3.21] z[-4.05,6.45]
            Vector3 rmin = new Vector3(-6.95f, 0f, -4.05f);
            Vector3 rmax = new Vector3(6.95f, 3.29f, 6.45f);
            rp.transform.position = (rmin + rmax) * 0.5f;
            rp.size = rmax - rmin;
            rp.center = Vector3.zero;
            rp.blendDistance = 0.05f;
            rp.boxProjection = true;
            L("  probe after : pos=" + rp.transform.position.ToString("F2") + " size=" + rp.size.ToString("F2") + " blend=" + rp.blendDistance.ToString("F2"));

            // ---- 2) 紫斑遮盖片 ----
            var basin = FindMR("E60_Sink_Basin");
            if (basin == null) { L("ERR E60_Sink_Basin not found"); Flush(); return; }
            var so = basin.lightmapScaleOffset;
            int lm = basin.lightmapIndex;
            L("  E60_Sink_Basin lm=" + lm + " so=" + so);

            // 找中性 texel：读 Lightmap-1，在紫斑 uv 附近采样
            string lmp = "Assets/Scene/Test/Lab_BSL2/Lightmap-1_comp_light.exr";
            var imp = AssetImporter.GetAtPath(lmp) as TextureImporter;
            bool was = imp.isReadable;
            if (!was) { imp.isReadable = true; imp.SaveAndReimport(); }
            var ltex = AssetDatabase.LoadAssetAtPath<Texture2D>(lmp);
            // 紫斑世界点 (2.299,1.403,3.938) 对应的 uv2：直接用射线取三角形
            var mesh = basin.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices; var uv2 = mesh.uv2; var M = basin.transform.localToWorldMatrix;
            var wi = M.inverse;
            Ray ray = new Ray(new Vector3(2.299f, 1.403f, 3.10f), Vector3.forward);
            Ray lr = new Ray(wi.MultiplyPoint(ray.origin), wi.MultiplyVector(ray.direction).normalized);
            float best = 1e9f; int bt = -1;
            var tris = mesh.triangles;
            for (int t = 0; t < tris.Length; t += 3)
            {
                if (!RayTri(lr, verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]], out float d)) continue;
                if (d < best) { best = d; bt = t; }
            }
            L("  purple tri=" + bt + " localDist=" + best.ToString("F3"));
            if (bt < 0) { L("ERR no tri"); Flush(); return; }
            Vector2 uvc = Vector2.zero;
            for (int k = 0; k < 3; k++) uvc += uv2[tris[bt + k]] / 3f;
            Vector2 lmUv = new Vector2(uvc.x * so.x + so.z, uvc.y * so.y + so.w);
            L("  purple uv2=" + uvc.ToString("F5") + " lmuv=" + lmUv.ToString("F5"));

            // 在 lmuv 周围 0.02 范围内找中性且亮度接近中值的 texel
            var samples = new List<(float dev, float lum, Vector2 uv)>();
            for (int a = -40; a <= 40; a += 4)
                for (int b = -40; b <= 40; b += 4)
                {
                    Vector2 u = lmUv + new Vector2(a * 0.0005f, b * 0.0005f);
                    if (u.x < 0.01f || u.x > 0.99f || u.y < 0.01f || u.y > 0.99f) continue;
                    Color c = ltex.GetPixelBilinear(u.x, u.y);
                    float sum = c.r + c.g + c.b;
                    if (sum < 0.05f) continue;
                    float dev = Mathf.Max(Mathf.Abs(c.r / sum - 0.3190f), Mathf.Max(Mathf.Abs(c.g / sum - 0.3333f), Mathf.Abs(c.b / sum - 0.3477f)));
                    samples.Add((dev, sum, u));
                }
            float medLum = 0f;
            if (samples.Count > 0)
            {
                var ls = new List<float>(); foreach (var x in samples) ls.Add(x.lum);
                ls.Sort(); medLum = ls[ls.Count / 2];
            }
            Vector2 pick = lmUv; float bestScore = 1e9f;
            foreach (var x in samples)
            {
                float score = x.dev * 10f + Mathf.Abs(x.lum - medLum) / Mathf.Max(medLum, 1e-3f);
                if (x.dev < 0.012f && score < bestScore) { bestScore = score; pick = x.uv; }
            }
            Color pc = ltex.GetPixelBilinear(pick.x, pick.y);
            L("  采样数=" + samples.Count + " 中值亮度=" + medLum.ToString("F3") + " 选中 lmuv=" + pick.ToString("F5") + " rgb=" + pc.ToString("F3"));
            if (!was) { imp.isReadable = false; imp.SaveAndReimport(); }

            Vector2 coverUv2 = new Vector2((pick.x - so.z) / so.x, (pick.y - so.w) / so.y);

            var old = GameObject.Find("E60_PurpleCover");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            float x0 = 2.24f, x1 = 2.37f, y0 = 1.380f, y1 = 1.430f, z = 3.938f - 0.003f;
            var m2 = new Mesh { name = "E60_PurpleCover" };
            m2.vertices = new[]
            {
                new Vector3(x0, y0, z), new Vector3(x1, y0, z),
                new Vector3(x1, y1, z), new Vector3(x0, y1, z)
            };
            m2.triangles = new[] { 0, 2, 1, 0, 3, 2 };   // 法线朝 -z
            m2.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m2.uv = new[] { Vector2.zero, new Vector2(1, 0), Vector2.one, new Vector2(0, 1) };
            m2.uv2 = new[] { coverUv2, coverUv2, coverUv2, coverUv2 };
            m2.tangents = new[] { new Vector4(-1, 0, 0, 1), new Vector4(-1, 0, 0, 1), new Vector4(-1, 0, 0, 1), new Vector4(-1, 0, 0, 1) };
            m2.RecalculateBounds();
            AssetDatabase.CreateAsset(m2, "Assets/Scene/Test/Generated/E60_PurpleCover.asset");

            var go = new GameObject("E60_PurpleCover");
            go.transform.SetParent(basin.transform.parent, true);
            go.AddComponent<MeshFilter>().sharedMesh = m2;
            var r2 = go.AddComponent<MeshRenderer>();
            r2.sharedMaterial = basin.sharedMaterials[0];
            r2.lightmapIndex = lm;
            r2.lightmapScaleOffset = so;
            r2.lightProbeUsage = basin.lightProbeUsage;
            r2.reflectionProbeUsage = basin.reflectionProbeUsage;
            r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            L("  cover worldBounds c=" + r2.bounds.center.ToString("F3") + " s=" + r2.bounds.size.ToString("F3") + " mat=" + r2.sharedMaterial.name);

            var cam2 = new Vector3(2.49f, 1.88f, 2.95f);
            var look2 = new Vector3(2.49f, 1.88f, 3.94f);
            PerspShot("fx_mirror", cam2, look2, 45f);
            PerspShot("fx_purple", new Vector3(2.44f, 1.65f, 3.10f), new Vector3(2.44f, 1.65f, 3.90f), 35f);
            PerspShot("fx_wide", new Vector3(2.239f, 1.762f, 2.184f), new Vector3(2.254f, 1.611f, 3.172f), 60f);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[262] done -> " + LOG);
    }


    // ================= 261 紫斑定位 + 镜子反射来源 =================
    [MenuItem("Tools/Art/BSL2/261 Purple Locate Mirror Source")]
    static void PurpleLocate()
    {
        sb.Length = 0;
        L("== 261 purple locate + mirror source " + DateTime.Now.ToString("s"));
        try
        {
            var camPos = new Vector3(2.44f, 1.65f, 3.10f);
            var lookAt = new Vector3(2.44f, 1.65f, 3.90f);
            float fov = 35f, aspect = 16f / 9f;
            var fwd = (lookAt - camPos).normalized;
            var right = Vector3.Cross(Vector3.up, fwd).normalized;
            var up = Vector3.Cross(fwd, right).normalized;
            float th = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            var pts = new (string, float, float)[]
            {
                ("purple", 0.350f, 0.967f), ("purpleL", 0.320f, 0.967f), ("purpleR", 0.380f, 0.967f),
                ("purpleUp", 0.350f, 0.950f), ("dispTop", 0.350f, 0.990f),
            };
            var all = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            foreach (var pt in pts)
            {
                float nx = (pt.Item2 * 2f - 1f) * th * aspect;
                float ny = (1f - pt.Item3 * 2f) * th;
                Vector3 dir = (fwd + right * nx + up * ny).normalized;
                Ray ray = new Ray(camPos, dir);
                var hits = new List<(float, string)>();
                foreach (var r in all)
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    if (r.name.StartsWith("COL_", StringComparison.Ordinal)) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mesh = mf.sharedMesh;
                    var M = r.transform.localToWorldMatrix; var wi = M.inverse;
                    Ray lr = new Ray(wi.MultiplyPoint(ray.origin), wi.MultiplyVector(ray.direction).normalized);
                    if (!mesh.bounds.IntersectRay(lr, out float _)) continue;
                    var verts = mesh.vertices; var tris = mesh.triangles;
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        if (!RayTri(lr, verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]], out float d)) continue;
                        float wd = Vector3.Distance(M.MultiplyPoint3x4(lr.GetPoint(d)), ray.origin);
                        if (wd > 3f) continue;
                        int sub = 0, acc = 0;
                        for (int si = 0; si < mesh.subMeshCount; si++)
                        { int cnt = (int)mesh.GetIndexCount(si); if (t < acc + cnt) { sub = si; break; } acc += cnt; }
                        var mat = sub < r.sharedMaterials.Length ? r.sharedMaterials[sub] : null;
                        Vector3 wp = M.MultiplyPoint3x4(lr.GetPoint(d));
                        hits.Add((wd, r.name + " sub=" + sub + " mat=" + (mat == null ? "null" : mat.name)
                            + " lm=" + r.lightmapIndex + " hit=" + wp.ToString("F4")));
                    }
                }
                hits.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                L("  [" + pt.Item1 + "] hits=" + hits.Count);
                for (int i = 0; i < hits.Count && i < 4; i++)
                    L("    d=" + hits[i].Item1.ToString("F4") + (i > 0 ? " (Δ" + ((hits[i].Item1 - hits[0].Item1) * 1000f).ToString("F1") + "mm)" : "") + "  " + hits[i].Item2);
            }

            // 镜子反射来源：探针关 / 换贴图
            var rp = UnityEngine.Object.FindObjectOfType<ReflectionProbe>();
            var cam2 = new Vector3(2.49f, 1.88f, 2.95f);
            var look2 = new Vector3(2.49f, 1.88f, 3.94f);
            PerspShot("mr0_base", cam2, look2, 45f);
            float oi = rp.intensity; rp.intensity = 0f;
            PerspShot("mr1_probe0", cam2, look2, 45f);
            rp.intensity = oi;
            var ot = rp.customBakedTexture; rp.customBakedTexture = null;
            PerspShot("mr2_noTex", cam2, look2, 45f);
            rp.customBakedTexture = ot;
            L("  probe=" + rp.name + " mode=" + rp.mode + " tex=" + (ot == null ? "null" : ot.name + " " + ot.width + " mips=" + ot.mipmapCount));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[261] done -> " + LOG);
    }


    // ================= 260 镜子与紫斑特写 + 光照贴图 A/B =================
    [MenuItem("Tools/Art/BSL2/260 Mirror And Purple AB")]
    static void MirrorPurple()
    {
        sb.Length = 0;
        L("== 260 mirror and purple AB " + DateTime.Now.ToString("s"));
        try
        {
            var wall = FindMR("E60_Dispensers_Wall");
            if (wall == null) { L("ERR E60_Dispensers_Wall not found"); Flush(); return; }
            int origLm = wall.lightmapIndex;
            L("  E60_Dispensers_Wall lm=" + origLm + " so=" + wall.lightmapScaleOffset + " bounds c=" + wall.bounds.center.ToString("F2") + " s=" + wall.bounds.size.ToString("F2"));
            for (int i = 0; i < wall.sharedMaterials.Length; i++)
            {
                var m = wall.sharedMaterials[i];
                if (m == null) continue;
                L("   [" + i + "] " + m.name + " shader=" + m.shader.name
                    + " metal=" + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F2") : "-")
                    + " smooth=" + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F2") : "-")
                    + " base=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F3") : "-")
                    + " kw=" + string.Join(",", m.shaderKeywords));
            }

            var camPos = new Vector3(2.239f, 1.762f, 2.184f);
            var lookAt = camPos + new Vector3(0.015f, -0.151f, 0.988f);
            PerspShot("mp0_base", camPos, lookAt, 60f);
            PerspShot("mp0_mirror", new Vector3(2.49f, 1.88f, 2.95f), new Vector3(2.49f, 1.88f, 3.94f), 45f);
            PerspShot("mp0_purple", new Vector3(2.44f, 1.65f, 3.10f), new Vector3(2.44f, 1.65f, 3.90f), 35f);

            wall.lightmapIndex = -1;
            PerspShot("mp1_lmOff", camPos, lookAt, 60f);
            PerspShot("mp1_purple_lmOff", new Vector3(2.44f, 1.65f, 3.10f), new Vector3(2.44f, 1.65f, 3.90f), 35f);
            wall.lightmapIndex = origLm;

            // 镜子材质：关环境反射看差异
            var mm = wall.sharedMaterials[3];
            if (mm != null)
            {
                float er = mm.HasProperty("_EnvironmentReflections") ? mm.GetFloat("_EnvironmentReflections") : -1f;
                L("  M_Mirror _EnvironmentReflections=" + er);
                if (mm.HasProperty("_EnvironmentReflections"))
                {
                    mm.SetFloat("_EnvironmentReflections", 0f);
                    PerspShot("mp2_mirror_noEnv", new Vector3(2.49f, 1.88f, 2.95f), new Vector3(2.49f, 1.88f, 3.94f), 45f);
                    mm.SetFloat("_EnvironmentReflections", er);
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[260] done -> " + LOG);
    }


    // ================= 259 水槽区射线识别（SceneView 相机） =================
    [MenuItem("Tools/Art/BSL2/259 Sink Area Raycast")]
    static void SinkRay()
    {
        sb.Length = 0;
        L("== 259 sink area raycast " + DateTime.Now.ToString("s"));
        try
        {
            var sv = UnityEditor.SceneView.lastActiveSceneView;
            if (sv == null || sv.camera == null) { L("ERR no scene view"); Flush(); return; }
            var sc = sv.camera;
            L("  sv cam pos=" + sc.transform.position.ToString("F3") + " fwd=" + sc.transform.forward.ToString("F3")
                + " fov=" + sc.fieldOfView.ToString("F1") + " px=" + sc.pixelWidth + "x" + sc.pixelHeight
                + " ortho=" + sc.orthographic);

            var pts = new (string, float, float)[]
            {
                ("purple", 0.585f, 0.426f), ("purpleL", 0.560f, 0.426f), ("purpleR", 0.615f, 0.426f),
                ("mirrorC", 0.609f, 0.306f), ("mirrorTop", 0.609f, 0.235f), ("mirrorBot", 0.609f, 0.375f),
                ("dispenser", 0.609f, 0.520f),
                ("basin", 0.609f, 0.898f), ("basinRim", 0.520f, 0.850f),
                ("panel", 0.350f, 0.300f), ("panelR", 0.850f, 0.300f),
            };
            var all = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            foreach (var pt in pts)
            {
                Ray ray = sc.ScreenPointToRay(new Vector3(pt.Item2 * sc.pixelWidth, (1f - pt.Item3) * sc.pixelHeight, 0f));
                var hits = new List<(float, string)>();
                foreach (var r in all)
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    if (r.name.StartsWith("COL_", StringComparison.Ordinal)) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mesh = mf.sharedMesh;
                    var M = r.transform.localToWorldMatrix; var wi = M.inverse;
                    Ray lr = new Ray(wi.MultiplyPoint(ray.origin), wi.MultiplyVector(ray.direction).normalized);
                    if (!mesh.bounds.IntersectRay(lr, out float _)) continue;
                    var verts = mesh.vertices; var tris = mesh.triangles;
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        if (!RayTri(lr, verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]], out float d)) continue;
                        float wd = Vector3.Distance(M.MultiplyPoint3x4(lr.GetPoint(d)), ray.origin);
                        if (wd > 6f) continue;
                        int sub = 0, acc = 0;
                        for (int si = 0; si < mesh.subMeshCount; si++)
                        { int cnt = (int)mesh.GetIndexCount(si); if (t < acc + cnt) { sub = si; break; } acc += cnt; }
                        var mat = sub < r.sharedMaterials.Length ? r.sharedMaterials[sub] : null;
                        Vector3 wp = M.MultiplyPoint3x4(lr.GetPoint(d));
                        hits.Add((wd, r.name + " sub=" + sub + " mat=" + (mat == null ? "null" : mat.name)
                            + " shader=" + (mat == null || mat.shader == null ? "-" : mat.shader.name)
                            + " lm=" + r.lightmapIndex + " hit=" + wp.ToString("F3")));
                    }
                }
                hits.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                L("  [" + pt.Item1 + "] hits=" + hits.Count);
                for (int i = 0; i < hits.Count && i < 4; i++)
                    L("    d=" + hits[i].Item1.ToString("F3") + (i > 0 ? " (Δ" + ((hits[i].Item1 - hits[0].Item1) * 1000f).ToString("F1") + "mm)" : "") + "  " + hits[i].Item2);
            }

            // 相关材质属性
            L("");
            L("[MATERIALS]");
            foreach (var nm in new[] { "E60_Sink_Basin", "E60_Sink_Mirror", "E60_Sink_Dispenser", "E60_Sink_Tap" })
            {
                var r = FindMR(nm);
                if (r == null) { L("  (no " + nm + ")"); continue; }
                L("  " + nm + " bounds c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2"));
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                {
                    var m = r.sharedMaterials[i];
                    if (m == null) continue;
                    L("    [" + i + "] " + m.name + " shader=" + m.shader.name
                        + " metal=" + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F2") : "-")
                        + " smooth=" + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F2") : "-")
                        + " envRefl=" + (m.HasProperty("_EnvironmentReflections") ? m.GetFloat("_EnvironmentReflections").ToString("F2") : "-")
                        + " kw=" + string.Join(",", m.shaderKeywords));
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[259] done -> " + LOG);
    }


    // ================= 258 E01 BSC 检查 =================
    [MenuItem("Tools/Art/BSL2/258 Check E01 BSC")]
    static void CheckE01()
    {
        sb.Length = 0;
        L("== 258 check E01 bsc " + DateTime.Now.ToString("s"));
        try
        {
            var b1 = FindMR("E01_BSC_Body");
            if (b1 == null) { L("ERR E01_BSC_Body not found"); Flush(); return; }
            Vector3 c = b1.bounds.center;
            L("  E01_BSC_Body bounds c=" + c.ToString("F2") + " s=" + b1.bounds.size.ToString("F2") + " lm=" + b1.lightmapIndex + " so=" + b1.lightmapScaleOffset);
            PerspShot("e01_front", c + new Vector3(0.0f, -0.45f, 1.25f), c + new Vector3(0f, -0.45f, 0f), 45f);
            PerspShot("e01_left", c + new Vector3(-0.9f, -0.40f, 0.9f), c + new Vector3(0f, -0.42f, 0.2f), 45f);
            PerspShot("e01_right", c + new Vector3(0.9f, -0.40f, 0.9f), c + new Vector3(0f, -0.42f, 0.2f), 45f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[258] done -> " + LOG);
    }


    // ================= 257 裙板遮盖片 =================
    [MenuItem("Tools/Art/BSL2/257 Apron Cover Quad")]
    static void ApronCover()
    {
        sb.Length = 0;
        L("== 257 apron cover quad " + DateTime.Now.ToString("s"));
        try
        {
            var lms = LightmapSettings.lightmaps;
            if (lms != null && lms.Length > 2 && lms[2].lightmapColor != null)
                L("  lightmap[2] assetPath=" + AssetDatabase.GetAssetPath(lms[2].lightmapColor));

            var body = FindMR("E02_BSC_Body");
            if (body == null) { L("ERR body not found"); Flush(); return; }
            var so = body.lightmapScaleOffset;
            int lm = body.lightmapIndex;
            // 目标：光照贴图 uv (0.0827, 0.6295) —— 256 回读确认为中性
            Vector2 targetLm = new Vector2(0.0827f, 0.6295f);
            Vector2 uv2 = new Vector2((targetLm.x - so.z) / so.x, (targetLm.y - so.w) / so.y);
            L("  so=" + so + " uv2=" + uv2.ToString("F5"));

            var old = GameObject.Find("E02_BSC_ApronCover");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            float x0 = -5.20f, x1 = -3.80f, y0 = 0.690f, y1 = 0.850f, z = -3.1300f + 0.003f;
            var m = new Mesh { name = "E02_BSC_ApronCover" };
            m.vertices = new[]
            {
                new Vector3(x0, y0, z), new Vector3(x1, y0, z),
                new Vector3(x1, y1, z), new Vector3(x0, y1, z)
            };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            m.uv = new[] { Vector2.zero, new Vector2(1, 0), Vector2.one, new Vector2(0, 1) };
            m.uv2 = new[] { uv2, uv2, uv2, uv2 };
            m.tangents = new[] { new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1) };
            m.RecalculateBounds();
            string mp = "Assets/Scene/Test/Generated/E02_BSC_ApronCover.asset";
            AssetDatabase.CreateAsset(m, mp);

            var go = new GameObject("E02_BSC_ApronCover");
            go.transform.SetParent(body.transform.parent, true);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r2 = go.AddComponent<MeshRenderer>();
            r2.sharedMaterial = body.sharedMaterials[1];
            r2.lightmapIndex = lm;
            r2.lightmapScaleOffset = so;
            r2.lightProbeUsage = body.lightProbeUsage;
            r2.reflectionProbeUsage = body.reflectionProbeUsage;
            r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            L("  material=" + r2.sharedMaterial.name + " worldBounds c=" + r2.bounds.center.ToString("F3") + " s=" + r2.bounds.size.ToString("F3") + " parent=" + (go.transform.parent == null ? "null" : go.transform.parent.name));

            var camPos = new Vector3(-4.50f, 1.01f, -2.27f);
            var lookAt = new Vector3(-4.50f, 1.01f, -3.52f);
            PerspShot("cover_on", camPos, lookAt, 45f);
            go.SetActive(false);
            PerspShot("cover_off", camPos, lookAt, 45f);
            go.SetActive(true);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[257] done -> " + LOG);
    }


    // ================= 256 回读光图纹素 =================
    [MenuItem("Tools/Art/BSL2/256 Readback Lightmap Texels")]
    static void Readback()
    {
        sb.Length = 0;
        L("== 256 readback lightmap texels " + DateTime.Now.ToString("s"));
        try
        {
            string p = "Assets/Scene/Test/Lab_BSL2/Lightmap-2_comp_light.exr";
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            bool was = imp.isReadable;
            if (!was) { imp.isReadable = true; imp.SaveAndReimport(); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            L("  tex " + tex.width + "x" + tex.height + " fmt=" + tex.format + " readable=" + tex.isReadable);
            // 裙板三角形 lmuv u[0.0827,0.1195] v[0.6286,0.6325]
            for (int r = 0; r < 10; r++)
            {
                var cells = new List<string>();
                for (int c = 0; c < 10; c++)
                {
                    float u = Mathf.Lerp(0.0827f, 0.1195f, c / 9f);
                    float v = Mathf.Lerp(0.6325f, 0.6286f, r / 9f);
                    Color px = tex.GetPixelBilinear(u, v);
                    cells.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "{0:F2}/{1:F2}/{2:F2}", px.r, px.g, px.b));
                }
                L("  row" + r + " " + string.Join("  ", cells));
            }
            // 全图扫描：找色度明显偏离的 texel
            var px2 = tex.GetPixels();
            float maxDev = 0f; int cnt = 0;
            for (int i = 0; i < px2.Length; i += 7)
            {
                Color c = px2[i];
                float s = c.r + c.g + c.b;
                if (s < 0.15f) continue;
                float cr = c.r / s, cg = c.g / s, cb = c.b / s;
                float dev = Mathf.Max(Mathf.Abs(cr - 0.3198f), Mathf.Max(Mathf.Abs(cg - 0.3333f), Mathf.Abs(cb - 0.3468f)));
                if (dev > 0.05f) { cnt++; if (dev > maxDev) maxDev = dev; }
            }
            L("  采样扫描 dev>0.05 texel 数=" + cnt + " maxDev=" + maxDev.ToString("F3"));
            if (!was) { imp.isReadable = false; imp.SaveAndReimport(); }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[256] done -> " + LOG);
    }


    // ================= 255 彩斑三角形精确 UV2 =================
    [MenuItem("Tools/Art/BSL2/255 Stain Triangle UV")]
    static void StainTriUV()
    {
        sb.Length = 0;
        L("== 255 stain triangle uv " + DateTime.Now.ToString("s"));
        try
        {
            var camPos = new Vector3(-4.50f, 1.01f, -2.27f);
            var lookAt = new Vector3(-4.50f, 1.01f, -3.52f);
            float fov = 45f, aspect = 16f / 9f;
            var fwd = (lookAt - camPos).normalized;
            var right = Vector3.Cross(Vector3.up, fwd).normalized;
            var up = Vector3.Cross(fwd, right).normalized;
            float th = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);

            var mr = FindMR("E02_BSC_Body");
            var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices; var uv2 = mesh.uv2; var M = mr.transform.localToWorldMatrix;
            var wi = M.inverse;
            var so = mr.lightmapScaleOffset;

            var pts = new (string, float, float)[]
            {
                ("cyan", 1050f/1600f, 715f/900f), ("blue", 1220f/1600f, 715f/900f),
                ("gap", 1135f/1600f, 715f/900f), ("edge", 960f/1600f, 715f/900f),
            };
            foreach (var pt in pts)
            {
                float nx = (pt.Item2 * 2f - 1f) * th * aspect;
                float ny = (1f - pt.Item3 * 2f) * th;
                Vector3 dir = (fwd + right * nx + up * ny).normalized;
                Ray ray = new Ray(camPos, dir);
                Ray lr = new Ray(wi.MultiplyPoint(ray.origin), wi.MultiplyVector(ray.direction).normalized);
                float best = 1e9f; int bt = -1;
                var tris = mesh.triangles;
                for (int t = 0; t < tris.Length; t += 3)
                {
                    if (!RayTri(lr, verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]], out float d)) continue;
                    float wd = Vector3.Distance(M.MultiplyPoint3x4(lr.GetPoint(d)), ray.origin);
                    if (wd < best) { best = wd; bt = t; }
                }
                L("  [" + pt.Item1 + "] d=" + best.ToString("F4") + " tri=" + bt);
                if (bt < 0) continue;
                for (int k = 0; k < 3; k++)
                {
                    int vi = tris[bt + k];
                    Vector2 q = uv2[vi];
                    float lu = q.x * so.x + so.z, lv = q.y * so.y + so.w;
                    Vector3 wp = M.MultiplyPoint3x4(verts[vi]);
                    L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "    v{0} world={1} uv2=({2:F5},{3:F5}) lmuv=({4:F5},{5:F5}) pix=({6:F1},{7:F1}) row={8:F1}",
                        vi, wp.ToString("F4"), q.x, q.y, lu, lv, lu * 2048f, lv * 2048f, (1f - lv) * 2048f));
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[255] done -> " + LOG);
    }


    // ================= 254 强制重导光照贴图并验证 =================
    [MenuItem("Tools/Art/BSL2/254 Force Reimport Lightmaps")]
    static void ForceReimport()
    {
        sb.Length = 0;
        L("== 254 force reimport lightmaps " + DateTime.Now.ToString("s"));
        try
        {
            for (int i = 0; i < 4; i++)
            {
                string p = "Assets/Scene/Test/Lab_BSL2/Lightmap-" + i + "_comp_light.exr";
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(p) == null) { L("  miss " + p); continue; }
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                L("  reimported " + p + " " + t.width + "x" + t.height + " fmt=" + t.format);
            }
            AssetDatabase.Refresh();
            var lms = LightmapSettings.lightmaps;
            if (lms != null && lms.Length > 2 && lms[2].lightmapColor != null)
                L("  lightmap[2] now = " + lms[2].lightmapColor.name + " " + lms[2].lightmapColor.width);
            var camPos = new Vector3(-4.50f, 1.01f, -2.27f);
            var lookAt = new Vector3(-4.50f, 1.01f, -3.52f);
            PerspShot("reimp_check", camPos, lookAt, 45f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[254] done -> " + LOG);
    }


    // ================= 253 裙板在光图中的 UV 矩形 =================
    [MenuItem("Tools/Art/BSL2/253 Apron Lightmap Rect")]
    static void ApronRect()
    {
        sb.Length = 0;
        L("== 253 apron lightmap rect " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("E02_BSC_Body");
            var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices; var uv2 = mesh.uv2; var M = mr.transform.localToWorldMatrix;
            var so = mr.lightmapScaleOffset;
            L("  lightmapIndex=" + mr.lightmapIndex + " so=" + so);
            float u0 = 1e9f, v0 = 1e9f, u1 = -1e9f, v1 = -1e9f; int cnt = 0;
            var idx = mesh.GetIndices(1);
            for (int t = 0; t < idx.Length; t += 3)
            {
                Vector3 a = M.MultiplyPoint3x4(verts[idx[t]]);
                Vector3 b = M.MultiplyPoint3x4(verts[idx[t + 1]]);
                Vector3 c = M.MultiplyPoint3x4(verts[idx[t + 2]]);
                Vector3 cen = (a + b + c) / 3f;
                if (cen.z < -3.20f || cen.z > -3.05f) continue;
                if (cen.y < 0.55f || cen.y > 1.02f) continue;
                if (cen.x < -5.35f || cen.x > -3.65f) continue;
                cnt++;
                for (int k = 0; k < 3; k++)
                {
                    Vector2 q = uv2[idx[t + k]];
                    float lu = q.x * so.x + so.z, lv = q.y * so.y + so.w;
                    u0 = Mathf.Min(u0, lu); u1 = Mathf.Max(u1, lu);
                    v0 = Mathf.Min(v0, lv); v1 = Mathf.Max(v1, lv);
                }
            }
            L("  apron tris=" + cnt);
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  LMUV u[{0:F5},{1:F5}] v[{2:F5},{3:F5}]", u0, u1, v0, v1));
            L(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "  PIX(2048,v向上) x[{0:F1},{1:F1}] y[{2:F1},{3:F1}]", u0 * 2048f, u1 * 2048f, v0 * 2048f, v1 * 2048f));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[253] done -> " + LOG);
    }


    // ================= 252 Body 光照贴图 A/B =================
    [MenuItem("Tools/Art/BSL2/252 Body Lightmap AB")]
    static void BodyLightmapAB()
    {
        sb.Length = 0;
        L("== 252 body lightmap AB " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("E02_BSC_Body");
            int orig = mr.lightmapIndex;
            L("  E02_BSC_Body lightmapIndex=" + orig + " so=" + mr.lightmapScaleOffset);
            var camPos = new Vector3(-4.50f, 1.01f, -2.27f);
            var lookAt = new Vector3(-4.50f, 1.01f, -3.52f);
            PerspShot("bd0_lmOn", camPos, lookAt, 45f);
            mr.lightmapIndex = -1;
            PerspShot("bd1_lmOff", camPos, lookAt, 45f);
            mr.lightmapIndex = orig;
            // 顺便：读出该渲染器用到的光照贴图资产名
            var lms = LightmapSettings.lightmaps;
            L("  lightmaps count=" + (lms == null ? 0 : lms.Length));
            if (lms != null && orig >= 0 && orig < lms.Length && lms[orig].lightmapColor != null)
                L("  lightmap[" + orig + "] = " + lms[orig].lightmapColor.name + " dir=" + (lms[orig].lightmapDir == null ? "null" : lms[orig].lightmapDir.name));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[252] done -> " + LOG);
    }


    // ================= 251 裙板材质自发光排查 =================
    [MenuItem("Tools/Art/BSL2/251 Apron Material Dump")]
    static void ApronDump()
    {
        sb.Length = 0;
        L("== 251 apron material dump " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("E02_BSC_Body");
            var mat = mr.sharedMaterials[1];
            L("[MAT] " + mat.name + " shader=" + mat.shader.name + " keywords=" + string.Join(",", mat.shaderKeywords));
            L("  HasProperty _EmissionMap=" + mat.HasProperty("_EmissionMap") + " _EmissionColor=" + mat.HasProperty("_EmissionColor")
                + " _BaseMap=" + mat.HasProperty("_BaseMap") + " _Smoothness=" + mat.HasProperty("_Smoothness"));
            if (mat.HasProperty("_EmissionMap")) L("  _EmissionMap=" + (mat.GetTexture("_EmissionMap") == null ? "null" : mat.GetTexture("_EmissionMap").name));
            if (mat.HasProperty("_EmissionColor")) L("  _EmissionColor=" + mat.GetColor("_EmissionColor").ToString("F4"));
            if (mat.HasProperty("_BaseMap")) L("  _BaseMap=" + (mat.GetTexture("_BaseMap") == null ? "null" : mat.GetTexture("_BaseMap").name));
            if (mat.HasProperty("_BaseColor")) L("  _BaseColor=" + mat.GetColor("_BaseColor").ToString("F4"));
            if (mat.HasProperty("_Smoothness")) L("  _Smoothness=" + mat.GetFloat("_Smoothness").ToString("F3"));
            if (mat.HasProperty("_Metallic")) L("  _Metallic=" + mat.GetFloat("_Metallic").ToString("F3"));
            if (mat.HasProperty("_Glossiness")) L("  _Glossiness=" + mat.GetFloat("_Glossiness").ToString("F3"));

            var camPos = new Vector3(-4.50f, 1.01f, -2.27f);
            var lookAt = new Vector3(-4.50f, 1.01f, -3.52f);
            PerspShot("ap0_base", camPos, lookAt, 45f);

            // 关自发光
            var emCol = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;
            var emTex = mat.HasProperty("_EmissionMap") ? mat.GetTexture("_EmissionMap") : null;
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
            PerspShot("ap1_emOff", camPos, lookAt, 45f);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emCol);
            if (mat.IsKeywordEnabled("_EMISSION") == false && emTex != null) mat.EnableKeyword("_EMISSION");
            PerspShot("ap2_restore", camPos, lookAt, 45f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[251] done -> " + LOG);
    }


    // ================= 250 彩斑：正确定位射线 + 探针 A/B =================
    [MenuItem("Tools/Art/BSL2/250 Stain Probe AB")]
    static void StainProbeAB()
    {
        sb.Length = 0;
        L("== 250 stain probe AB " + DateTime.Now.ToString("s"));
        try
        {
            var camPos = new Vector3(-4.50f, 1.01f, -2.27f);
            var lookAt = new Vector3(-4.50f, 1.01f, -3.52f);
            float fov = 45f, aspect = 16f / 9f;
            var fwd = (lookAt - camPos).normalized;
            var right = Vector3.Cross(Vector3.up, fwd).normalized;
            var up = Vector3.Cross(fwd, right).normalized;
            float th = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);

            var pts = new (string, float, float)[]
            {
                ("cyan", 1050f / 1600f, 715f / 900f), ("blue", 1220f / 1600f, 715f / 900f),
                ("gap", 1135f / 1600f, 715f / 900f),
            };
            var all = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            foreach (var pt in pts)
            {
                float nx = (pt.Item2 * 2f - 1f) * th * aspect;
                float ny = (1f - pt.Item3 * 2f) * th;
                Vector3 dir = (fwd + right * nx + up * ny).normalized;
                Ray ray = new Ray(camPos, dir);
                var hits = new List<(float, string)>();
                foreach (var r in all)
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    if (r.name.StartsWith("COL_", StringComparison.Ordinal)) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mesh = mf.sharedMesh;
                    var M = r.transform.localToWorldMatrix; var wi = M.inverse;
                    Ray lr = new Ray(wi.MultiplyPoint(ray.origin), wi.MultiplyVector(ray.direction).normalized);
                    if (!mesh.bounds.IntersectRay(lr, out float _)) continue;
                    var verts = mesh.vertices; var tris = mesh.triangles;
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        if (!RayTri(lr, verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]], out float d)) continue;
                        float wd = Vector3.Distance(M.MultiplyPoint3x4(lr.GetPoint(d)), ray.origin);
                        if (wd > 3f) continue;
                        int sub = 0, acc = 0;
                        for (int si = 0; si < mesh.subMeshCount; si++)
                        { int cnt = (int)mesh.GetIndexCount(si); if (t < acc + cnt) { sub = si; break; } acc += cnt; }
                        var mat = sub < r.sharedMaterials.Length ? r.sharedMaterials[sub] : null;
                        Vector3 wp = M.MultiplyPoint3x4(lr.GetPoint(d));
                        hits.Add((wd, r.name + " sub=" + sub + " mat=" + (mat == null ? "null" : mat.name)
                            + " lm=" + r.lightmapIndex + " hit=" + wp.ToString("F4")));
                    }
                }
                hits.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                L("  [" + pt.Item1 + "] hits=" + hits.Count);
                for (int i = 0; i < hits.Count && i < 5; i++)
                    L("    d=" + hits[i].Item1.ToString("F4") + (i > 0 ? " (Δ" + ((hits[i].Item1 - hits[0].Item1) * 1000f).ToString("F1") + "mm)" : "") + "  " + hits[i].Item2);
            }

            // 探针 A/B
            var rp = UnityEngine.Object.FindObjectOfType<ReflectionProbe>();
            float origI = rp.intensity;
            PerspShot("pb0_base", camPos, lookAt, 45f);
            rp.intensity = 0f;
            PerspShot("pb1_probe0", camPos, lookAt, 45f);
            rp.intensity = origI;
            // 材质光滑度 A/B
            var mr2 = FindMR("E02_BSC_WorkZone");
            var mt = mr2.sharedMaterials[4];
            float s0 = mt.HasProperty("_Smoothness") ? mt.GetFloat("_Smoothness") : -1f;
            float g0 = mt.HasProperty("_Glossiness") ? mt.GetFloat("_Glossiness") : -1f;
            L("  mat smooth=" + s0 + " gloss=" + g0);
            if (mt.HasProperty("_Smoothness")) mt.SetFloat("_Smoothness", 0f);
            if (mt.HasProperty("_Glossiness")) mt.SetFloat("_Glossiness", 0f);
            PerspShot("pb2_smooth0", camPos, lookAt, 45f);
            if (mt.HasProperty("_Smoothness")) mt.SetFloat("_Smoothness", s0);
            if (mt.HasProperty("_Glossiness")) mt.SetFloat("_Glossiness", g0);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[250] done -> " + LOG);
    }


    // ================= 249 彩斑来源：自发光 / 灯光 / 探针 =================
    [MenuItem("Tools/Art/BSL2/249 Stain Source Probe")]
    static void StainSource()
    {
        sb.Length = 0;
        L("== 249 stain source probe " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("E02_BSC_WorkZone");
            var mat = mr.sharedMaterials[4];
            L("[MAT] " + mat.name + " shader=" + mat.shader.name);
            var so = new SerializedObject(mat);
            var it = so.GetIterator();
            while (it.NextVisible(true))
            {
                if (it.propertyType == SerializedPropertyType.Float || it.propertyType == SerializedPropertyType.Color)
                    L("   " + it.propertyPath + " = " + (it.propertyType == SerializedPropertyType.Color ? it.colorValue.ToString("F3") : it.floatValue.ToString("F3")));
                else if (it.propertyType == SerializedPropertyType.ObjectReference)
                    L("   " + it.propertyPath + " = " + (it.objectReferenceValue == null ? "null" : it.objectReferenceValue.name));
            }
            L("   keywords=" + string.Join(",", mat.shaderKeywords));

            L("");
            L("[LIGHTS near BSC]");
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (l.transform.position.x < -6.5f || l.transform.position.x > -2.5f) continue;
                if (l.transform.position.z > -1.0f) continue;
                L("   " + l.name + " type=" + l.type + " mode=" + l.lightmapBakeType + " color=" + l.color.ToString("F3")
                    + " intensity=" + l.intensity.ToString("F2") + " range=" + l.range.ToString("F2")
                    + " pos=" + l.transform.position.ToString("F2") + " active=" + l.gameObject.activeInHierarchy);
            }
            L("");
            L("[REFLECTION PROBES]");
            foreach (var rp in UnityEngine.Object.FindObjectsOfType<ReflectionProbe>(true))
                L("   " + rp.name + " mode=" + rp.mode + " intensity=" + rp.intensity.ToString("F2")
                    + " tex=" + (rp.customBakedTexture == null ? "null" : rp.customBakedTexture.name)
                    + " size=" + rp.size.ToString("F2") + " pos=" + rp.transform.position.ToString("F2"));

            // A/B：关自发光
            var camPos = new Vector3(-4.50f, 1.01f, -2.27f);
            var lookAt = new Vector3(-4.50f, 1.01f, -3.52f);
            PerspShot("src0_base", camPos, lookAt, 45f);
            bool hadEm = mat.IsKeywordEnabled("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) { var c = mat.GetColor("_EmissionColor"); mat.SetColor("_EmissionColor", Color.black); }
            mat.DisableKeyword("_EMISSION");
            PerspShot("src1_noEmission", camPos, lookAt, 45f);
            if (hadEm) mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) { /* 已改黑，先不还原，见日志 */ }
            L("  hadEmission=" + hadEm);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[249] done -> " + LOG);
    }


    // ================= 248 彩斑是否来自光照贴图 =================
    [MenuItem("Tools/Art/BSL2/248 Stain Lightmap AB")]
    static void StainLightmapAB()
    {
        sb.Length = 0;
        L("== 248 stain lightmap AB " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("E02_BSC_WorkZone");
            if (mr == null) { L("ERR not found"); Flush(); return; }
            int origLm = mr.lightmapIndex;
            L("  E02_BSC_WorkZone lightmapIndex=" + origLm + " so=" + mr.lightmapScaleOffset);
            // 列出所有材质，标出发光
            for (int i = 0; i < mr.sharedMaterials.Length; i++)
            {
                var m = mr.sharedMaterials[i];
                if (m == null) continue;
                string em = m.IsKeywordEnabled("_EMISSION") ? "EMISSION" : "-";
                L("  [" + i + "] " + m.name + " shader=" + m.shader.name + " kw=" + em
                    + (m.HasProperty("_EmissionColor") ? " emCol=" + m.GetColor("_EmissionColor").ToString("F3") : ""));
            }
            // 场景里所有带自发光的材质
            L("  [ALL EMISSIVE MATERIALS]");
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (m == null || m.shader == null) continue;
                if (!m.IsKeywordEnabled("_EMISSION")) continue;
                if (EditorUtility.IsPersistent(m) == false) continue;
                L("    " + m.name + " emCol=" + (m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor").ToString("F3") : "-"));
            }

            var camPos = new Vector3(-4.50f, 1.01f, -2.27f);
            var lookAt = new Vector3(-4.50f, 1.01f, -3.52f);
            PerspShot("stainA_lm_on", camPos, lookAt, 45f);
            mr.lightmapIndex = -1;
            PerspShot("stainB_lm_off", camPos, lookAt, 45f);
            mr.lightmapIndex = origLm;
            // 局部放大：把相机推到彩斑正前方
            var cam2 = new Vector3(-4.85f, 1.00f, -2.95f);
            var look2 = new Vector3(-4.85f, 0.975f, -3.835f);
            PerspShot("stainA_zoom", cam2, look2, 30f);
            mr.lightmapIndex = -1;
            PerspShot("stainB_zoom", cam2, look2, 30f);
            mr.lightmapIndex = origLm;
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[248] done -> " + LOG);
    }


    // ================= 247 BSC 彩斑射线（列出沿途所有面） =================
    [MenuItem("Tools/Art/BSL2/247 BSC Stain Raycast")]
    static void BscStainRay()
    {
        sb.Length = 0;
        L("== 247 bsc stain raycast " + DateTime.Now.ToString("s"));
        try
        {
            var camPos = new Vector3(-4.50f, 1.01f, -2.27f);
            var lookAt = new Vector3(-4.50f, 1.01f, -3.52f);
            float fov = 45f, aspect = 16f / 9f;
            var fwd = (lookAt - camPos).normalized;
            var right = Vector3.Cross(Vector3.up, fwd).normalized;
            var up = Vector3.Cross(fwd, right).normalized;
            float th = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);

            var pts = new (string, float, float)[]
            {
                ("cyan", 0.6125f, 0.5267f), ("purple", 0.731f, 0.533f),
                ("cyan2", 0.560f, 0.527f), ("purple2", 0.700f, 0.530f),
                ("clean", 0.400f, 0.530f),
            };
            var all = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            foreach (var pt in pts)
            {
                float nx = (pt.Item2 * 2f - 1f) * th * aspect;
                float ny = (1f - pt.Item3 * 2f) * th;
                Vector3 dir = (fwd + right * nx + up * ny).normalized;
                Ray ray = new Ray(camPos, dir);
                var hits = new List<(float, string)>();
                foreach (var r in all)
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    if (r.name.StartsWith("COL_", StringComparison.Ordinal)) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mesh = mf.sharedMesh;
                    var M = r.transform.localToWorldMatrix; var wi = M.inverse;
                    Ray lr = new Ray(wi.MultiplyPoint(ray.origin), wi.MultiplyVector(ray.direction).normalized);
                    if (!mesh.bounds.IntersectRay(lr, out float _)) continue;
                    var verts = mesh.vertices; var tris = mesh.triangles;
                    var nrm = mesh.normals;
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        if (!RayTri(lr, verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]], out float d)) continue;
                        float wd = Vector3.Distance(M.MultiplyPoint3x4(lr.GetPoint(d)), ray.origin);
                        if (wd > 4f) continue;
                        int sub = 0, acc = 0;
                        for (int si = 0; si < mesh.subMeshCount; si++)
                        { int cnt = (int)mesh.GetIndexCount(si); if (t < acc + cnt) { sub = si; break; } acc += cnt; }
                        var mat = sub < r.sharedMaterials.Length ? r.sharedMaterials[sub] : null;
                        Vector3 n = M.MultiplyVector(nrm != null && nrm.Length > tris[t] ? nrm[tris[t]] : Vector3.up).normalized;
                        Vector3 wp = M.MultiplyPoint3x4(lr.GetPoint(d));
                        hits.Add((wd, r.name + " sub=" + sub + " mat=" + (mat == null ? "null" : mat.name)
                            + " lm=" + r.lightmapIndex + " hit=" + wp.ToString("F4") + " n=" + n.ToString("F2")));
                    }
                }
                hits.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                L("");
                L("  [" + pt.Item1 + "] hits=" + hits.Count);
                for (int i = 0; i < hits.Count && i < 8; i++)
                    L("    d=" + hits[i].Item1.ToString("F4") + (i > 0 ? " (Δ" + ((hits[i].Item1 - hits[0].Item1) * 1000f).ToString("F2") + "mm)" : "") + "  " + hits[i].Item2);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[247] done -> " + LOG);
    }


    // ================= 246 门框/门板哑光 + BSC 下部特写 =================
    [MenuItem("Tools/Art/BSL2/246 Door Matte And BSC Shots")]
    static void DoorMatte()
    {
        sb.Length = 0;
        L("== 246 door matte + bsc shots " + DateTime.Now.ToString("s"));
        try
        {
            string[] targets = { "Door_Lab_Waste_Frame", "Door_Lab_Waste", "Door_Lab_Waste_Leaf" };
            foreach (var tn in targets)
            {
                var mr = FindMR(tn);
                if (mr == null) { L("  (skip " + tn + " not found)"); continue; }
                var mats = mr.sharedMaterials;
                var replaced = (Material[])mats.Clone();
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    L("  " + tn + " [" + i + "] " + m.name + " shader=" + m.shader.name
                        + " metal=" + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F3") : "-")
                        + " smooth=" + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F3") : "-"));
                    if (m.name.IndexOf("steel", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    string path = "Assets/Scene/Test/Generated/M_DoorSteel_Matte.mat";
                    var dup = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (dup == null) { dup = new Material(m); AssetDatabase.CreateAsset(dup, path); L("  created " + path); }
                    else dup.CopyPropertiesFromMaterial(m);
                    if (dup.HasProperty("_Metallic")) dup.SetFloat("_Metallic", 0.25f);
                    if (dup.HasProperty("_Smoothness")) dup.SetFloat("_Smoothness", 0.22f);
                    if (dup.HasProperty("_Glossiness")) dup.SetFloat("_Glossiness", 0.22f);
                    EditorUtility.SetDirty(dup);
                    replaced[i] = dup;
                    L("  -> " + tn + " slot " + i + " 换成 M_DoorSteel_Matte");
                }
                mr.sharedMaterials = replaced;
                EditorUtility.SetDirty(mr);
            }

            // BSC 下部特写
            var bsc = FindMR("E02_BSC_Body");
            if (bsc != null)
            {
                Vector3 c = bsc.bounds.center;
                L("  E02_BSC_Body bounds c=" + c.ToString("F2") + " s=" + bsc.bounds.size.ToString("F2"));
                PerspShot("bsc_low_front", c + new Vector3(0.0f, -0.45f, 1.25f), c + new Vector3(0f, -0.45f, 0f), 45f);
                PerspShot("bsc_low_left", c + new Vector3(-0.9f, -0.40f, 0.9f), c + new Vector3(0f, -0.42f, 0.2f), 45f);
                PerspShot("bsc_low_right", c + new Vector3(0.9f, -0.40f, 0.9f), c + new Vector3(0f, -0.42f, 0.2f), 45f);
                PerspShot("bsc_low_under", c + new Vector3(0.0f, -0.75f, 0.8f), c + new Vector3(0f, -0.30f, 0.2f), 50f);
            }
            else L("  ERR E02_BSC_Body not found");

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[246] done -> " + LOG);
    }


    // ================= 245 试剂架立柱改亚光 =================
    [MenuItem("Tools/Art/BSL2/245 Shelf Posts Matte")]
    static void ShelfPostsMatte()
    {
        sb.Length = 0;
        L("== 245 shelf posts matte " + DateTime.Now.ToString("s"));
        try
        {
            // 清掉中缝补片测试对象
            var infill = GameObject.Find("IslandSlotInfill");
            if (infill != null) { UnityEngine.Object.DestroyImmediate(infill); L("  removed test object IslandSlotInfill"); }
            var infillAsset = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Scene/Test/Generated/IslandSlotInfill.asset");
            if (infillAsset != null) AssetDatabase.DeleteAsset("Assets/Scene/Test/Generated/IslandSlotInfill.asset");

            var mr = FindMR("Furniture_IslandShelf");
            if (mr == null) { L("ERR Furniture_IslandShelf not found"); Flush(); return; }
            var mats = mr.sharedMaterials;
            var replaced = (Material[])mats.Clone();
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                L("  [" + i + "] " + m.name + " shader=" + m.shader.name
                    + " metal=" + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F3") : "-")
                    + " smooth=" + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F3") : "-")
                    + " gloss=" + (m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness").ToString("F3") : "-"));
                if (m.name.IndexOf("steel", StringComparison.OrdinalIgnoreCase) < 0) continue;
                string path = "Assets/Scene/Test/Generated/M_ShelfPost_Matte.mat";
                var dup = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (dup == null) { dup = new Material(m); AssetDatabase.CreateAsset(dup, path); L("  created " + path); }
                else dup.CopyPropertiesFromMaterial(m);
                if (dup.HasProperty("_Metallic")) dup.SetFloat("_Metallic", 0.25f);
                if (dup.HasProperty("_Smoothness")) dup.SetFloat("_Smoothness", 0.22f);
                if (dup.HasProperty("_Glossiness")) dup.SetFloat("_Glossiness", 0.22f);
                EditorUtility.SetDirty(dup);
                replaced[i] = dup;
                L("  -> slot " + i + " 换成 " + dup.name + " metal=0.25 smooth=0.22");
            }
            mr.sharedMaterials = replaced;
            EditorUtility.SetDirty(mr);

            PerspShot("post_close", new Vector3(-0.6f, 1.55f, -1.15f), new Vector3(-1.5f, 1.45f, -0.05f), 45f);
            PerspShot("post_wide", new Vector3(1.089f, 2.61f, -3.31f), new Vector3(0.689f, 2.396f, -2.419f), 60f);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[245] done -> " + LOG);
    }


    // ================= 244 岛台俯视射线网格 =================
    [MenuItem("Tools/Art/BSL2/244 Island Down Raycast Grid")]
    static void DownGrid()
    {
        sb.Length = 0;
        L("== 244 island down raycast grid " + DateTime.Now.ToString("s"));
        try
        {
            var shelf = GameObject.Find("Furniture_IslandShelf"); if (shelf != null) shelf.SetActive(false);
            var infill = GameObject.Find("IslandSlotInfill"); if (infill != null) infill.SetActive(false);
            var all = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            float[] xs = { -3.0f, -2.0f, -1.0f, 0.0f, 0.8f };
            L("  z \\ x : " + string.Join("   ", Array.ConvertAll(xs, v => v.ToString("F1"))));
            for (float z = -0.90f; z <= 0.85f; z += 0.05f)
            {
                var cells = new List<string>();
                foreach (float x in xs)
                {
                    Ray ray = new Ray(new Vector3(x, 1.6f, z), Vector3.down);
                    float best = 1e9f; string info = "--";
                    foreach (var r in all)
                    {
                        if (!r.gameObject.activeInHierarchy) continue;
                        if (r.name.StartsWith("COL_", StringComparison.Ordinal)) continue;
                        var mf = r.GetComponent<MeshFilter>();
                        if (mf == null || mf.sharedMesh == null) continue;
                        var mesh = mf.sharedMesh;
                        var M = r.transform.localToWorldMatrix; var wi = M.inverse;
                        Ray lr = new Ray(wi.MultiplyPoint(ray.origin), wi.MultiplyVector(ray.direction).normalized);
                        if (!mesh.bounds.IntersectRay(lr, out float _)) continue;
                        var verts = mesh.vertices; var tris = mesh.triangles;
                        for (int t = 0; t < tris.Length; t += 3)
                        {
                            if (!RayTri(lr, verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]], out float d)) continue;
                            float wd = Vector3.Distance(M.MultiplyPoint3x4(lr.GetPoint(d)), ray.origin);
                            if (wd < best)
                            {
                                best = wd;
                                int sub = 0, acc = 0;
                                for (int si = 0; si < mesh.subMeshCount; si++)
                                { int cnt = (int)mesh.GetIndexCount(si); if (t < acc + cnt) { sub = si; break; } acc += cnt; }
                                var mat = sub < r.sharedMaterials.Length ? r.sharedMaterials[sub] : null;
                                string mn = mat == null ? "null" : mat.name;
                                if (mn.Length > 12) mn = mn.Substring(0, 12);
                                info = (ray.origin.y - wd).ToString("F2") + "/" + mn;
                            }
                        }
                    }
                    cells.Add(info);
                }
                L("  z=" + z.ToString("F2") + " : " + string.Join("  ", cells));
            }
            if (shelf != null) shelf.SetActive(true);
            if (infill != null) infill.SetActive(true);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[244] done -> " + LOG);
    }


    // ================= 243 中缝补片验证（不删除任何东西） =================
    [MenuItem("Tools/Art/BSL2/243 Slot Infill Test")]
    static void SlotInfillTest()
    {
        sb.Length = 0;
        L("== 243 slot infill test " + DateTime.Now.ToString("s"));
        GameObject go = null;
        try
        {
            var mr = FindMR("Furniture_Benches");
            var srcMesh = mr.GetComponent<MeshFilter>().sharedMesh;
            var M = mr.transform.localToWorldMatrix;
            // 1) 统计 y~0.90 的 cab_white 嵌条范围
            var bmin = new Vector3(1e9f, 1e9f, 1e9f); var bmax = new Vector3(-1e9f, -1e9f, -1e9f);
            var stripVerts = new HashSet<int>();
            int stripTris = 0;
            for (int s = 0; s < srcMesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null || mat.name.IndexOf("cab_white", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = srcMesh.GetIndices(s);
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(srcMesh.vertices[idx[t]]);
                    Vector3 b = M.MultiplyPoint3x4(srcMesh.vertices[idx[t + 1]]);
                    Vector3 c = M.MultiplyPoint3x4(srcMesh.vertices[idx[t + 2]]);
                    Vector3 cen = (a + b + c) / 3f;
                    if (cen.y < 0.88f || cen.y > 0.93f) continue;
                    if (cen.x < -3.4f || cen.x > 1.3f || cen.z < -0.3f || cen.z > 0.2f) continue;
                    stripTris++;
                    bmin = Vector3.Min(bmin, a); bmin = Vector3.Min(bmin, b); bmin = Vector3.Min(bmin, c);
                    bmax = Vector3.Max(bmax, a); bmax = Vector3.Max(bmax, b); bmax = Vector3.Max(bmax, c);
                    stripVerts.Add(idx[t]); stripVerts.Add(idx[t + 1]); stripVerts.Add(idx[t + 2]);
                }
            }
            L("  strip tris=" + stripTris + " verts=" + stripVerts.Count + " min=" + bmin.ToString("F3") + " max=" + bmax.ToString("F3"));
            if (stripTris == 0) { L("ERR no strip"); Flush(); return; }

            // 2) 参考 uv2：岛台前侧台面一块三角形
            Vector2 refUv = new Vector2(0.16f, 0.28f);
            var uv2 = srcMesh.uv2;
            if (uv2 != null && uv2.Length > 49027)
                refUv = (uv2[49027] + uv2[49007] + uv2[49022]) / 3f;
            L("  ref uv2=" + refUv.ToString("F4") + " lightmapIndex=" + mr.lightmapIndex + " so=" + mr.lightmapScaleOffset);

            // 3) 补片四边形（略高于嵌条 2mm）
            float y = bmax.y + 0.002f;
            var m = new Mesh { name = "IslandSlotInfill" };
            m.vertices = new[]
            {
                new Vector3(bmin.x, y, bmin.z), new Vector3(bmax.x, y, bmin.z),
                new Vector3(bmax.x, y, bmax.z), new Vector3(bmin.x, y, bmax.z)
            };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.uv = new[] { Vector2.zero, new Vector2(1, 0), Vector2.one, new Vector2(0, 1) };
            m.uv2 = new[] { refUv, refUv, refUv, refUv };
            m.tangents = new[] { new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1) };
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, "Assets/Scene/Test/Generated/IslandSlotInfill.asset");

            Material resin = null;
            foreach (var mt in mr.sharedMaterials)
                if (mt != null && mt.name.IndexOf("bench_resin", StringComparison.OrdinalIgnoreCase) >= 0) { resin = mt; break; }
            L("  material=" + (resin == null ? "null" : resin.name));

            go = new GameObject("IslandSlotInfill");
            go.transform.SetParent(mr.transform.parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r2 = go.AddComponent<MeshRenderer>();
            r2.sharedMaterial = resin;
            r2.lightmapIndex = mr.lightmapIndex;
            r2.lightmapScaleOffset = mr.lightmapScaleOffset;
            r2.lightProbeUsage = mr.lightProbeUsage;
            r2.reflectionProbeUsage = mr.reflectionProbeUsage;

            var shelf = GameObject.Find("Furniture_IslandShelf");
            if (shelf != null) shelf.SetActive(false);
            PerspShot("infill_side", new Vector3(-4.2f, 1.6f, -0.6f), new Vector3(-1.0f, 1.05f, 0.05f), 45f);
            PerspShot("infill_top", new Vector3(-1.0f, 2.6f, 0.0f), new Vector3(-1.0f, 1.0f, 0.0f), 55f);
            PerspShot("infill_wide", new Vector3(1.089f, 2.61f, -3.31f), new Vector3(0.689f, 2.396f, -2.419f), 60f);
            if (shelf != null) shelf.SetActive(true);
            L("  NOTE: 未保存场景");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[243] done -> " + LOG);
    }


    // ================= 242 岛台中缝测量 =================
    [MenuItem("Tools/Art/BSL2/242 Island Slot Measure")]
    static void SlotMeasure()
    {
        sb.Length = 0;
        L("== 242 island slot measure " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("Furniture_Benches");
            var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices; var M = mr.transform.localToWorldMatrix;
            L("[Furniture_Benches] lightmapIndex=" + mr.lightmapIndex + " scaleOffset=" + mr.lightmapScaleOffset
                + " lightProbe=" + mr.lightProbeUsage + " sub=" + mesh.subMeshCount + " uv2=" + (mesh.uv2 != null ? mesh.uv2.Length.ToString() : "null"));
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                var idx = mesh.GetIndices(s);
                var zHist = new SortedDictionary<int, int>();
                var xmin = 1e9f; var xmax = -1e9f; int cnt = 0;
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(verts[idx[t]]);
                    Vector3 b = M.MultiplyPoint3x4(verts[idx[t + 1]]);
                    Vector3 c = M.MultiplyPoint3x4(verts[idx[t + 2]]);
                    Vector3 cen = (a + b + c) / 3f;
                    if (cen.x < -3.4f || cen.x > 1.3f) continue;
                    if (cen.z < -0.95f || cen.z > 0.85f) continue;
                    if (cen.y < 0.88f || cen.y > 0.93f) continue;
                    cnt++;
                    xmin = Mathf.Min(xmin, cen.x); xmax = Mathf.Max(xmax, cen.x);
                    int zb = Mathf.RoundToInt(cen.z * 50f); // 2cm
                    if (!zHist.ContainsKey(zb)) zHist[zb] = 0; zHist[zb]++;
                }
                if (cnt == 0) continue;
                var zl = new List<string>(); foreach (var kv in zHist) zl.Add((kv.Key / 50f).ToString("F2") + ":" + kv.Value);
                L("  [sub " + s + "] " + (mat == null ? "null" : mat.name) + " y~0.90 tris=" + cnt + " x[" + xmin.ToString("F2") + "," + xmax.ToString("F2") + "]");
                L("    z(2cm): " + string.Join(" ", zl));
            }
            // 取一条岛台台面三角形的 uv2 作参考
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                if (mat == null || mat.name.IndexOf("bench_resin", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var idx = mesh.GetIndices(s);
                var uv2 = mesh.uv2;
                if (uv2 == null) { L("  no uv2"); break; }
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(verts[idx[t]]);
                    Vector3 cen = (a + M.MultiplyPoint3x4(verts[idx[t + 1]]) + M.MultiplyPoint3x4(verts[idx[t + 2]])) / 3f;
                    if (cen.y > 0.89f && cen.y < 0.92f && cen.x > -2f && cen.x < 0f && cen.z > -0.5f && cen.z < -0.2f)
                    {
                        L("  [REF uv2] tri verts=" + idx[t] + "," + idx[t + 1] + "," + idx[t + 2]
                            + " uv2=(" + uv2[idx[t]].ToString("F4") + ") (" + uv2[idx[t + 1]].ToString("F4") + ") (" + uv2[idx[t + 2]].ToString("F4") + ")"
                            + " world=" + cen.ToString("F3"));
                        break;
                    }
                }
                break;
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[242] done -> " + LOG);
    }


    // ================= 241 残留检查 =================
    [MenuItem("Tools/Art/BSL2/241 Leftover Check")]
    static void LeftoverCheck()
    {
        sb.Length = 0;
        L("== 241 leftover check " + DateTime.Now.ToString("s"));
        try
        {
            var shelf = GameObject.Find("Furniture_IslandShelf");
            if (shelf != null) shelf.SetActive(false);
            PerspShot("left_front", new Vector3(-1.0f, 1.35f, -1.6f), new Vector3(-1.0f, 1.05f, 0.1f), 50f);
            PerspShot("left_side", new Vector3(-4.2f, 1.6f, -0.6f), new Vector3(-1.0f, 1.05f, 0.05f), 45f);
            PerspShot("left_top", new Vector3(-1.0f, 2.6f, 0.0f), new Vector3(-1.0f, 1.0f, 0.0f), 55f);
            if (shelf != null) shelf.SetActive(true);
            L("  done");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[241] done -> " + LOG);
    }


    // ================= 240 拆分中央试剂架 =================
    static readonly Vector3 BOX_MIN = new Vector3(-3.25f, 0.955f, -0.26f);
    static readonly Vector3 BOX_MAX = new Vector3(1.15f, 2.00f, 0.16f);
    static readonly int[] SHELF_SUBS = { 0, 1, 5, 7 };

    [MenuItem("Tools/Art/BSL2/240 Split Island Shelf")]
    static void SplitShelf()
    {
        sb.Length = 0;
        L("== 240 split island shelf " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Furniture_Benches");
            if (mr == null) { L("ERR Furniture_Benches not found"); Flush(); return; }
            var mf = mr.GetComponent<MeshFilter>();
            var orig = mf.sharedMesh;
            var M = mr.transform.localToWorldMatrix;

            var mA = UnityEngine.Object.Instantiate(orig); mA.name = orig.name + "_noShelf";
            var mB = UnityEngine.Object.Instantiate(orig); mB.name = "Furniture_IslandShelf";
            int moved = 0;
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var idx = orig.GetIndices(s);
                var keep = new List<int>(); var rem = new List<int>();
                bool target = Array.IndexOf(SHELF_SUBS, s) >= 0;
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(orig.vertices[idx[t]]);
                    Vector3 b = M.MultiplyPoint3x4(orig.vertices[idx[t + 1]]);
                    Vector3 c = M.MultiplyPoint3x4(orig.vertices[idx[t + 2]]);
                    Vector3 cen = (a + b + c) / 3f;
                    bool inBox = target
                        && cen.x >= BOX_MIN.x && cen.x <= BOX_MAX.x
                        && cen.y >= BOX_MIN.y && cen.y <= BOX_MAX.y
                        && cen.z >= BOX_MIN.z && cen.z <= BOX_MAX.z;
                    var dst = inBox ? rem : keep;
                    dst.Add(idx[t]); dst.Add(idx[t + 1]); dst.Add(idx[t + 2]);
                    if (inBox) moved++;
                }
                mA.SetTriangles(keep, s, false);
                mB.SetTriangles(rem, s, false);
                if (rem.Count > 0)
                    L("  sub " + s + " moved=" + rem.Count / 3 + " kept=" + keep.Count / 3);
            }
            L("  moved tris total=" + moved);
            if (moved == 0) { L("ERR nothing moved"); Flush(); return; }

            string pA = "Assets/Scene/Test/Generated/Furniture_Benches_noShelf.asset";
            string pB = "Assets/Scene/Test/Generated/Furniture_IslandShelf.asset";
            AssetDatabase.CreateAsset(mA, pA);
            AssetDatabase.CreateAsset(mB, pB);
            AssetDatabase.SaveAssets();

            // 新对象
            var go = new GameObject("Furniture_IslandShelf");
            go.transform.SetParent(mr.transform.parent, false);
            go.transform.localPosition = mr.transform.localPosition;
            go.transform.localRotation = mr.transform.localRotation;
            go.transform.localScale = mr.transform.localScale;
            var mfB = go.AddComponent<MeshFilter>(); mfB.sharedMesh = mB;
            var mrB = go.AddComponent<MeshRenderer>();
            mrB.sharedMaterials = mr.sharedMaterials;
            mrB.lightmapIndex = mr.lightmapIndex;
            mrB.lightmapScaleOffset = mr.lightmapScaleOffset;
            mrB.lightProbeUsage = mr.lightProbeUsage;
            mrB.reflectionProbeUsage = mr.reflectionProbeUsage;
            mrB.shadowCastingMode = mr.shadowCastingMode;
            mrB.receiveShadows = mr.receiveShadows;
            mrB.allowOcclusionWhenDynamic = mr.allowOcclusionWhenDynamic;
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(go, UnityEditor.StaticEditorFlags.BatchingStatic
                | UnityEditor.StaticEditorFlags.OccluderStatic | UnityEditor.StaticEditorFlags.OccludeeStatic
                | UnityEditor.StaticEditorFlags.ContributeGI | UnityEditor.StaticEditorFlags.ReflectionProbeStatic);
            go.layer = mr.gameObject.layer;
            mf.sharedMesh = mA;

            // 渲染验证
            var sv = UnityEditor.SceneView.lastActiveSceneView;
            Vector3 cp = sv != null && sv.camera != null ? sv.camera.transform.position : new Vector3(1.089f, 2.61f, -3.31f);
            Vector3 cf = sv != null && sv.camera != null ? sv.camera.transform.forward : new Vector3(-0.4f, -0.214f, 0.891f);
            PerspShot("split_on", cp, cp + cf, 60f);
            go.SetActive(false);
            PerspShot("split_off", cp, cp + cf, 60f);
            PerspShot("split_off_close", new Vector3(0.9f, 1.7f, -1.9f), new Vector3(-1.0f, 1.0f, -0.1f), 55f);
            go.SetActive(true);
            L("  NOTE: 场景未保存，等待确认");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[240] done -> " + LOG);
    }


    // ================= 239 中央试剂架几何分析 =================
    [MenuItem("Tools/Art/BSL2/239 Island Shelf Geometry")]
    static void IslandShelf()
    {
        sb.Length = 0;
        L("== 239 island shelf geometry " + DateTime.Now.ToString("s"));
        try
        {
            var mr = FindMR("Furniture_Benches");
            if (mr == null) { L("ERR Furniture_Benches not found"); Flush(); return; }
            var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices;
            var M = mr.transform.localToWorldMatrix;
            L("[OBJ] verts=" + verts.Length + " sub=" + mesh.subMeshCount + " bounds=" + mr.bounds.ToString("F2"));
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                var idx = mesh.GetIndices(s);
                int n = idx.Length / 3;
                var yHist = new SortedDictionary<int, int>();
                var zHist = new SortedDictionary<int, int>();
                var min = new Vector3(1e9f, 1e9f, 1e9f); var max = new Vector3(-1e9f, -1e9f, -1e9f);
                int cnt = 0;
                for (int t = 0; t < n; t++)
                {
                    Vector3 a = M.MultiplyPoint3x4(verts[idx[t * 3]]);
                    Vector3 b = M.MultiplyPoint3x4(verts[idx[t * 3 + 1]]);
                    Vector3 c = M.MultiplyPoint3x4(verts[idx[t * 3 + 2]]);
                    Vector3 cen = (a + b + c) / 3f;
                    if (cen.x < -3.4f || cen.x > 1.3f) continue;
                    if (cen.y < 0.95f || cen.y > 2.05f) continue;
                    if (cen.z < -0.9f || cen.z > 0.7f) continue;
                    cnt++;
                    min = Vector3.Min(min, cen); max = Vector3.Max(max, cen);
                    int yb = Mathf.RoundToInt(cen.y * 20f);  // 5cm
                    int zb = Mathf.RoundToInt(cen.z * 20f);
                    if (!yHist.ContainsKey(yb)) yHist[yb] = 0; yHist[yb]++;
                    if (!zHist.ContainsKey(zb)) zHist[zb] = 0; zHist[zb]++;
                }
                if (cnt == 0) continue;
                L("");
                L("  [sub " + s + "] " + (mat == null ? "null" : mat.name) + " islandRegion tris=" + cnt
                    + " min=" + min.ToString("F3") + " max=" + max.ToString("F3"));
                var yl = new List<string>(); foreach (var kv in yHist) yl.Add((kv.Key / 20f).ToString("F2") + ":" + kv.Value);
                var zl = new List<string>(); foreach (var kv in zHist) zl.Add((kv.Key / 20f).ToString("F2") + ":" + kv.Value);
                L("    y(5cm): " + string.Join("  ", yl));
                L("    z(5cm): " + string.Join("  ", zl));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[239] done -> " + LOG);
    }


    // ================= 238 屏幕点射线识别 =================
    [MenuItem("Tools/Art/BSL2/238 Raycast Identify At Points")]
    static void RayIdentify()
    {
        sb.Length = 0;
        L("== 238 raycast identify " + DateTime.Now.ToString("s"));
        try
        {
            var sv = UnityEditor.SceneView.lastActiveSceneView;
            if (sv == null || sv.camera == null) { L("ERR no scene view"); Flush(); return; }
            var sc = sv.camera;
            L("  sv cam pos=" + sc.transform.position.ToString("F3") + " fwd=" + sc.transform.forward.ToString("F3")
                + " fov=" + sc.fieldOfView.ToString("F1") + " aspect=" + sc.aspect.ToString("F2") + " px=" + sc.pixelWidth + "x" + sc.pixelHeight);
            // 归一化屏幕点（u 从左，v 从上），对应用户截图里的白色长条与插座
            var pts = new (string, float, float)[]
            {
                ("midL", 0.30f, 0.565f), ("midR", 0.70f, 0.615f),
                ("topL", 0.45f, 0.505f), ("topR", 0.80f, 0.565f),
                ("botL", 0.35f, 0.700f), ("botR", 0.60f, 0.775f),
                ("sock1", 0.115f, 0.607f), ("sock2", 0.45f, 0.710f), ("sock3", 0.72f, 0.735f),
            };
            var all = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            foreach (var pt in pts)
            {
                Ray ray = sc.ScreenPointToRay(new Vector3(pt.Item2 * sc.pixelWidth, (1f - pt.Item3) * sc.pixelHeight, 0f));
                float best = 1e9f; string bestInfo = "(no hit)";
                foreach (var r in all)
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mesh = mf.sharedMesh;
                    var lb = mesh.bounds;
                    var M = r.transform.localToWorldMatrix;
                    var wi = M.inverse;
                    Ray lr = new Ray(wi.MultiplyPoint(ray.origin), wi.MultiplyVector(ray.direction).normalized);
                    var lbb = new Bounds(lb.center, lb.size);
                    if (!lbb.IntersectRay(lr, out float _)) continue;
                    var verts = mesh.vertices; var tris = mesh.triangles;
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        Vector3 a = verts[tris[t]], b = verts[tris[t + 1]], c = verts[tris[t + 2]];
                        if (!RayTri(lr, a, b, c, out float dist)) continue;
                        float wd = Vector3.Distance(M.MultiplyPoint3x4(lr.GetPoint(dist)), ray.origin);
                        if (wd < best)
                        {
                            best = wd;
                            int sub = 0, acc = 0;
                            for (int sIdx = 0; sIdx < mesh.subMeshCount; sIdx++)
                            { int cnt = (int)mesh.GetIndexCount(sIdx); if (t < acc + cnt) { sub = sIdx; break; } acc += cnt; }
                            var mat = sub < r.sharedMaterials.Length ? r.sharedMaterials[sub] : null;
                            Vector3 wp = M.MultiplyPoint3x4(lr.GetPoint(dist));
                            bestInfo = r.name + " sub=" + sub + " mat=" + (mat == null ? "null" : mat.name)
                                + " dist=" + wd.ToString("F2") + " hit=" + wp.ToString("F3")
                                + " bounds c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2");
                        }
                    }
                }
                L("  [" + pt.Item1 + "] " + bestInfo);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[238] done -> " + LOG);
    }

    static bool RayTri(Ray ray, Vector3 a, Vector3 b, Vector3 c, out float dist)
    {
        dist = 0f;
        Vector3 e1 = b - a, e2 = c - a;
        Vector3 pv = Vector3.Cross(ray.direction, e2);
        float det = Vector3.Dot(e1, pv);
        if (Mathf.Abs(det) < 1e-9f) return false;
        float inv = 1f / det;
        Vector3 tv = ray.origin - a;
        float u = Vector3.Dot(tv, pv) * inv;
        if (u < 0f || u > 1f) return false;
        Vector3 qv = Vector3.Cross(tv, e1);
        float v = Vector3.Dot(ray.direction, qv) * inv;
        if (v < 0f || u + v > 1f) return false;
        float t = Vector3.Dot(e2, qv) * inv;
        if (t <= 0f) return false;
        dist = t; return true;
    }


    // ================= 236 扫描悬空长条 =================
    [MenuItem("Tools/Art/BSL2/236 Scan Long Thin Floating")]
    static void ScanLongThin()
    {
        sb.Length = 0;
        L("== 236 scan long thin floating " + DateTime.Now.ToString("s"));
        try
        {
            var rows = new List<string>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                float longH = Mathf.Max(b.size.x, b.size.z);
                float shortH = Mathf.Min(b.size.x, b.size.z);
                if (b.center.y < 0.85f || b.center.y > 2.1f) continue;
                if (longH < 1.2f) continue;
                if (b.size.y > 0.35f) continue;
                string mats = "";
                foreach (var m in r.sharedMaterials) mats += (m == null ? "null" : m.name) + "|";
                int tris = 0;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) tris = mf.sharedMesh.triangles.Length / 3;
                rows.Add("  " + r.name + " c=" + b.center.ToString("F2") + " s=" + b.size.ToString("F3")
                    + " tris=" + tris + " mats=" + mats);
            }
            rows.Sort();
            L("[LONG THIN RENDERERS] " + rows.Count);
            foreach (var x in rows) L(x);

            // 名称含 socket/power/strip/raceway/shelf/rack 的对象
            L("");
            L("[NAME MATCH]");
            string[] keys = { "socket", "power", "strip", "raceway", "shelf", "rack", "reagent", "outlet", "plug" };
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                string lo = r.name.ToLowerInvariant();
                foreach (var k in keys)
                    if (lo.Contains(k))
                    {
                        var b = r.bounds;
                        L("  " + r.name + " active=" + r.gameObject.activeInHierarchy + " c=" + b.center.ToString("F2") + " s=" + b.size.ToString("F3"));
                        break;
                    }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[236] done -> " + LOG);
    }

    // ================= 237 场景视图相机视角渲染 =================
    [MenuItem("Tools/Art/BSL2/237 SceneView Camera Shot")]
    static void SceneViewShot()
    {
        sb.Length = 0;
        L("== 237 sceneview camera shot " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var sv = UnityEditor.SceneView.lastActiveSceneView;
            if (sv == null || sv.camera == null) { L("ERR no scene view"); Flush(); return; }
            var c = sv.camera;
            L("  sv cam pos=" + c.transform.position.ToString("F3") + " rot=" + c.transform.eulerAngles.ToString("F1")
                + " fov=" + c.fieldOfView.ToString("F1") + " px=" + c.pixelWidth + "x" + c.pixelHeight);
            PerspShot("sv_now", c.transform.position, c.transform.position + c.transform.forward, c.fieldOfView);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[237] done -> " + LOG);
    }


    // ================= 235 候选剔除 A/B =================
    [MenuItem("Tools/Art/BSL2/235 Remove Candidates AB")]
    static void RemoveAB()
    {
        sb.Length = 0;
        L("== 235 remove candidates AB " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            var mr = FindMR("Lab_Fittings");
            if (mr == null) { L("ERR not found"); Flush(); return; }
            var mf = mr.GetComponent<MeshFilter>();
            var orig = mf.sharedMesh;
            var M = mr.transform.localToWorldMatrix;
            L("  Lab_Fittings localToWorld=" + M.ToString("F3"));
            var mB = UnityEngine.Object.Instantiate(orig);
            mB.name = orig.name + "_noCand";
            int removed = 0;
            for (int s = 0; s < orig.subMeshCount; s++)
            {
                var idx = orig.GetIndices(s);
                var keep = new List<int>();
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(orig.vertices[idx[t]]);
                    Vector3 b = M.MultiplyPoint3x4(orig.vertices[idx[t + 1]]);
                    Vector3 c = M.MultiplyPoint3x4(orig.vertices[idx[t + 2]]);
                    Vector3 cen = ((a + b + c) / 3f);
                    if (IsCandidate(s, cen)) { removed++; continue; }
                    keep.Add(idx[t]); keep.Add(idx[t + 1]); keep.Add(idx[t + 2]);
                }
                mB.SetTriangles(keep, s, false);
            }
            L("  removed tris=" + removed);

            var cams = new (string, Vector3, Vector3, float)[]
            {
                ("z2",   new Vector3(1.5f, 1.5f, 2.0f),  new Vector3(2.95f, 1.40f, 2.0f),  55f),
                ("zm1",  new Vector3(1.5f, 1.5f, -1.0f), new Vector3(2.95f, 1.40f, -1.0f), 55f),
                ("wide", new Vector3(-0.5f, 1.6f, 0.6f), new Vector3(3.0f, 1.35f, 0.6f),   70f),
                ("obli", new Vector3(1.6f, 2.35f, -0.6f),new Vector3(3.0f, 1.30f, 1.0f),   60f),
                ("ante", new Vector3(4.6f, 1.5f, 1.2f),  new Vector3(3.1f, 1.40f, 1.2f),   60f),
                ("under",new Vector3(1.9f, 0.95f, 1.6f), new Vector3(3.0f, 1.45f, 1.6f),   60f),
            };
            foreach (var c in cams) PerspShot("abA_" + c.Item1, c.Item2, c.Item3, c.Item4);
            mf.sharedMesh = mB;
            foreach (var c in cams) PerspShot("abB_" + c.Item1, c.Item2, c.Item3, c.Item4);
            mf.sharedMesh = orig;
            UnityEngine.Object.DestroyImmediate(mB);
            L("  restored original mesh=" + mf.sharedMesh.name);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[235] done -> " + LOG);
    }


    // ================= 234 候选三角形洋红覆盖渲染 =================
    [MenuItem("Tools/Art/BSL2/234 Mark Candidates Render")]
    static void MarkRender()
    {
        sb.Length = 0;
        L("== 234 mark candidates render " + DateTime.Now.ToString("s"));
        GameObject marker = null;
        try
        {
            Directory.CreateDirectory(OUT);
            marker = BuildMarker();
            if (marker == null) { L("ERR marker build failed"); Flush(); return; }
            PerspShot("mk_front_z2", new Vector3(1.5f, 1.5f, 2.0f), new Vector3(2.95f, 1.40f, 2.0f), 55f);
            PerspShot("mk_front_zm1", new Vector3(1.5f, 1.5f, -1.0f), new Vector3(2.95f, 1.40f, -1.0f), 55f);
            PerspShot("mk_wide_lab", new Vector3(-0.5f, 1.6f, 0.6f), new Vector3(3.0f, 1.35f, 0.6f), 70f);
            PerspShot("mk_oblique", new Vector3(1.6f, 2.35f, -0.6f), new Vector3(3.0f, 1.30f, 1.0f), 60f);
            PerspShot("mk_ante", new Vector3(4.6f, 1.5f, 1.2f), new Vector3(3.1f, 1.40f, 1.2f), 60f);
            PerspShot("mk_under", new Vector3(1.9f, 0.95f, 1.6f), new Vector3(3.0f, 1.45f, 1.6f), 60f);
        }
        catch (Exception e) { L("ERR " + e); }
        finally { if (marker != null) UnityEngine.Object.DestroyImmediate(marker); }
        Flush();
        Debug.Log("[234] done -> " + LOG);
    }

    static GameObject BuildMarker()
    {
        var mr = FindMR("Lab_Fittings");
        if (mr == null) return null;
        var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
        var verts = mesh.vertices;
        var M = mr.transform.localToWorldMatrix;
        var pos = new List<Vector3>();
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var idx = mesh.GetIndices(s);
            int n = idx.Length / 3;
            for (int t = 0; t < n; t++)
            {
                Vector3 a = M.MultiplyPoint3x4(verts[idx[t * 3]]);
                Vector3 b = M.MultiplyPoint3x4(verts[idx[t * 3 + 1]]);
                Vector3 c = M.MultiplyPoint3x4(verts[idx[t * 3 + 2]]);
                if (!IsCandidate(s, (a + b + c) / 3f)) continue;
                pos.Add(a); pos.Add(b); pos.Add(c);
            }
        }
        if (pos.Count == 0) return null;
        var m2 = new Mesh { name = "__cand" };
        m2.vertices = pos.ToArray();
        m2.triangles = new int[pos.Count];
        for (int i = 0; i < pos.Count; i++) m2.triangles[i] = i;
        m2.RecalculateNormals(); m2.RecalculateBounds();
        var go = new GameObject("__candMarker");
        go.AddComponent<MeshFilter>().sharedMesh = m2;
        var r2 = go.AddComponent<MeshRenderer>();
        var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        var mat = new Material(sh);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 0f, 1f, 1f));
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(1f, 0f, 1f, 1f));
        r2.sharedMaterial = mat;
        L("  marker tris=" + pos.Count / 3 + " shader=" + sh.name);
        return go;
    }

    static void PerspShot(string name, Vector3 pos, Vector3 lookAt, float fov)
    {
        var go = new GameObject("__f232pcam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 80f;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);
            var src = Camera.main;
            if (src != null)
            {
                var sd = src.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                var dd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (sd != null) { dd.renderPostProcessing = false; dd.renderShadows = sd.renderShadows; }
            }
            int w = 1600, h = 900;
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

    // ================= 233 俯视正交渲染 =================
    [MenuItem("Tools/Art/BSL2/233 Top Ortho Render")]
    static void TopOrtho()
    {
        sb.Length = 0;
        L("== 233 top ortho render " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory(OUT);
            OrthoShot("top_ortho", new Vector3(0f, 1.9f, 0f), Quaternion.Euler(90f, 0f, 0f), 13.5f, 8.5f);
            OrthoShot("top_ortho_x3", new Vector3(3.05f, 1.9f, 0.6f), Quaternion.Euler(90f, 0f, 0f), 5.0f, 3.2f);
            OrthoShot("side_ortho_plusX", new Vector3(-6f, 1.5f, 0.6f), Quaternion.Euler(0f, 90f, 0f), 8.5f, 3.2f);
            OrthoShot("side_ortho_minusX", new Vector3(6f, 1.5f, 0.6f), Quaternion.Euler(0f, -90f, 0f), 8.5f, 3.2f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[233] done -> " + LOG);
    }

    static void OrthoShot(string name, Vector3 pos, Quaternion rot, float orthoSize, float aspect)
    {
        var go = new GameObject("__f232cam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = orthoSize * 0.5f;
            cam.nearClipPlane = 0.01f; cam.farClipPlane = 60f;
            cam.transform.position = pos; cam.transform.rotation = rot;
            var src = Camera.main;
            if (src != null)
            {
                var sd = src.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                var dd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (sd != null) { dd.renderPostProcessing = false; dd.renderShadows = sd.renderShadows; }
            }
            int w = 1800, h = Mathf.RoundToInt(1800f / aspect);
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
}
