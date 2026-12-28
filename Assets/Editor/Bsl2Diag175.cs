using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// 轻量版共面检测（171 太重卡死主线程，此为替代）
// 175  Screen Coplanar Lite —— 只比较「同一个 Mesh 内 screen 材质三角形 vs 其它材质三角形」
//      以及「屏幕 renderer 的 bounds 内其它 renderer 的少量三角形」，三角形上限可控
public static class Bsl2Diag175
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag175.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    const int MAX_SCREEN_TRIS = 400;   // 屏幕三角形上限，超过则抽样
    const int MAX_OTHER_TRIS = 3000;   // 候选三角形上限，超过则跳过
    const float DIST_MM = 4f;          // 判定共面的最大平面距离

    [MenuItem("Tools/Art/BSL2/175 Screen Coplanar Lite")]
    static void Run()
    {
        sb.Length = 0;
        L("== 175 coplanar lite " + DateTime.Now.ToString("s"));
        try
        {
            var all = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            int screenRenderers = 0, pairs = 0;

            foreach (var s in all)
            {
                if (!s.gameObject.activeInHierarchy) continue;
                int sSlot = -1;
                var mats = s.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name.IndexOf("screen", StringComparison.OrdinalIgnoreCase) >= 0) { sSlot = i; break; }
                if (sSlot < 0) continue;

                var mf = s.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mesh = mf.sharedMesh;
                if (mesh.subMeshCount != mats.Length) { L("  SKIP " + s.name + " subMesh != mats"); continue; }

                var verts = mesh.vertices;
                var M = s.transform.localToWorldMatrix;
                screenRenderers++;

                // ---- 收集 screen 子网格三角形（世界空间），带抽样上限 ----
                var sTris = new List<Vector3[]>();
                var idx = mesh.GetIndices(sSlot);
                int n = idx.Length / 3;
                int step = Mathf.Max(1, n / MAX_SCREEN_TRIS);
                for (int t = 0; t < n; t += step)
                {
                    Vector3 a = M.MultiplyPoint3x4(verts[idx[t * 3]]);
                    Vector3 b = M.MultiplyPoint3x4(verts[idx[t * 3 + 1]]);
                    Vector3 c = M.MultiplyPoint3x4(verts[idx[t * 3 + 2]]);
                    Vector3 nn = Vector3.Cross(b - a, c - a);
                    if (nn.sqrMagnitude < 1e-12f) continue;
                    nn.Normalize();
                    sTris.Add(new[] { a, b, c, nn, (a + b + c) / 3f });
                }
                if (sTris.Count == 0) continue;

                // ---- A. 同 mesh 内其它子网格 ----
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    if (sub == sSlot) continue;
                    var oidx = mesh.GetIndices(sub);
                    int on = oidx.Length / 3;
                    if (on > MAX_OTHER_TRIS) { L("  " + s.name + " sub" + sub + " tris=" + on + " (>limit, skip)"); continue; }
                    int cnt = 0; float best = 999f;
                    for (int t = 0; t < on; t++)
                    {
                        Vector3 a = M.MultiplyPoint3x4(verts[oidx[t * 3]]);
                        Vector3 b = M.MultiplyPoint3x4(verts[oidx[t * 3 + 1]]);
                        Vector3 c = M.MultiplyPoint3x4(verts[oidx[t * 3 + 2]]);
                        Vector3 nn = Vector3.Cross(b - a, c - a);
                        if (nn.sqrMagnitude < 1e-12f) continue;
                        nn.Normalize();
                        Vector3 oc = (a + b + c) / 3f;
                        foreach (var st in sTris)
                        {
                            if (Mathf.Abs(Vector3.Dot(nn, st[3])) < 0.985f) continue;
                            float d = Mathf.Abs(Vector3.Dot(oc - st[0], st[3]));
                            if (d > DIST_MM * 0.001f) continue;
                            cnt++; if (d < best) best = d;
                        }
                    }
                    if (cnt > 0)
                    {
                        pairs++;
                        L("  [SAME-MESH] " + s.name + " screenSlot=" + sSlot + " vs sub" + sub + "(" + (mats[sub] == null ? "null" : mats[sub].name) + ")"
                            + " coplanarTris=" + cnt + " minDist=" + (best * 1000f).ToString("F2") + "mm");
                    }
                }

                // ---- B. bounds 内其它 renderer（三角形少的）----
                Bounds bb = s.bounds; bb.Expand(0.02f);
                foreach (var o in all)
                {
                    if (o == s || !o.gameObject.activeInHierarchy) continue;
                    if (!o.bounds.Intersects(bb)) continue;
                    var omf = o.GetComponent<MeshFilter>();
                    if (omf == null || omf.sharedMesh == null) continue;
                    var om = omf.sharedMesh;
                    if (om.triangles.Length / 3 > MAX_OTHER_TRIS) continue;
                    var ov = om.vertices; var ot = om.triangles;
                    var OM = o.transform.localToWorldMatrix;
                    int cnt = 0; float best = 999f;
                    for (int t = 0; t < ot.Length; t += 3)
                    {
                        Vector3 a = OM.MultiplyPoint3x4(ov[ot[t]]);
                        Vector3 b = OM.MultiplyPoint3x4(ov[ot[t + 1]]);
                        Vector3 c = OM.MultiplyPoint3x4(ov[ot[t + 2]]);
                        Vector3 nn = Vector3.Cross(b - a, c - a);
                        if (nn.sqrMagnitude < 1e-12f) continue;
                        nn.Normalize();
                        Vector3 oc = (a + b + c) / 3f;
                        foreach (var st in sTris)
                        {
                            if (Mathf.Abs(Vector3.Dot(nn, st[3])) < 0.985f) continue;
                            float d = Mathf.Abs(Vector3.Dot(oc - st[0], st[3]));
                            if (d > DIST_MM * 0.001f) continue;
                            if (!bb.Contains(oc)) continue;
                            cnt++; if (d < best) best = d;
                        }
                    }
                    if (cnt > 0)
                    {
                        pairs++;
                        L("  [OTHER-MESH] " + s.name + " vs " + o.name
                            + " coplanarTris=" + cnt + " minDist=" + (best * 1000f).ToString("F2") + "mm"
                            + " mats=" + string.Join("|", Array.ConvertAll(o.sharedMaterials, x => x == null ? "null" : x.name)));
                    }
                }
            }
            L("[RESULT] screenRenderers=" + screenRenderers + " coplanarPairs=" + pairs);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[175] done -> " + LOG);
    }
}
