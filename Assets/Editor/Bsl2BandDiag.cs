using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Bsl2BandDiag
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_banddiag.txt";
    const string FBX = "Assets/Scene/Test/Models/BSL2_Lab_100m2.fbx";

    static void Dump(Mesh m, Transform tr, string tag, StringBuilder sb)
    {
        if (m == null) { sb.AppendLine(tag + " NULL"); return; }
        var verts = m.vertices;
        sb.AppendLine("== " + tag + " name=" + m.name + " verts=" + m.vertexCount + " subs=" + m.subMeshCount + " tris=" + m.triangles.Length / 3);
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var tris = m.GetTriangles(s);
            int big = 0; float maxEdge = 0f; int sample = 0;
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                var a = verts[tris[i]]; var b = verts[tris[i + 1]]; var c = verts[tris[i + 2]];
                float e = Mathf.Max((a - b).magnitude, Mathf.Max((b - c).magnitude, (c - a).magnitude));
                if (e > maxEdge) maxEdge = e;
                if (e > 0.6f)
                {
                    big++;
                    if (sample < 3)
                    {
                        sample++;
                        var wa = tr.TransformPoint(a); var wb = tr.TransformPoint(b); var wc = tr.TransformPoint(c);
                        sb.AppendLine(string.Format("    BIGTRI s={0} edge={1:F3} wp0=({2:F2},{3:F2},{4:F2}) wp1=({5:F2},{6:F2},{7:F2}) wp2=({8:F2},{9:F2},{10:F2})",
                            s, e, wa.x, wa.y, wa.z, wb.x, wb.y, wb.z, wc.x, wc.y, wc.z));
                    }
                }
            }
            sb.AppendLine(string.Format("  sub={0} tris={1} big>0.6m={2} maxEdge={3:F3}", s, tris.Length / 3, big, maxEdge));
        }
    }

    [MenuItem("Tools/Art/BSL2/998 Mesh Band Diagnose")]
    static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("== mesh band diag " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Lab/Lab_Fittings");
            if (go != null)
            {
                var mf = go.GetComponent<MeshFilter>();
                var mr = go.GetComponent<MeshRenderer>();
                sb.AppendLine("Lab_Fittings mats=" + string.Join(",", Array.ConvertAll(mr.sharedMaterials, x => x == null ? "null" : x.name)));
                Dump(mf.sharedMesh, go.transform, "CURRENT Lab_Fittings", sb);
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(FBX))
                    if (o is Mesh mm && mm.name == "Lab_Fittings")
                        Dump(mm, go.transform, "ORIGINAL Lab_Fittings", sb);
            }
            var ext = GameObject.Find("Lab_FireExtinguisher");
            if (ext != null)
            {
                var er = ext.GetComponent<MeshRenderer>();
                sb.AppendLine("Ext mats=" + string.Join(",", Array.ConvertAll(er.sharedMaterials, x => x == null ? "null" : x.name)));
                Dump(ext.GetComponent<MeshFilter>().sharedMesh, ext.transform, "Lab_FireExtinguisher", sb);
            }
            var cor = GameObject.Find("Lab_BSL2_Model/Visual/Corridor/Corridor_Fittings");
            if (cor != null) Dump(cor.GetComponent<MeshFilter>().sharedMesh, cor.transform, "CURRENT Corridor_Fittings", sb);
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[998] mesh band diag -> " + LOG);
    }
}
