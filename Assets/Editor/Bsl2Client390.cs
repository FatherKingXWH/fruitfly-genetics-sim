using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Bsl2Client390
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client390.txt";
    const string FBX = "Assets/Scene/Test/Models/BSL2_Lab_100m2.fbx";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8); }

    [MenuItem("Tools/Art/BSL2/390 Diagnose Clock And Split")]
    static void Run()
    {
        sb.Length = 0;
        L("== 390 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Lab/Lab_Fittings");
            var r = go.GetComponent<MeshRenderer>();
            var mf = go.GetComponent<MeshFilter>();
            var cur = mf.sharedMesh;
            var ext = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Scene/Test/Generated/M_Lab_Extinguisher.asset");
            L("CUR verts=" + cur.vertexCount + " tris=" + cur.triangles.Length / 3 + " sub=" + cur.subMeshCount + " mats=" + r.sharedMaterials.Length);
            L("EXT verts=" + ext.vertexCount + " tris=" + ext.triangles.Length / 3 + " sub=" + ext.subMeshCount);
            for (int s = 0; s < ext.subMeshCount; s++)
            {
                var tr = ext.GetTriangles(s);
                if (tr.Length == 0) continue;
                var b = new Bounds(); bool init = false;
                foreach (int vi in tr) { var v = ext.vertices[vi]; if (!init) { b = new Bounds(v, Vector3.zero); init = true; } else b.Encapsulate(v); }
                var wb = new Bounds(); bool winit = false;
                foreach (int vi in tr) { var v = go.transform.TransformPoint(ext.vertices[vi]); if (!winit) { wb = new Bounds(v, Vector3.zero); winit = true; } else wb.Encapsulate(v); }
                var mat = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null;
                L("  EXT sub" + s + " tris=" + tr.Length / 3 + " mat=" + (mat == null ? "null" : mat.name) + " local=" + b.center.ToString("F3") + "/" + b.size.ToString("F3") + " world=" + wb.center.ToString("F3") + "/" + wb.size.ToString("F3"));
            }
            // 原始 FBX 内的 Lab_Fittings
            var all = AssetDatabase.LoadAllAssetsAtPath(FBX);
            L("-- fbx assets " + all.Length);
            Mesh orig = null;
            foreach (var o in all)
                if (o is Mesh mm) { L("  Mesh " + mm.name + " v=" + mm.vertexCount + " sub=" + mm.subMeshCount); if (mm.vertexCount == 66486) orig = mm; }
            if (orig != null)
            {
                L("ORIG found " + orig.name + " tris=" + orig.triangles.Length / 3 + " sub=" + orig.subMeshCount);
                for (int s = 0; s < orig.subMeshCount; s++)
                {
                    var tr = orig.GetTriangles(s);
                    var curTr = s < cur.subMeshCount ? cur.GetTriangles(s) : new int[0];
                    var mat = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null;
                    L("  sub" + s + " orig=" + tr.Length / 3 + " cur=" + curTr.Length / 3 + " mat=" + (mat == null ? "null" : mat.name));
                }
            }
            else L("ORIG NOT FOUND");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[390] done -> " + LOG);
    }
}
