using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Client401
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client401.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fly_20261229";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 32f)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam401");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov;
        c.nearClipPlane = 0.02f;
        c.farClipPlane = 100f;
        c.allowHDR = true;
        c.allowMSAA = true;
        go.transform.position = cam;
        go.transform.LookAt(look);
        var rt = new RenderTexture(1600, 1000, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        c.targetTexture = rt;
        c.Render();
        var tex = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0);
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

    static Vector3 DorsalW(Transform fly)
    {
        var thorax = FindDeep(fly, "thorax");
        Vector3 sum = Vector3.zero; int n = 0;
        foreach (var tn in new[] { "tarsus_end_T1_left", "tarsus_end_T1_right", "tarsus_end_T2_left", "tarsus_end_T2_right", "tarsus_end_T3_left", "tarsus_end_T3_right" })
        {
            var tb = FindDeep(fly, tn);
            if (tb != null) { sum += tb.position; n++; }
        }
        if (thorax != null && n > 0)
        {
            Vector3 d = thorax.position - sum / n;
            if (d.sqrMagnitude > 1e-10f) return d.normalized;
        }
        return Vector3.up;
    }

    // 沿背-腹轴投影整只果蝇网格顶点，取腹侧最低点到 root 的距离（= 站立时 root 离接触面的高度）
    static float FeetDrop(Transform fly, Vector3 dorsal)
    {
        float minP = float.MaxValue;
        Vector3 root = fly.position;
        foreach (var mf in fly.GetComponentsInChildren<MeshFilter>(true))
        {
            var m = mf.sharedMesh;
            if (m == null) continue;
            var vs = m.vertices;
            var tr = mf.transform;
            for (int i = 0; i < vs.Length; i++)
            {
                Vector3 w = tr.TransformPoint(vs[i]);
                float p = Vector3.Dot(w - root, dorsal);
                if (p < minP) minP = p;
            }
        }
        return -minP;
    }

    static float RadiusAt(Transform bodyT, Vector3 c, float y)
    {
        float rMax = 0f; int n = 0;
        var mf = bodyT.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return 0.075f;
        var vs = mf.sharedMesh.vertices;
        var tr = mf.transform;
        for (int i = 0; i < vs.Length; i++)
        {
            Vector3 w = tr.TransformPoint(vs[i]);
            if (Mathf.Abs(w.y - y) > 0.012f) continue;
            float dx = w.x - c.x, dz = w.z - c.z;
            float r = Mathf.Sqrt(dx * dx + dz * dz);
            if (r > rMax) rMax = r;
            n++;
        }
        return n > 0 ? rMax : 0.075f;
    }

    [MenuItem("Tools/Art/BSL2/401 Fix Bottom Flies On Glass Floor")]
    static void Run()
    {
        sb.Length = 0;
        L("== 401 bottom on glass floor v2 " + DateTime.Now.ToString("s"));
        try
        {
            if (EditorApplication.isPlaying) { L("IN PLAY MODE - abort"); return; }
            var go = GameObject.Find("Group_观察台/实验果蝇");
            if (go == null) go = GameObject.Find("Group_观察台/Obs_DecimatedFlies");
            Transform grp = go.transform;
            var comp = grp.GetComponent<AnesthesiaFliesIdleFlight>();

            var body = GameObject.Find("Group_观察台/麻醉瓶/Bottle_Body");
            var mf = body.GetComponent<MeshFilter>();
            var tr = mf.transform;
            var vs = mf.sharedMesh.vertices;
            var bb = body.GetComponent<Renderer>().bounds;
            Vector3 bc = new Vector3(bb.center.x, 0.98f, bb.center.z);
            float minY = float.MaxValue;
            foreach (var v in vs) { float y = tr.TransformPoint(v).y; if (y < minY) minY = y; }
            float floorY = minY + 0.0004f;
            L("  body minY=" + minY.ToString("F4") + " floorY=" + floorY.ToString("F4"));

            var flies = new List<Transform>();
            foreach (Transform c in grp) if (c.name.StartsWith("Obs_DecimatedFly_")) flies.Add(c);
            if (flies.Count < 4) return;

            float[] wallAng = { -105f, -35f };
            float[] wallY = { 0.966f, 0.986f };
            for (int i = 0; i < 4; i++)
            {
                var f = flies[i];
                Vector3 dorsal = DorsalW(f);
                float drop = FeetDrop(f, dorsal);
                Vector3 pos = f.position;
                if (i < 2)
                {
                    float rad = wallAng[i] * Mathf.Deg2Rad;
                    Vector3 nOut = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                    float rInner = RadiusAt(tr, bc, wallY[i]);
                    float rPos = Mathf.Max(0.02f, rInner - drop);
                    pos = new Vector3(bc.x + nOut.x * rPos, wallY[i], bc.z + nOut.z * rPos);
                    L("  WALL   " + f.name + " drop=" + drop.ToString("F4") + " rInner=" + rInner.ToString("F4") + " -> pos=" + pos.ToString("F4"));
                }
                else
                {
                    pos = new Vector3(pos.x, floorY + drop, pos.z);
                    L("  BOTTOM " + f.name + " drop=" + drop.ToString("F4") + " oldY=" + f.position.y.ToString("F4") + " -> y=" + pos.y.ToString("F4"));
                }
                f.position = pos;
            }

            comp.EditorBuild();
            var look = new Vector3(bc.x, 0.985f, bc.z + 0.02f);
            var cam = new Vector3(bc.x + 0.58f, 1.14f, bc.z - 0.40f);
            comp.EditorPoseRest();
            Shot("floor_rest", cam, look, 32f);
            Shot("floor_rest_low", new Vector3(bc.x + 0.40f, 0.985f, bc.z - 0.30f), new Vector3(bc.x, 0.935f, bc.z), 34f);
            comp.EditorPoseOneFlight(2, 0.42f, 1.6f);
            Shot("floor_flight", cam, look, 32f);

            comp.EditorRestoreAuthored();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[401] done");
    }
}
