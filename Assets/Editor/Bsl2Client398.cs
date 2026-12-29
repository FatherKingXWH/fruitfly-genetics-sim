using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Client398
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client398.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fly_20261229";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 26f)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam398");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov;
        c.nearClipPlane = 0.005f;
        c.farClipPlane = 100f;
        c.allowHDR = true;
        c.allowMSAA = true;
        go.transform.position = cam;
        go.transform.LookAt(look);
        var rt = new RenderTexture(1400, 900, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        c.targetTexture = rt;
        c.Render();
        var tex = new Texture2D(1400, 900, TextureFormat.RGB24, false);
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1400, 900), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("  SHOT " + name);
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var r = FindDeep(t.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    static Bounds Union(Transform t)
    {
        var rs = t.GetComponentsInChildren<MeshRenderer>(true);
        bool init = false; Bounds b = new Bounds();
        foreach (var r in rs)
        {
            if (!r.gameObject.activeInHierarchy) continue;
            if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    static void LogWings(string tag, Transform fly)
    {
        var wl = FindDeep(fly, "thorax_wing_left");
        var wr = FindDeep(fly, "thorax_wing_right");
        var head = FindDeep(fly, "head");
        var abd = FindDeep(fly, "abdomen_4");
        Vector3 back = abd.position - head.position; back.y = 0f; back.Normalize();
        Vector3 cl = Union(wl).center, cr = Union(wr).center;
        Vector3 dl = cl - wl.position, dr = cr - wr.position;
        L("    " + tag + " tipL=" + (dl).ToString("F4") + " |dl|=" + dl.magnitude.ToString("F4") + " dotL(back)=" + Vector3.Dot(dl.normalized, back).ToString("F2")
          + " |dr|=" + dr.magnitude.ToString("F4") + " dotR(back)=" + Vector3.Dot(dr.normalized, back).ToString("F2"));
    }

    [MenuItem("Tools/Art/BSL2/398 Fly Wing Diagnose")]
    static void Run()
    {
        sb.Length = 0;
        L("== 398 " + DateTime.Now.ToString("s"));
        try
        {
            var grp = GameObject.Find("Group_观察台/实验果蝇");
            var comp = grp.GetComponent<AnesthesiaFliesIdleFlight>();
            L("  comp=" + (comp != null) + " foldDeg=" + (comp != null ? comp.foldDeg : 0));
            var flies = new List<Transform>();
            foreach (Transform c in grp.transform) if (c.name.StartsWith("Obs_DecimatedFly_")) flies.Add(c);
            var orig = new List<Quaternion[]>(); var origPos = new List<Vector3>(); var origRot = new List<Quaternion>();
            foreach (var f in flies)
            {
                origPos.Add(f.position); origRot.Add(f.rotation);
                orig.Add(new[] { FindDeep(f, "thorax_wing_left").localRotation, FindDeep(f, "thorax_wing_right").localRotation });
            }
            var f3 = flies[2];
            L("  fly3=" + f3.name + " pos=" + f3.position.ToString("F4"));

            comp.EditorBuild();
            // spread (original)
            LogWings("ORIG", f3);
            Vector3 c0 = f3.position;
            Shot("diag_fly3_spread", c0 + new Vector3(0.115f, 0.075f, -0.105f), c0, 26f);

            comp.EditorPoseRest();
            LogWings("REST", f3);
            Shot("diag_fly3_rest", f3.position + new Vector3(0.115f, 0.075f, -0.105f), f3.position, 26f);

            comp.EditorPoseOneFlight(2, 0.42f, 0f);
            LogWings("FLY", f3);
            Shot("diag_fly3_fly", f3.position + new Vector3(0.115f, 0.075f, -0.105f), f3.position, 26f);
            comp.EditorPoseOneFlight(2, 0.42f, 1.6f);
            Shot("diag_fly3_fly2", f3.position + new Vector3(0.115f, 0.075f, -0.105f), f3.position, 26f);

            for (int i = 0; i < flies.Count; i++)
            {
                flies[i].position = origPos[i]; flies[i].rotation = origRot[i];
                FindDeep(flies[i], "thorax_wing_left").localRotation = orig[i][0];
                FindDeep(flies[i], "thorax_wing_right").localRotation = orig[i][1];
            }
            L("  restored (scene not saved)");
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[398] done");
    }
}
