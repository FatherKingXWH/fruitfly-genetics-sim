using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Client399
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client399.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fly_20261229";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 32f)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam399");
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

    static bool RadiusAt(Transform bodyT, Vector3 c, float y, out float rMin, out float rMax)
    {
        rMin = float.MaxValue; rMax = 0f; int n = 0;
        var mf = bodyT.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return false;
        var vs = mf.sharedMesh.vertices;
        var tr = mf.transform;
        for (int i = 0; i < vs.Length; i++)
        {
            Vector3 w = tr.TransformPoint(vs[i]);
            if (Mathf.Abs(w.y - y) > 0.005f) continue;
            float dx = w.x - c.x, dz = w.z - c.z;
            float r = Mathf.Sqrt(dx * dx + dz * dz);
            if (r < rMin) rMin = r;
            if (r > rMax) rMax = r;
            n++;
        }
        if (n == 0) { rMin = 0.075f; rMax = 0.075f; return false; }
        return true;
    }

    [MenuItem("Tools/Art/BSL2/399 Flies Stand On Bottle Wall")]
    static void Run()
    {
        sb.Length = 0;
        L("== 399 flies on bottle wall " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Group_观察台/实验果蝇");
            if (go == null) go = GameObject.Find("Group_观察台/Obs_DecimatedFlies");
            Transform grp = go.transform;
            var comp = grp.GetComponent<AnesthesiaFliesIdleFlight>();
            L("  group=" + grp.name + " comp=" + (comp != null));

            var body = GameObject.Find("Group_观察台/麻醉瓶/Bottle_Body");
            var bodyT = body.transform;
            var bb = body.GetComponent<Renderer>().bounds;
            Vector3 bc = new Vector3(bb.center.x, 0.98f, bb.center.z);
            L("  bottle body bounds c=" + bb.center.ToString("F4") + " ext=" + bb.extents.ToString("F4"));
            for (float yy = 0.95f; yy <= 1.005f; yy += 0.01f)
            {
                float mn, mx; bool ok = RadiusAt(bodyT, bc, yy, out mn, out mx);
                L("  profile y=" + yy.ToString("F3") + " rMin=" + mn.ToString("F4") + " rMax=" + mx.ToString("F4") + (ok ? "" : " (no verts)"));
            }

            var flies = new List<Transform>();
            foreach (Transform c in grp) if (c.name.StartsWith("Obs_DecimatedFly_")) flies.Add(c);
            L("  flies=" + flies.Count);
            if (flies.Count < 4) { L("NOT ENOUGH FLIES"); return; }

            // 4 个瓶壁站位：方位角（绕 Y，0°=+X）、高度、沿壁面的微倾
            float[] angs = { -105f, -35f, 30f, 150f };
            float[] ys = { 0.966f, 0.986f, 0.974f, 0.993f };
            float[] tilts = { -9f, 6f, 8f, -7f };

            var wallPos = new List<Vector3>();
            var wallRot = new List<Quaternion>();
            var wingOrig = new List<Quaternion[]>();
            for (int i = 0; i < 4; i++)
            {
                var f = flies[i];
                float rad = angs[i] * Mathf.Deg2Rad;
                Vector3 nOut = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                float rMin, rMax;
                RadiusAt(bodyT, bc, ys[i], out rMin, out rMax);
                float rInner = rMin; // 玻璃内表面
                float rPos = Mathf.Max(0.02f, rInner - 0.0065f);
                Vector3 pos = new Vector3(bc.x + nOut.x * rPos, ys[i], bc.z + nOut.z * rPos);

                Vector3 fwdL = f.InverseTransformDirection(FwdW(f));
                Vector3 dorL = f.InverseTransformDirection(DorsalW(f));
                Quaternion q = Quaternion.LookRotation(Vector3.up, -nOut)
                             * Quaternion.Inverse(Quaternion.LookRotation(fwdL, dorL));
                q = Quaternion.AngleAxis(tilts[i], nOut) * q;

                f.position = pos;
                f.rotation = q;
                wallPos.Add(pos); wallRot.Add(q);
                var wl = FindDeep(f, "thorax_wing_left");
                var wr = FindDeep(f, "thorax_wing_right");
                wingOrig.Add(new[] { wl.localRotation, wr.localRotation });
                L("  wall " + f.name + " ang=" + angs[i] + " y=" + ys[i].ToString("F3") + " rInner=" + rInner.ToString("F4") + " pos=" + pos.ToString("F4") + " dorsalW(dot -n)=" + Vector3.Dot(f.TransformDirection(dorL), -nOut).ToString("F2"));
            }

            // 重建组件锚点并预览
            comp.EditorBuild();
            var look = new Vector3(bc.x, 0.985f, bc.z + 0.02f);
            var cam = new Vector3(bc.x + 0.58f, 1.14f, bc.z - 0.40f);
            comp.EditorPoseRest();
            Shot("wall_rest", cam, look, 32f);
            comp.EditorPoseOneFlight(0, 0.42f, 0f);
            Shot("wall_flight_a", cam, look, 32f);
            comp.EditorPoseOneFlight(1, 0.42f, 1.6f);
            Shot("wall_flight_b", cam, look, 32f);

            // 恢复：站位 + 原始展翅姿态
            for (int i = 0; i < 4; i++)
            {
                flies[i].position = wallPos[i];
                flies[i].rotation = wallRot[i];
                FindDeep(flies[i], "thorax_wing_left").localRotation = wingOrig[i][0];
                FindDeep(flies[i], "thorax_wing_right").localRotation = wingOrig[i][1];
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[399] done");
    }
}
