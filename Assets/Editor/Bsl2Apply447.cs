using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Apply447
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply447.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    const string GEN = "Assets/Scene/Test/Generated/Fittings";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    [Serializable] class V2 { public float x, y; }
    [Serializable] class Tri { public int a, b, c; }
    [Serializable] class GlyphData { public List<V2> verts; public List<Tri> tris; }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 24f, int w = 1000, int h = 600)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam447");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov; c.nearClipPlane = 0.01f; c.farClipPlane = 60f;
        c.allowHDR = true; c.allowMSAA = true;
        go.transform.position = cam; go.transform.LookAt(look);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        c.targetTexture = rt; c.Render();
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("SHOT " + name);
    }

    static Mesh BuildMesh(Mesh src, Transform tr, GlyphData[] glyphs, Vector3[] centers, float h, float y, string name)
    {
        var verts = src.vertices;
        var used = new bool[verts.Length];
        var subTris = new List<int>[src.subMeshCount];
        int removed = 0;
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var t = src.GetTriangles(s);
            var keep = new List<int>(t.Length);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                bool oldText = false;
                if (s == 5)
                {
                    var pa = tr.TransformPoint(verts[a]);
                    var pb = tr.TransformPoint(verts[b]);
                    var pc = tr.TransformPoint(verts[c]);
                    // 文字三角全部位于按钮顶面上方 y≈0.9682，按钮顶面为 0.96775
                    oldText = InTextPlane(pa) && InTextPlane(pb) && InTextPlane(pc);
                }
                if (oldText) { removed++; continue; }
                keep.Add(a); keep.Add(b); keep.Add(c);
                used[a] = used[b] = used[c] = true;
            }
            subTris[s] = keep;
        }
        L("  REMOVED old text tris=" + removed);

        var map = new int[verts.Length];
        var cv = new List<Vector3>(); var cn = new List<Vector3>(src.normals); var ct = new List<Vector4>(src.tangents);
        var cu = new List<Vector2>(src.uv); var cu2 = new List<Vector2>(src.uv2);
        var nn = src.normals; var nt = src.tangents; var nu = src.uv; var nu2 = src.uv2;
        cn.Clear(); ct.Clear(); cu.Clear(); cu2.Clear();
        for (int i = 0; i < verts.Length; i++)
        {
            if (!used[i]) { map[i] = -1; continue; }
            map[i] = cv.Count;
            cv.Add(verts[i]); cn.Add(nn[i]); ct.Add(nt[i]); cu.Add(nu[i]); cu2.Add(nu2[i]);
        }
        for (int s = 0; s < subTris.Length; s++)
            for (int i = 0; i < subTris[s].Count; i++)
                subTris[s][i] = map[subTris[s][i]];

        var localUp = tr.InverseTransformDirection(Vector3.up).normalized;
        var uv2Ref = cu2[subTris[5][0]];
        for (int wi = 0; wi < 2; wi++)
        {
            var g = glyphs[wi];
            var c = centers[wi];
            float w = h * (wi == 0 ? 2.04622f : 2.07627f);
            float x0 = c.x - w / 2f;
            float z0 = c.z - h / 2f;
            int baseIdx = cv.Count;
            foreach (var v in g.verts)
            {
                var wp = new Vector3(x0 + v.x * h, y, z0 + v.y * h);
                cv.Add(tr.InverseTransformPoint(wp));
                cn.Add(localUp);
                ct.Add(new Vector4(1, 0, 0, 1));
                cu.Add(new Vector2(v.x, v.y));
                cu2.Add(uv2Ref);
            }
            foreach (var gt in g.tris)
            {
                int a = baseIdx + gt.a, b = baseIdx + gt.b, cc = baseIdx + gt.c;
                var n = Vector3.Cross(cv[b] - cv[a], cv[cc] - cv[a]);
                if (Vector3.Dot(n, localUp) < 0f) { int tmp = b; b = cc; cc = tmp; }
                subTris[5].Add(a); subTris[5].Add(b); subTris[5].Add(cc);
            }
            L("  WORD" + wi + " center=(" + c.x.ToString("F5") + "," + y.ToString("F5") + "," + c.z.ToString("F5") + ") w=" + w.ToString("F5") + " h=" + h.ToString("F5"));
        }

        var mesh = new Mesh();
        mesh.name = name;
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(cv); mesh.SetNormals(cn); mesh.SetTangents(ct); mesh.SetUVs(0, cu); mesh.SetUVs(1, cu2);
        mesh.subMeshCount = src.subMeshCount;
        for (int s = 0; s < src.subMeshCount; s++) mesh.SetTriangles(subTris[s], s);
        mesh.RecalculateBounds();
        return mesh;
    }

    static bool InTextPlane(Vector3 p)
    {
        return p.y > 0.96795f && p.y < 0.96860f && p.x > -1.540f && p.x < -1.480f && p.z > -0.670f && p.z < -0.640f;
    }

    [MenuItem("Tools/Art/BSL2/447 Balance Text Exact Center")]
    static void Run()
    {
        sb.Length = 0;
        L("== 447 " + DateTime.Now.ToString("s"));
        try
        {
            var bal = GameObject.Find("Group_培养基配制台/电子天平/E30_PrecisionBalance");
            var mf = bal.GetComponent<MeshFilter>();
            var src = mf.sharedMesh;
            var tr = bal.transform;
            var glyphs = new[] {
                JsonUtility.FromJson<GlyphData>(File.ReadAllText(GEN + "/zh_qupi.json", Encoding.UTF8)),
                JsonUtility.FromJson<GlyphData>(File.ReadAllText(GEN + "/zh_jiaozhun.json", Encoding.UTF8))
            };
            Selection.activeObject = null;
            var centers = new[] { new Vector3(-1.5245f, 0f, -0.6558f), new Vector3(-1.5015f, 0f, -0.6558f) };
            var m = BuildMesh(src, tr, glyphs, centers, 0.00432f, 0.9682f, "M_E30_PrecisionBalance_ZH");
            var path = GEN + "/M_E30_PrecisionBalance_ZH.asset";
            var oldAsset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (oldAsset != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            mf.sharedMesh = m;
            var col = bal.GetComponent<MeshCollider>();
            if (col != null) col.sharedMesh = m;
            L("FINAL verts=" + m.vertexCount + " sub5 tris=" + m.GetTriangles(5).Length / 3);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("balance_447_final_close", new Vector3(-1.513f, 1.035f, -0.675f), new Vector3(-1.513f, 0.967f, -0.655f), 24f, 1000, 600);
            Shot("balance_447_final_wide", new Vector3(-1.560f, 1.12f, -0.80f), new Vector3(-1.560f, 0.963f, -0.655f), 24f, 1000, 600);
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[447] done -> " + LOG);
    }
}
