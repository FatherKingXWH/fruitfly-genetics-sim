using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Client397
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client397.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fly_20261229";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 32f)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam397");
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

    [MenuItem("Tools/Art/BSL2/397 Animate Bottle Flies")]
    static void Run()
    {
        sb.Length = 0;
        L("== 397 animate bottle flies " + DateTime.Now.ToString("s"));
        try
        {
            Transform grp = null;
            var go = GameObject.Find("Group_观察台/实验果蝇");
            if (go == null) go = GameObject.Find("Group_观察台/Obs_DecimatedFlies");
            if (go != null) grp = go.transform;
            if (grp == null)
            {
                foreach (var t in UnityEngine.Object.FindObjectsOfType<Transform>())
                    if (t.name.StartsWith("Obs_DecimatedFly_")) { grp = t.parent; break; }
            }
            if (grp == null) { L("NO FLY GROUP"); return; }
            L("  group=" + grp.name + " children=" + grp.childCount);

            // 记录原始状态
            var flies = new List<Transform>();
            foreach (Transform c in grp)
                if (c.name.StartsWith("Obs_DecimatedFly_")) flies.Add(c);
            var orig = new List<Quaternion[]>();
            var origPos = new List<Vector3>();
            var origRot = new List<Quaternion>();
            var wingsL = new List<Transform>(); var wingsR = new List<Transform>();
            foreach (var f in flies)
            {
                origPos.Add(f.position); origRot.Add(f.rotation);
                var wl = FindDeep(f, "thorax_wing_left");
                var wr = FindDeep(f, "thorax_wing_right");
                wingsL.Add(wl); wingsR.Add(wr);
                orig.Add(new[] { wl.localRotation, wr.localRotation });
            }
            L("  flies=" + flies.Count);

            // 瓶内空间参数
            var body = GameObject.Find("Group_观察台/麻醉瓶/Bottle_Body");
            var med = GameObject.Find("Group_观察台/麻醉瓶/Bottle_Medium");
            var plug = GameObject.Find("Group_观察台/麻醉瓶/Obs_CottonPlug");
            Vector3 bc = new Vector3(-5.95f, 0.98f, -0.80f);
            float floorY = 0.955f, ceilY = 0.998f, radius = 0.042f;
            if (body != null && med != null && plug != null)
            {
                var mb = med.GetComponent<Renderer>().bounds;
                var pb = plug.GetComponent<Renderer>().bounds;
                var bb = body.GetComponent<Renderer>().bounds;
                bc = new Vector3(bb.center.x, 0.98f, bb.center.z);
                floorY = mb.max.y + 0.018f;
                ceilY = pb.min.y - 0.020f;
                radius = Mathf.Min(mb.extents.x, mb.extents.z) * 0.60f;
            }
            L("  bottle center=" + bc.ToString("F4") + " floorY=" + floorY.ToString("F4") + " ceilY=" + ceilY.ToString("F4") + " radius=" + radius.ToString("F4"));

            var comp = grp.GetComponent<AnesthesiaFliesIdleFlight>();
            if (comp == null) comp = grp.gameObject.AddComponent<AnesthesiaFliesIdleFlight>();
            comp.bottleCenter = bc;
            comp.floorY = floorY;
            comp.ceilY = ceilY;
            comp.maxRadius = radius;
            comp.foldDeg = 82f;
            EditorUtility.SetDirty(comp);

            // 预览（近景）
            var look = new Vector3(bc.x, 0.985f, bc.z + 0.02f);
            var cam = new Vector3(bc.x + 0.58f, 1.14f, bc.z - 0.40f);
            comp.EditorBuild();
            comp.EditorPoseRest();
            Shot("fly_rest_folded", cam, look, 32f);
            comp.EditorPoseOneFlight(0, 0.42f, 0.0f);
            Shot("fly_flight_a", cam, look, 32f);
            comp.EditorPoseOneFlight(0, 0.42f, 1.6f);
            Shot("fly_flight_b", cam, look, 32f);
            comp.EditorPoseOneFlight(2, 0.30f, 0.5f);
            Shot("fly_flight_c", cam, look, 32f);

            // 恢复原始（展翅）姿态再保存，运行时由组件在 Awake 收翅
            for (int i = 0; i < flies.Count; i++)
            {
                flies[i].position = origPos[i];
                flies[i].rotation = origRot[i];
                wingsL[i].localRotation = orig[i][0];
                wingsR[i].localRotation = orig[i][1];
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[397] done");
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
}
