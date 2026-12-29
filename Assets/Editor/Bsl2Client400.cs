using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Client400
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client400.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fly_20261229";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 32f)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam400");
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

    static Vector3 FwdW(Transform fly)
    {
        var head = FindDeep(fly, "head");
        var abd = FindDeep(fly, "abdomen_4");
        if (head != null && abd != null)
        {
            Vector3 d = head.position - abd.position;
            if (d.sqrMagnitude > 1e-10f) return d.normalized;
        }
        return Vector3.forward;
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
            if (Mathf.Abs(w.y - y) > 0.006f) continue;
            float dx = w.x - c.x, dz = w.z - c.z;
            float r = Mathf.Sqrt(dx * dx + dz * dz);
            if (r > rMax) rMax = r;
            n++;
        }
        return n > 0 ? rMax : 0.075f;
    }

    [MenuItem("Tools/Art/BSL2/400 Two On Bottom Two On Wall")]
    static void Run()
    {
        sb.Length = 0;
        L("== 400 two bottom two wall " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Group_观察台/实验果蝇");
            if (go == null) go = GameObject.Find("Group_观察台/Obs_DecimatedFlies");
            Transform grp = go.transform;
            var comp = grp.GetComponent<AnesthesiaFliesIdleFlight>();

            var body = GameObject.Find("Group_观察台/麻醉瓶/Bottle_Body");
            var med = GameObject.Find("Group_观察台/麻醉瓶/Bottle_Medium");
            var bb = body.GetComponent<Renderer>().bounds;
            var mb = med.GetComponent<Renderer>().bounds;
            Vector3 bc = new Vector3(bb.center.x, 0.98f, bb.center.z);
            float medTop = mb.max.y;
            L("  bottle bc=" + bc.ToString("F4") + " medTop=" + medTop.ToString("F4") + " medExt=" + mb.extents.ToString("F4"));

            var flies = new List<Transform>();
            foreach (Transform c in grp) if (c.name.StartsWith("Obs_DecimatedFly_")) flies.Add(c);
            L("  flies=" + flies.Count);
            if (flies.Count < 4) return;

            // 瓶壁 2 只：fly1 / fly2
            float[] wallAng = { -105f, -35f };
            float[] wallY = { 0.966f, 0.986f };
            float[] wallTilt = { -9f, 6f };
            // 瓶底 2 只：fly3 / fly4（培养基面上，朝相机的角度略不同）
            float[] botAng = { -75f, 40f };
            float[] botR = { 0.030f, 0.032f };
            float[] botYaw = { 150f, 20f };
            float botY = medTop + 0.004f;

            var newPos = new List<Vector3>();
            var newRot = new List<Quaternion>();
            var wingOrig = new List<Quaternion[]>();
            for (int i = 0; i < 4; i++)
            {
                var f = flies[i];
                Vector3 fwdL = f.InverseTransformDirection(FwdW(f));
                Vector3 dorL = f.InverseTransformDirection(DorsalW(f));
                Quaternion basisInv = Quaternion.Inverse(Quaternion.LookRotation(fwdL, dorL));
                Vector3 pos; Quaternion q;
                if (i < 2)
                {
                    float rad = wallAng[i] * Mathf.Deg2Rad;
                    Vector3 nOut = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                    float rInner = RadiusAt(body.transform, bc, wallY[i]);
                    float rPos = Mathf.Max(0.02f, rInner - 0.0065f);
                    pos = new Vector3(bc.x + nOut.x * rPos, wallY[i], bc.z + nOut.z * rPos);
                    q = Quaternion.LookRotation(Vector3.up, -nOut) * basisInv;
                    q = Quaternion.AngleAxis(wallTilt[i], nOut) * q;
                    L("  WALL   " + f.name + " ang=" + wallAng[i] + " y=" + wallY[i].ToString("F3") + " pos=" + pos.ToString("F4"));
                }
                else
                {
                    float rad = botAng[i - 2] * Mathf.Deg2Rad;
                    Vector3 rDir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                    pos = new Vector3(bc.x + rDir.x * botR[i - 2], botY, bc.z + rDir.z * botR[i - 2]);
                    float yr = botYaw[i - 2] * Mathf.Deg2Rad;
                    Vector3 fwdW = new Vector3(Mathf.Cos(yr), 0f, Mathf.Sin(yr));
                    q = Quaternion.LookRotation(fwdW, Vector3.up) * basisInv;
                    L("  BOTTOM " + f.name + " ang=" + botAng[i - 2] + " r=" + botR[i - 2] + " y=" + botY.ToString("F4") + " pos=" + pos.ToString("F4"));
                }
                f.position = pos;
                f.rotation = q;
                newPos.Add(pos); newRot.Add(q);
                wingOrig.Add(new[] { FindDeep(f, "thorax_wing_left").localRotation, FindDeep(f, "thorax_wing_right").localRotation });
            }

            comp.EditorBuild();
            var look = new Vector3(bc.x, 0.985f, bc.z + 0.02f);
            var cam = new Vector3(bc.x + 0.58f, 1.14f, bc.z - 0.40f);
            comp.EditorPoseRest();
            Shot("mix_rest", cam, look, 32f);
            comp.EditorPoseOneFlight(0, 0.42f, 0f);
            Shot("mix_flight_wall", cam, look, 32f);
            comp.EditorPoseOneFlight(2, 0.42f, 1.6f);
            Shot("mix_flight_bottom", cam, look, 32f);

            for (int i = 0; i < 4; i++)
            {
                flies[i].position = newPos[i];
                flies[i].rotation = newRot[i];
                FindDeep(flies[i], "thorax_wing_left").localRotation = wingOrig[i][0];
                FindDeep(flies[i], "thorax_wing_right").localRotation = wingOrig[i][1];
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[400] done");
    }
}
