using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Lab_Fittings 材质统计 —— 定位悬浮面板属于哪个材质
// 231  Fittings Material Stats —— 每个子网格的材质 / 三角数 / 世界包围盒 / y 分布
public static class Bsl2Diag231
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag231.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    [MenuItem("Tools/Art/BSL2/231 Fittings Material Stats")]
    static void Run()
    {
        sb.Length = 0;
        L("== 231 fittings material stats " + DateTime.Now.ToString("s"));
        try
        {
            string nm = "Lab_Fittings";
            MeshRenderer mr = null;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                if (r.name == nm) { mr = r; break; }
            if (mr == null) { L("ERR not found"); Flush(); return; }
            var mf = mr.GetComponent<MeshFilter>();
            var mesh = mf.sharedMesh;
            var verts = mesh.vertices;
            var M = mr.transform.localToWorldMatrix;
            L("[OBJ] " + nm + " verts=" + verts.Length + " subMeshes=" + mesh.subMeshCount + " bounds=" + mr.bounds.ToString("F2"));

            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var idx = mesh.GetIndices(s);
                int n = idx.Length / 3;
                var min = new Vector3(1e9f, 1e9f, 1e9f);
                var max = new Vector3(-1e9f, -1e9f, -1e9f);
                // y 直方图（每 0.2m 一档）
                var hist = new int[16];
                // 悬空候选：三角形中心在台面上方（y 1.0~1.9）且远离墙面
                int floating = 0;
                var fmin = new Vector3(1e9f, 1e9f, 1e9f);
                var fmax = new Vector3(-1e9f, -1e9f, -1e9f);
                for (int t = 0; t < n; t++)
                {
                    Vector3 a = M.MultiplyPoint3x4(verts[idx[t * 3]]);
                    Vector3 b = M.MultiplyPoint3x4(verts[idx[t * 3 + 1]]);
                    Vector3 c = M.MultiplyPoint3x4(verts[idx[t * 3 + 2]]);
                    min = Vector3.Min(min, a); max = Vector3.Max(max, a);
                    min = Vector3.Min(min, b); max = Vector3.Max(max, b);
                    min = Vector3.Min(min, c); max = Vector3.Max(max, c);
                    Vector3 cen = (a + b + c) / 3f;
                    int bin = Mathf.Clamp(Mathf.FloorToInt(cen.y / 0.2f), 0, 15);
                    hist[bin]++;
                    // 主实验室内部（远离四面墙 x±6.2 / z±3.95）且在台面上方
                    bool inside = Mathf.Abs(cen.x) < 5.6f && Mathf.Abs(cen.z) < 3.4f;
                    if (inside && cen.y > 1.0f && cen.y < 1.95f)
                    {
                        floating++;
                        fmin = Vector3.Min(fmin, cen); fmax = Vector3.Max(fmax, cen);
                    }
                }
                var m = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                L("");
                L("  [sub " + s + "] " + (m == null ? "null" : m.name) + " tris=" + n
                    + " min=(" + min.x.ToString("F2") + "," + min.y.ToString("F2") + "," + min.z.ToString("F2") + ")"
                    + " max=(" + max.x.ToString("F2") + "," + max.y.ToString("F2") + "," + max.z.ToString("F2") + ")");
                L("    y直方图(0.2m/档): " + string.Join(" ", Array.ConvertAll(hist, x => x.ToString())));
                if (floating > 0)
                    L("    >> 房间内部悬空候选 tris=" + floating
                        + " center=" + ((fmin + fmax) * 0.5f).ToString("F2") + " span=" + (fmax - fmin).ToString("F2"));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[231] done -> " + LOG);
    }
}
