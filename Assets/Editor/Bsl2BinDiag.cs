// -*- coding: utf-8 -*-
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class Bsl2BinDiag
{
    const string LogPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_bin_diag.txt";

    [MenuItem("Tools/Art/BSL2/950 Diag Biohazard Bin")]
    public static void Run()
    {
        var lines = new List<string>();
        var root = GameObject.Find("Group_分子标记分析台/10-01_垃圾桶");
        lines.Add("root=" + (root != null));
        if (root == null) { File.WriteAllLines(LogPath, lines); return; }
        lines.Add("root pos=" + root.transform.position + " rot=" + root.transform.localRotation.eulerAngles + " scale=" + root.transform.localScale);
        foreach (Transform tr in root.transform)
        {
            var mf = tr.GetComponent<MeshFilter>();
            var mr = tr.GetComponent<MeshRenderer>();
            var mb = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds();
            Bounds wb = new Bounds();
            if (mr != null)
            {
                var b = mr.bounds;
                wb = b;
            }
            lines.Add("--- " + tr.name
                + "\n  localPos=" + tr.localPosition + " localRot=" + tr.localRotation.eulerAngles + " localScale=" + tr.localScale
                + "\n  worldPos=" + tr.position + " worldRot=" + tr.rotation.eulerAngles
                + "\n  meshBounds center=" + mb.center + " size=" + mb.size + " min=" + mb.min + " max=" + mb.max
                + "\n  worldBounds min=" + wb.min + " max=" + wb.max + " size=" + wb.size
                + "\n  verts=" + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.vertexCount : 0)
                + " tris=" + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0)
                + " mats=" + (mr != null ? string.Join(",", mr.sharedMaterials.Select(m => m != null ? m.name : "null")) : ""));
        }
        File.WriteAllLines(LogPath, lines, System.Text.Encoding.UTF8);
    }

    [MenuItem("Tools/Art/BSL2/951 Dump Hollow Mesh")]
    public static void DumpHollow()
    {
        var lines = new List<string>();
        var mf = GameObject.Find("Group_分子标记分析台/10-01_垃圾桶/E63_WasteBin").GetComponent<MeshFilter>();
        var m = mf.sharedMesh;
        lines.Add("mesh=" + m.name + " verts=" + m.vertexCount + " sub=" + m.subMeshCount
            + " bounds=" + m.bounds.center + " size=" + m.bounds.size
            + " trisTotal=" + m.triangles.Length / 3);
        for (int s = 0; s < m.subMeshCount; s++)
            lines.Add("  sub" + s + " tris=" + m.GetTriangles(s).Length / 3);
        var src = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Scene/Test/Generated/PCR/M_E63_WasteBin_Hollow.asset");
        lines.Add("asset=" + (src != null));
        File.WriteAllLines(LogPath, lines, System.Text.Encoding.UTF8);
    }
}
