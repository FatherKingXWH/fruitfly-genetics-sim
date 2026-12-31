using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Diag431
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag431.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static string F(float v) { return v.ToString("F4"); }
    static string Col(Color c) { return "(" + F(c.r) + "," + F(c.g) + "," + F(c.b) + ")"; }
    static string V(Vector3 v) { return "(" + F(v.x) + "," + F(v.y) + "," + F(v.z) + ")"; }

    static void MatDump(Material m, string tag)
    {
        if (m == null) { L(tag + " null"); return; }
        string p = AssetDatabase.GetAssetPath(m);
        L(tag + " name=" + m.name + " id=" + m.GetInstanceID() + " path=" + (p == "" ? "inMemory" : p)
          + " shader=" + m.shader.name);
        foreach (string pn in new[] { "_BaseColor", "_EmissionColor", "_Color" })
            if (m.HasProperty(pn)) L("    " + pn + "=" + Col(m.GetColor(pn)));
        foreach (string pn in new[] { "_Metallic", "_Smoothness", "_GIWeight", "_BaseScale", "_Occlusion" })
            if (m.HasProperty(pn)) L("    " + pn + "=" + F(m.GetFloat(pn)));
        foreach (string pn in new[] { "_BaseMap", "_MainTex" })
            if (m.HasProperty(pn)) { var t = m.GetTexture(pn); L("    " + pn + "=" + (t == null ? "none" : t.name)); }
    }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov = 48f, bool post = false)
    {
        var go = new GameObject("Diag431Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 100f;
        cam.transform.position = pos;
        cam.transform.LookAt(look);
        var ucd = go.AddComponent<UniversalAdditionalCameraData>();
        ucd.renderPostProcessing = post;
        var rt = new RenderTexture(1200, 800, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(SHOTS, name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
    }

    [MenuItem("Tools/Art/BSL2/431 Culture Bottle Plug Diagnostic")]
    static void Run()
    {
        sb.Length = 0;
        L("== 431 " + DateTime.Now.ToString("s"));
        try
        {
            var group = GameObject.Find("培养架/CultureRack_Bottles");
            L("GROUP=" + (group == null ? "MISSING" : group.name + " pos=" + V(group.transform.position) + " scale=" + V(group.transform.localScale)));
            if (group != null)
            {
                foreach (Transform t in group.GetComponentsInChildren<Transform>(true))
                {
                    if (t == group.transform) continue;
                    var r = t.GetComponent<MeshRenderer>();
                    var mf = t.GetComponent<MeshFilter>();
                    if (r == null || mf == null) continue;
                    var b = r.bounds;
                    L("  " + t.name + " localPos=" + V(t.localPosition) + " worldPos=" + V(t.position) + " localScale=" + V(t.localScale)
                      + " boundsMin=" + V(b.min) + " boundsMax=" + V(b.max) + " size=" + V(b.size)
                      + " mesh=" + (mf.sharedMesh == null ? "null" : mf.sharedMesh.name)
                      + " mats=" + string.Join(",", Array.ConvertAll(r.sharedMaterials, m => m == null ? "null" : m.name)));
                }
            }

            L("");
            L("== MESH ASSETS");
            foreach (var path in new[] {
                "Assets/Scene/Test/Generated/Furniture/M_M07_CultureBottle_WithMedium.asset",
                "Assets/Scene/Test/Models/SelfMade_Draft/M07_Plug.fbx",
                "Assets/Scene/Test/Models/SelfMade_Draft/M07_CultureBottle.fbx" })
            {
                L("PATH " + path);
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (o is Mesh m)
                        L("  Mesh " + m.name + " verts=" + m.vertexCount + " tris=" + (m.triangles.Length / 3)
                          + " sub=" + m.subMeshCount + " bounds=" + V(m.bounds.min) + ".." + V(m.bounds.max) + " size=" + V(m.bounds.size));
                    else if (o is Material mm)
                        MatDump(mm, "  Mat ");
                }
            }

            L("");
            L("== OBS COTTON PLUG");
            var plug = GameObject.Find("Group_观察台/麻醉瓶/Obs_CottonPlug");
            if (plug != null)
            {
                var r = plug.GetComponent<MeshRenderer>();
                var mf = plug.GetComponent<MeshFilter>();
                L("  pos=" + V(plug.transform.position) + " localScale=" + V(plug.transform.localScale)
                  + " bounds=" + V(r.bounds.min) + ".." + V(r.bounds.max) + " size=" + V(r.bounds.size)
                  + " mesh=" + (mf.sharedMesh == null ? "null" : mf.sharedMesh.name + " bounds=" + V(mf.sharedMesh.bounds.min) + ".." + V(mf.sharedMesh.bounds.max)));
                foreach (var m in r.sharedMaterials) MatDump(m, "  MAT ");
                var bottle = GameObject.Find("Group_观察台/麻醉瓶/Bottle_Body");
                if (bottle != null) L("  Bottle_Body bounds=" + V(bottle.GetComponent<MeshRenderer>().bounds.min) + ".." + V(bottle.GetComponent<MeshRenderer>().bounds.max));
            }

            L("");
            L("== PLUG MATERIALS");
            foreach (var path in new[] {
                "Assets/Scene/Test/Generated/M_Obs_CottonPlug.mat",
                "Assets/Scene/Test/PlanB/Materials/PlanB_cotton_plug__E_Island_Baked.mat",
                "Assets/Scene/Test/PlanB/Materials/PlanB_cotton_plug__E_North_Baked.mat" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                MatDump(m, "  ");
            }

            Selection.activeObject = null;
            Shot("plug_431_culture_rack", new Vector3(-4.6f, 1.55f, 1.8f), new Vector3(-1.25f, 0.85f, 0.0f), 50f, false);
            Shot("plug_431_culture_close", new Vector3(-2.3f, 1.25f, 0.45f), new Vector3(-1.25f, 0.85f, 0.05f), 42f, false);
            if (plug != null)
            {
                var p = plug.transform.position;
                Shot("plug_431_obs_plug", p + new Vector3(0.30f, 0.10f, 0.30f), p + new Vector3(0f, -0.02f, 0f), 40f, false);
            }
            L("SHOTS OK");
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Diag431] done");
    }
}
