using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class Bsl2Diag417
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag417.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static Bounds WorldBounds(Mesh m, Transform tr, int sub)
    {
        var vs = m.vertices;
        var t = m.GetTriangles(sub);
        var b = new Bounds(); bool first = true;
        for (int i = 0; i < t.Length; i++)
        {
            var p = tr.TransformPoint(vs[t[i]]);
            if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
        }
        return b;
    }

    static void ShotSceneView()
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) { L("NO SCENEVIEW"); return; }
        var src = sv.camera;
        L("SCENEVIEW cam=" + src.transform.position.ToString("F3") + " rot=" + src.transform.eulerAngles.ToString("F1") + " fov=" + src.fieldOfView);
        var go = new GameObject("_ShotCam417");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = src.fieldOfView; c.nearClipPlane = 0.02f; c.farClipPlane = 60f;
        c.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        go.transform.position = src.transform.position;
        go.transform.rotation = src.transform.rotation;
        var rt = new RenderTexture(1200, 800, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        c.targetTexture = rt; c.Render();
        var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); tex.Apply();
        RenderTexture.active = null; c.targetTexture = null;
        File.WriteAllBytes(Path.Combine(OUT, "sv_417.png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("SHOT sv_417");
    }

    [MenuItem("Tools/Art/BSL2/417 Door Detail And Material Compare")]
    static void Run()
    {
        sb.Length = 0;
        L("== 417 " + DateTime.Now.ToString("s"));
        try
        {
            ShotSceneView();

            var cf = GameObject.Find("Lab_BSL2_Model/Visual/Corridor/Corridor_Fittings");
            if (cf != null)
            {
                var mf = cf.GetComponent<MeshFilter>();
                var r = cf.GetComponent<MeshRenderer>();
                var m = mf.sharedMesh;
                var mats = r.sharedMaterials;
                L("== Corridor_Fittings SUBS 0..16");
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var b = WorldBounds(m, cf.transform, s);
                    L("  S" + s + " " + (s < mats.Length && mats[s] != null ? mats[s].name : "null")
                      + " tris=" + m.GetTriangles(s).Length / 3
                      + " c=" + b.center.ToString("F3") + " sz=" + b.size.ToString("F3"));
                }
            }

            L("== DOOR LEAF/FRAME WORLD BOUNDS");
            foreach (var name in new[] {
                "Door_Anteroom_Lab_Frame", "Door_Anteroom_Lab_Leaf", "Door_Anteroom_Lab_Leaf_Glass",
                "Door_Corridor_Anteroom_Frame", "Door_Corridor_Anteroom_Leaf", "Door_Corridor_Anteroom_Leaf_Glass",
                "Door_Lab_Waste_Frame", "Door_Lab_Waste_Leaf", "Door_Lab_Waste_Leaf_Glass" })
            {
                var go = GameObject.Find(name);
                if (go == null) { L("  MISSING " + name); continue; }
                var mf = go.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var b = WorldBounds(mf.sharedMesh, go.transform, 0);
                L("  " + name + " c=" + b.center.ToString("F3") + " sz=" + b.size.ToString("F3") + " pos=" + go.transform.position.ToString("F3"));
            }

            L("== STEEL MATERIAL COMPARE");
            var shelf = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_IslandShelf");
            var inc = GameObject.Find("Lab_BSL2_Model/Visual/E04_CO2Incubator/E04_Incubator");
            var sm = shelf.GetComponent<MeshRenderer>().sharedMaterials[5];
            var im = inc.GetComponent<MeshRenderer>().sharedMaterials[5];
            foreach (var mm in new[] { sm, im })
            {
                if (mm == null) continue;
                L("  " + mm.name + " id=" + mm.GetInstanceID() + " path=" + AssetDatabase.GetAssetPath(mm)
                  + " sh=" + mm.shader.name);
                foreach (var pn in new[] { "_BaseColor", "_EmissionColor", "_Metallic", "_Smoothness", "_GIWeight" })
                    if (mm.HasProperty(pn)) L("    " + pn + "=" + (pn.EndsWith("Color") ? mm.GetColor(pn).ToString("F3") : mm.GetFloat(pn).ToString("F3")));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[417] done -> " + LOG);
    }
}
