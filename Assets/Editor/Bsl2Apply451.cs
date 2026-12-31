using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Apply451
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply451.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    const string GEN = "Assets/Scene/Test/Generated/Fittings";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    [Serializable] class V2 { public float x, y; }
    [Serializable] class Tri { public int a, b, c; }
    [Serializable] class GlyphData { public List<V2> verts; public List<Tri> tris; }

    // 按钮顶面拟合平面（450 实测）：y = A*z + B，法线 (0, 0.923, -0.385)
    const float A = 0.41668f;
    const float B = 1.23833f;
    const float LIFT = 0.00005f; // 沿法线抬 0.05mm，防 z-fighting，视觉完全贴合

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 24f, int w = 1000, int h = 600)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam451");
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
        c.targetTexture = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("SHOT " + name);
    }

    static bool InTextRegion(Vector3 p)
    {
        return p.y > 0.960f && p.y < 0.9690f && p.x > -1.540f && p.x < -1.480f && p.z > -0.670f && p.z < -0.640f;
    }

    static Mesh BuildMesh(Mesh src, Transform tr, GlyphData[] glyphs, Vector2[] centers, float h, string name)
    {
        var verts = src.vertices;
        var nn0 = src.normals; var nt0 = src.tangents; var nu0 = src.uv; var nu20 = src.uv2;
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
                if (s == 5 && InTextRegion(tr.TransformPoint(verts[a]))
                            && InTextRegion(tr.TransformPoint(verts[b]))
                            && InTextRegion(tr.TransformPoint(verts[c]))) oldText = true;
                if (oldText) { removed++; continue; }
                keep.Add(a); keep.Add(b); keep.Add(c);
                used[a] = used[b] = used[c] = true;
            }
            subTris[s] = keep;
        }
        L("  REMOVED old text tris=" + removed);

        var map = new int[verts.Length];
        var cv = new List<Vector3>(); var cn = new List<Vector3>(); var ct = new List<Vector4>();
        var cu = new List<Vector2>(); var cu2 = new List<Vector2>();
        for (int i = 0; i < verts.Length; i++)
        {
            if (!used[i]) { map[i] = -1; continue; }
            map[i] = cv.Count;
            cv.Add(verts[i]); cn.Add(nn0[i]); ct.Add(nt0[i]); cu.Add(nu0[i]); cu2.Add(nu20[i]);
        }
        for (int s = 0; s < subTris.Length; s++)
            for (int i = 0; i < subTris[s].Count; i++)
                subTris[s][i] = map[subTris[s][i]];

        var surfNormal = new Vector3(0f, 1f, -A).normalized;
        var localUp = tr.InverseTransformDirection(surfNormal).normalized;
        var uv2Ref = cu2[subTris[5][0]];
        for (int wi = 0; wi < 2; wi++)
        {
            var g = glyphs[wi];
            float w = h * (wi == 0 ? 2.04622f : 2.07627f);
            float x0 = centers[wi].x - w / 2f;
            float z0 = centers[wi].y - h / 2f;
            int baseIdx = cv.Count;
            foreach (var v in g.verts)
            {
                float x = x0 + v.x * h;
                float z = z0 + v.y * h;
                float y = A * z + B + LIFT * surfNormal.y;
                z += LIFT * surfNormal.z;
                var wp = new Vector3(x, y, z);
                cv.Add(tr.InverseTransformPoint(wp));
                cn.Add(localUp);
                ct.Add(new Vector4(1, 0, 0, 1));
                cu.Add(new Vector2(v.x, v.y));
                cu2.Add(uv2Ref);
            }
            foreach (var gt in g.tris)
            {
                int a = baseIdx + gt.a, b = baseIdx + gt.b, c = baseIdx + gt.c;
                var n = Vector3.Cross(cv[b] - cv[a], cv[c] - cv[a]);
                if (Vector3.Dot(n, localUp) < 0f) { int tmp = b; b = c; c = tmp; }
                subTris[5].Add(a); subTris[5].Add(b); subTris[5].Add(c);
            }
            L("  WORD" + wi + " center=(" + centers[wi].x.ToString("F5") + "," + (A * centers[wi].y + B).ToString("F5") + "," + centers[wi].y.ToString("F5") + ") w=" + w.ToString("F5") + " h=" + h.ToString("F5"));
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

    [MenuItem("Tools/Art/BSL2/451 Balance Text Flush On Sloped Button")]
    static void Run()
    {
        sb.Length = 0;
        L("== 451 " + DateTime.Now.ToString("s"));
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
            // 按钮顶面 x≈-1.53474..-1.51533 / -1.51016..-1.49074，z≈-0.66123..-0.64942
            var centers = new[] { new Vector2(-1.5250f, -0.65532f), new Vector2(-1.5005f, -0.65532f) };
            var m = BuildMesh(src, tr, glyphs, centers, 0.00432f, "M_E30_PrecisionBalance_ZH");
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
            Shot("balance_451_slope_close", new Vector3(-1.513f, 1.035f, -0.675f), new Vector3(-1.513f, 0.965f, -0.655f), 24f, 1000, 600);
            Shot("balance_451_slope_user", new Vector3(-1.513f, 1.060f, -0.745f), new Vector3(-1.513f, 0.965f, -0.655f), 30f, 1000, 600);
            Shot("balance_451_slope_wide", new Vector3(-1.560f, 1.12f, -0.80f), new Vector3(-1.560f, 0.963f, -0.655f), 24f, 1000, 600);
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[451] done -> " + LOG);
    }
}
