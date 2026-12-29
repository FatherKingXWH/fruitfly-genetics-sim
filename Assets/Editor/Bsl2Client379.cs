using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Client379
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client379.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/client_20261229";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8); }
    static string GetPath(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

    static void Shot(string name, Vector3? cam, Vector3? look, float fov = 52f, int w = 1600, int h = 1000)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov;
        c.nearClipPlane = 0.02f;
        c.farClipPlane = 100f;
        c.allowHDR = true;
        c.allowMSAA = true;
        var sv = SceneView.lastActiveSceneView;
        Vector3 p, q;
        if (cam.HasValue) { p = cam.Value; q = look.Value; }
        else if (sv != null && sv.camera != null) { p = sv.camera.transform.position; q = p + sv.camera.transform.forward; }
        else { p = new Vector3(-4.6f, 1.65f, 2.9f); q = new Vector3(1.5f, 2.1f, -3.95f); }
        go.transform.position = p;
        go.transform.LookAt(q);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        c.targetTexture = rt;
        c.Render();
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("  SHOT " + name + " cam=" + p.ToString("F3") + " look=" + q.ToString("F3"));
    }

    [MenuItem("Tools/Art/BSL2/379 Diagnose Extinguisher And State")]
    static void Run()
    {
        sb.Length = 0;
        L("== 379 diagnose " + DateTime.Now.ToString("s"));
        try
        {
            L("-- red-dominant materials in scene renderers --");
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>())
            {
                if (!r.gameObject.activeInHierarchy) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    Color c = Color.white;
                    if (m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
                    else if (m.HasProperty("_Color")) c = m.GetColor("_Color");
                    bool red = c.r > 0.30f && c.r > c.g * 1.8f && c.r > c.b * 1.8f;
                    bool named = m.name.ToLower().Contains("red") || m.name.ToLower().Contains("fire") || m.name.ToLower().Contains("exting");
                    if ((red || named) && seen.Add(GetPath(r.transform) + "|" + m.name))
                        L("  " + GetPath(r.transform) + " mat=" + m.name + " c=" + c.ToString("F3") + " bounds c=" + r.bounds.center.ToString("F3") + " s=" + r.bounds.size.ToString("F3"));
                }
            }
            L("-- clock / wall anchors --");
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>())
            {
                if (r.name.ToLower().Contains("clock") || r.name.ToLower().Contains("shelf") || r.name.ToLower().Contains("extin"))
                    L("  " + GetPath(r.transform) + " c=" + r.bounds.center.ToString("F3") + " s=" + r.bounds.size.ToString("F3"));
            }
            L("-- observation station current --");
            foreach (var n in new[] { "Obs_AnesthesiaBottle", "Obs_CottonPlug", "Obs_Dropper", "Obs_PetriDish", "Obs_Flies", "Obs_Fly_2", "Obs_Fly_3" })
            {
                var go = GameObject.Find("Group_观察台/" + n);
                if (go == null) { L("  MISSING " + n); continue; }
                var b = new Bounds(); bool init = false;
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.gameObject.activeInHierarchy) { if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds); }
                L("  " + n + " pos=" + go.transform.position.ToString("F4") + " rot=" + go.transform.eulerAngles.ToString("F2") + " scale=" + go.transform.localScale.ToString("F4") + " bounds=" + (init ? b.center.ToString("F4") + " s=" + b.size.ToString("F4") : "none"));
            }
            Shot("before_now", null, null, 52f, 1600, 1000);
            Shot("before_obs", new Vector3(-4.85f, 1.42f, -1.35f), new Vector3(-5.95f, 0.96f, -0.55f), 42f, 1600, 1000);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[379] done -> " + LOG);
    }

    [MenuItem("Tools/Art/BSL2/380 Diagnose Lab Fittings Mesh")]
    static void Fittings()
    {
        sb.Length = 0;
        L("== 380 lab fittings mesh " + DateTime.Now.ToString("s"));
        try
        {
            foreach (var p in new[] { "Lab_BSL2_Model/Visual/Lab/Lab_Fittings", "Lab_BSL2_Model/Visual/Corridor/Corridor_Fittings" })
            {
                var go = GameObject.Find(p);
                if (go == null) { L("MISSING " + p); continue; }
                var r = go.GetComponent<MeshRenderer>();
                var mf = go.GetComponent<MeshFilter>();
                if (r == null || mf == null || mf.sharedMesh == null) { L("NO MESH " + p); continue; }
                var mesh = mf.sharedMesh;
                L("== " + p + " verts=" + mesh.vertexCount + " tris=" + mesh.triangles.Length / 3 + " sub=" + mesh.subMeshCount + " mats=" + r.sharedMaterials.Length + " lightmap=" + r.lightmapIndex + " so=" + r.lightmapScaleOffset);
                L("  uv=" + mesh.uv.Length + " uv2=" + mesh.uv2.Length + " uv3=" + mesh.uv3.Length + " normals=" + mesh.normals.Length + " tangents=" + mesh.tangents.Length + " colors=" + mesh.colors.Length);
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var mat = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null;
                    int triCount = (int)mesh.GetIndexCount(s);
                    L("  sub" + s + " tris=" + triCount / 3 + " mat=" + (mat == null ? "null" : mat.name) + " shader=" + (mat == null ? "-" : mat.shader.name));
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[380] done -> " + LOG);
    }
}
