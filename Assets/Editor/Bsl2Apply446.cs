using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Apply446
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply446.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    const string GEN = "Assets/Scene/Test/Generated/Fittings";
    const int OLD_TEXT_VERT_START = 11885; // 409 第二次运行前的顶点数；>= 此值的均为旧中文孤立/文字顶点
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    [Serializable] class V2 { public float x, y; }
    [Serializable] class Tri { public int a, b, c; }
    [Serializable] class GlyphData { public List<V2> verts; public List<Tri> tris; }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 24f, int w = 1000, int h = 600)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam446");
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

    static Mesh BuildMesh(Mesh src, Transform tr, GlyphData[] glyphs, float h, float y, string name)
    {
        var nv = new List<Vector3>(src.vertices);
        var nn = new List<Vector3>(src.normals);
        var nt = new List<Vector4>(src.tangents);
        var nu = new List<Vector2>(src.uv);
        var nu2 = new List<Vector2>(src.uv2);

        // 1) 找出所有被引用的顶点（跳过旧中文文字三角）
        var used = new bool[nv.Count];
        var subTris = new List<int>[src.subMeshCount];
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var t = src.GetTriangles(s);
            var keep = new List<int>(t.Length);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                bool oldText = s == 5 && (a >= OLD_TEXT_VERT_START || b >= OLD_TEXT_VERT_START || c >= OLD_TEXT_VERT_START);
                if (oldText) continue;
                keep.Add(a); keep.Add(b); keep.Add(c);
                used[a] = used[b] = used[c] = true;
            }
            subTris[s] = keep;
        }
        // 2) 压缩顶点，重映射索引（清掉之前累积的孤立顶点）
        var map = new int[nv.Count];
        var cv = new List<Vector3>(); var cn = new List<Vector3>(); var ct = new List<Vector4>();
        var cu = new List<Vector2>(); var cu2 = new List<Vector2>();
        for (int i = 0; i < nv.Count; i++)
        {
            if (!used[i]) { map[i] = -1; continue; }
            map[i] = cv.Count;
            cv.Add(nv[i]); cn.Add(nn[i]); ct.Add(nt[i]); cu.Add(nu[i]); cu2.Add(nu2[i]);
        }
        for (int s = 0; s < subTris.Length; s++)
            for (int i = 0; i < subTris[s].Count; i++)
                subTris[s][i] = map[subTris[s][i]];

        // 3) 添加放大且居中的中文文字三角
        var btns = new[] { new Vector3(-1.5240f, 0.9680f, -0.6550f), new Vector3(-1.5020f, 0.9680f, -0.6550f) };
        var localUp = tr.InverseTransformDirection(Vector3.up).normalized;
        var uv2Ref = cu2[subTris[5][0]];
        for (int wi = 0; wi < 2; wi++)
        {
            var g = glyphs[wi];
            float w = h * (wi == 0 ? 2.04622f : 2.07627f);
            float x0 = btns[wi].x - w / 2f;
            float z0 = btns[wi].z - h / 2f;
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
                int a = baseIdx + gt.a, b = baseIdx + gt.b, c = baseIdx + gt.c;
                var n = Vector3.Cross(cv[b] - cv[a], cv[c] - cv[a]);
                if (Vector3.Dot(n, localUp) < 0f) { int tmp = b; b = c; c = tmp; }
                subTris[5].Add(a); subTris[5].Add(b); subTris[5].Add(c);
            }
            L("  WORD" + wi + " h=" + h.ToString("F5") + " w=" + w.ToString("F5") + " center=(" + btns[wi].x.ToString("F5") + "," + y.ToString("F5") + "," + btns[wi].z.ToString("F5") + ")");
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

    static Mesh m;

    [MenuItem("Tools/Art/BSL2/446 Balance Text Bigger Centered")]
    static void Run()
    {
        sb.Length = 0;
        L("== 446 " + DateTime.Now.ToString("s"));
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
            L("SRC " + src.name + " verts=" + src.vertexCount);
            Selection.activeObject = null;
            var camClose = new Vector3(-1.513f, 1.035f, -0.675f);
            var lookClose = new Vector3(-1.513f, 0.967f, -0.655f);
            var camWide = new Vector3(-1.560f, 1.12f, -0.80f);
            var lookWide = new Vector3(-1.560f, 0.963f, -0.655f);

            // A/B 三档字号
            float[] scales = { 1.5f, 1.8f, 2.0f };
            string[] tags = { "150", "180", "200" };
            for (int i = 0; i < scales.Length; i++)
            {
                var tmp = BuildMesh(src, tr, glyphs, 0.0024f * scales[i], 0.9682f, "M_E30_PrecisionBalance_ZH_" + tags[i]);
                mf.sharedMesh = tmp;
                Shot("balance_446_" + tags[i] + "_close", camClose, lookClose, 24f, 1000, 600);
                if (i == 1) Shot("balance_446_" + tags[i] + "_wide", camWide, lookWide, 24f, 1000, 600);
                UnityEngine.Object.DestroyImmediate(tmp);
            }

            // 定版 1.8x，写入持久网格资产
            m = BuildMesh(src, tr, glyphs, 0.0024f * 1.8f, 0.9682f, "M_E30_PrecisionBalance_ZH");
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
            Shot("balance_446_final_close", camClose, lookClose, 24f, 1000, 600);
            Shot("balance_446_final_wide", camWide, lookWide, 24f, 1000, 600);
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[446] done -> " + LOG);
    }
}
