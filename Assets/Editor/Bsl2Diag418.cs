using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class Bsl2Diag418
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag418.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look)
    {
        var go = new GameObject("_ShotCam418");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = 55f; c.nearClipPlane = 0.02f; c.farClipPlane = 60f;
        c.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        go.transform.position = cam; go.transform.LookAt(look);
        var rt = new RenderTexture(1200, 800, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        c.targetTexture = rt; c.Render();
        var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); tex.Apply();
        RenderTexture.active = null; c.targetTexture = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
        L("SHOT " + name);
    }

    static void Components(Mesh m, Transform tr, int sub, string label)
    {
        var vs = m.vertices;
        var tris = m.GetTriangles(sub);
        var key = new Dictionary<long, int>();
        var pos = new List<Vector3>[tris.Length / 3];
        var parent = new int[tris.Length / 3];
        var qkey = new List<long>[tris.Length / 3];
        long Q(Vector3 p) { return ((long)Mathf.RoundToInt(p.x * 2000)) * 100000000L + ((long)Mathf.RoundToInt(p.y * 2000)) * 10000L + Mathf.RoundToInt(p.z * 2000); }
        for (int i = 0; i < parent.Length; i++) parent[i] = i;
        int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
        void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }
        for (int i = 0; i < parent.Length; i++)
        {
            var t = new[] { tris[i * 3], tris[i * 3 + 1], tris[i * 3 + 2] };
            var ks = new long[3];
            for (int k = 0; k < 3; k++) { ks[k] = Q(tr.TransformPoint(vs[t[k]])); if (!key.ContainsKey(ks[k])) key[ks[k]] = key.Count; }
            qkey[i] = new List<long> { key[ks[0]], key[ks[1]], key[ks[2]] };
        }
        var owner = new Dictionary<long, int>();
        for (int i = 0; i < parent.Length; i++)
            foreach (var k in qkey[i])
            {
                if (owner.TryGetValue(k, out var o)) Union(i, o); else owner[k] = i;
            }
        // 12mm 邻近合并
        var buckets = new Dictionary<Vector3, int>();
        int B(Vector3 p) { return Mathf.RoundToInt(p.x / 0.012f) * 100000 + Mathf.RoundToInt(p.y / 0.012f) * 100 + Mathf.RoundToInt(p.z / 0.012f); }
        foreach (var kv in key)
        {
            int x = (int)(kv.Key / 100000000L), y = (int)((kv.Key % 100000000L) / 10000L), z = (int)(kv.Key % 10000L);
            var p = new Vector3(x / 2000f, y / 2000f, z / 2000f);
            for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) for (int dz = -1; dz <= 1; dz++)
                if (buckets.TryGetValue(new Vector3(p.x + dx * 0.012f, p.y + dy * 0.012f, p.z + dz * 0.012f), out var o)) Union(kv.Value, o);
            buckets[p] = kv.Value;
        }
        var groups = new Dictionary<int, List<int>>();
        for (int i = 0; i < parent.Length; i++)
        {
            int r = Find(i);
            if (!groups.ContainsKey(r)) groups[r] = new List<int>();
            groups[r].Add(i);
        }
        L("== COMPONENTS " + label + " groups=" + groups.Count);
        foreach (var g in groups.Values)
        {
            if (g.Count < 4) continue;
            var b = new Bounds(); bool first = true;
            foreach (int i in g) for (int k = 0; k < 3; k++)
            {
                var p = tr.TransformPoint(vs[tris[i * 3 + k]]);
                if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
            }
            L("  tris=" + g.Count + " c=" + b.center.ToString("F3") + " sz=" + b.size.ToString("F3"));
        }
    }

    [MenuItem("Tools/Art/BSL2/418 Corridor Door Components")]
    static void Run()
    {
        sb.Length = 0;
        L("== 418 " + DateTime.Now.ToString("s"));
        try
        {
            var cf = GameObject.Find("Lab_BSL2_Model/Visual/Corridor/Corridor_Fittings");
            var m = cf.GetComponent<MeshFilter>().sharedMesh;
            Components(m, cf.transform, 9, "Corridor_Fittings SUB9 door_leaf__R_Fit");
            Components(m, cf.transform, 12, "Corridor_Fittings SUB12 exit_green");
            Shot("door_418_end_negX", new Vector3(-3.2f, 1.55f, 5.2f), new Vector3(-6.836f, 1.25f, 5.2f));
            Shot("door_418_end_posX", new Vector3(3.2f, 1.55f, 5.2f), new Vector3(6.836f, 1.25f, 5.2f));
            Shot("door_418_corridor", new Vector3(0f, 1.55f, 5.2f), new Vector3(-6.836f, 1.25f, 5.2f));
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[418] done -> " + LOG);
    }
}
