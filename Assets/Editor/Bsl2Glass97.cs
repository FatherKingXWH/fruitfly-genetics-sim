using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// 97：玻璃网格法线诊断（验证"白板=菲涅尔被拉满"假设）
public static class Bsl2Glass97
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_glass97.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static string Path(Transform t)
    {
        var parts = new List<string>();
        while (t != null) { parts.Insert(0, t.name); t = t.parent; }
        return string.Join("/", parts.ToArray());
    }

    [MenuItem("Tools/Art/BSL2/97 Glass Mesh Normals Diag")]
    public static void Run()
    {
        sb.Length = 0;
        try
        {
            L("== GlassNormals " + DateTime.Now.ToString("s"));
            var cam = Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
            L("camera=" + camPos.ToString("F2"));

            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                bool isGlass = false;
                foreach (var m in r.sharedMaterials)
                    if (m != null && (m.name == "glass_clear_v2_Baked" || m.name.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0)) isGlass = true;
                if (!isGlass) continue;

                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mesh = mf.sharedMesh;
                var verts = mesh.vertices;
                var norms = mesh.normals;
                var l2w = mf.transform.localToWorldMatrix;
                var rot = mf.transform.rotation;

                int zeroN = 0;
                for (int i = 0; i < norms.Length; i++)
                    if (norms[i].sqrMagnitude < 0.01f) zeroN++;

                int triCount = 0, dotPos = 0, dotNeg = 0;
                double sumDot = 0;
                int faceCamGeo = 0, faceCamNorm = 0, faceAwayGeo = 0;
                Vector3 sumGeo = Vector3.zero;
                Vector3 center = r.bounds.center;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var tris = mesh.GetTriangles(s);
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        Vector3 a = l2w.MultiplyPoint3x4(verts[tris[i]]);
                        Vector3 b = l2w.MultiplyPoint3x4(verts[tris[i + 1]]);
                        Vector3 c = l2w.MultiplyPoint3x4(verts[tris[i + 2]]);
                        Vector3 geo = Vector3.Cross(b - a, c - a);
                        if (geo.sqrMagnitude < 1e-12f) continue;
                        geo.Normalize();
                        Vector3 vn = (rot * ((norms[tris[i]] + norms[tris[i + 1]] + norms[tris[i + 2]]) / 3f));
                        if (vn.sqrMagnitude > 1e-8f) vn.Normalize();
                        float d = Vector3.Dot(geo, vn);
                        sumDot += d; triCount++;
                        if (d > 0) dotPos++; else dotNeg++;
                        sumGeo += geo;
                        Vector3 toCam = (camPos - (a + b + c) / 3f).normalized;
                        if (Vector3.Dot(geo, toCam) > 0) faceCamGeo++; else faceAwayGeo++;
                        if (Vector3.Dot(vn, toCam) > 0) faceCamNorm++;
                    }
                }
                L("### " + Path(r.transform) + "  enabled=" + r.enabled);
                L("   mesh=" + mesh.name + " verts=" + verts.Length + " tris=" + triCount + " hasNormals=" + (norms != null && norms.Length > 0)
                    + " zeroNormals=" + zeroN);
                L("   dot(geoNormal, vertexNormal): avg=" + (triCount > 0 ? (sumDot / triCount).ToString("F3") : "-")
                    + " 同向=" + dotPos + " 反向=" + dotNeg + (dotNeg > dotPos ? "   <<< 法线与几何面反向（疑似法线反了）" : ""));
                L("   朝向相机: 几何面=" + faceCamGeo + " 顶点法线=" + faceCamNorm + " 背向相机几何面=" + faceAwayGeo
                    + (faceCamNorm == 0 && triCount > 0 ? "   <<< 顶点法线全部背向相机" : ""));
                L("   几何法线合力方向=" + (sumGeo.sqrMagnitude > 1e-9f ? sumGeo.normalized.ToString("F2") : "0") + " (零=双面各半)");
                L("   bounds center=" + center.ToString("F2") + " size=" + r.bounds.size.ToString("F2"));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { }
        Debug.Log("[Bsl2Glass97] written");
    }
}
