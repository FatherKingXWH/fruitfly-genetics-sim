using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Apply409
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply409.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    const string GEN = "Assets/Scene/Test/Generated/Fittings";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    [Serializable] class V2 { public float x, y; }
    [Serializable] class Tri { public int a, b, c; }
    [Serializable] class GlyphData { public List<V2> verts; public List<Tri> tris; }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 34f, int w = 1000, int h = 700)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam409");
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

    static Material CloneMat(Material src, string name, Color col, float smooth, float met = 0f)
    {
        var path = GEN + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = UnityEngine.Object.Instantiate(src); AssetDatabase.CreateAsset(m, path); }
        m.name = name;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", met);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void FixMicroscope()
    {
        var go = GameObject.Find("Group_观察台/双目显微镜/E36_Microscope");
        if (go == null) { L("MISSING microscope"); return; }
        var r = go.GetComponent<MeshRenderer>();
        L("MICRO lm=" + r.lightmapIndex + " subs=" + r.sharedMaterials.Length);
        var specs = new (int slot, string name, Color col, float sm, float met)[] {
            (1, "M_Mic_HousingDark_Lit", new Color(0.52f,0.54f,0.56f,1f), 0.30f, 0f),
            (2, "M_Mic_RubberBlack_Lit", new Color(0.30f,0.32f,0.33f,1f), 0.18f, 0f),
            (3, "M_Mic_Turret_Lit",      new Color(0.30f,0.32f,0.34f,1f), 0.28f, 0.10f),
            (4, "M_Mic_PrintGrey_Lit",   new Color(0.28f,0.30f,0.33f,1f), 0.35f, 0f),
        };
        foreach (var sp in specs)
        {
            if (sp.slot >= r.sharedMaterials.Length || r.sharedMaterials[sp.slot] == null) continue;
            var mats = r.sharedMaterials;
            var old = mats[sp.slot];
            mats[sp.slot] = CloneMat(old, sp.name, sp.col, sp.sm, sp.met);
            r.sharedMaterials = mats;
            L("  slot" + sp.slot + " " + old.name + " -> " + r.sharedMaterials[sp.slot].name + " path=" + AssetDatabase.GetAssetPath(r.sharedMaterials[sp.slot]));
        }
        EditorUtility.SetDirty(r);
    }

    static void FixBalanceText()
    {
        var bal = GameObject.Find("Group_培养基配制台/电子天平/E30_PrecisionBalance");
        if (bal == null) { L("MISSING balance"); return; }
        // 删除上一轮贴片
        foreach (var n in new[] { "Fit_Balance_Qupi", "Fit_Balance_Jiaozhun" })
        {
            var old = GameObject.Find("Group_培养基配制台/电子天平/" + n);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
        }
        var mf = bal.GetComponent<MeshFilter>();
        var r = bal.GetComponent<MeshRenderer>();
        var src = mf.sharedMesh;
        var tr = bal.transform;
        L("BAL mesh=" + src.name + " verts=" + src.vertexCount + " subs=" + src.subMeshCount + " lm=" + r.lightmapIndex);
        int textSub = 5;
        var t = src.GetTriangles(textSub);
        var btns = new[] { new Vector3(-1.5240f, 0.9685f, -0.6550f), new Vector3(-1.5020f, 0.9685f, -0.6550f) };
        var keep = new List<int>();
        var words = new List<List<int>> { new List<int>(), new List<int>() };
        var wordBox = new Bounds[2];
        var wh = new bool[2];
        for (int i = 0; i + 2 < t.Length; i += 3)
        {
            int a = t[i], b = t[i + 1], c = t[i + 2];
            var cen = (tr.TransformPoint(src.vertices[a]) + tr.TransformPoint(src.vertices[b]) + tr.TransformPoint(src.vertices[c])) / 3f;
            int wi = -1;
            // 以 x=-1.513 为中线分左右两词，避免两按钮间距仅 22mm 时距离半径互相污染
            if (cen.x > -1.535f && cen.x < -1.490f && Mathf.Abs(cen.z + 0.6550f) < 0.012f && cen.y > 0.962f)
                wi = cen.x < -1.513f ? 0 : 1;
            if (wi < 0) { keep.Add(a); keep.Add(b); keep.Add(c); continue; }
            words[wi].Add(a); words[wi].Add(b); words[wi].Add(c);
            foreach (var vi in new[] { a, b, c })
            {
                var p = tr.TransformPoint(src.vertices[vi]);
                if (!wh[wi]) { wordBox[wi] = new Bounds(p, Vector3.zero); wh[wi] = true; }
                else wordBox[wi].Encapsulate(p);
            }
        }
        for (int wi = 0; wi < 2; wi++)
            L("  WORD" + wi + " tris=" + words[wi].Count / 3 + " box=" + (wh[wi] ? wordBox[wi].center.ToString("F5") + " s=" + wordBox[wi].size.ToString("F5") : "none"));

        // 从 Blender simhei 生成的中文字形三角网（归一化高度=1，X:0..aspect, Y:0..1）
        var glyphs = new GlyphData[2];
        glyphs[0] = JsonUtility.FromJson<GlyphData>(File.ReadAllText(GEN + "/zh_qupi.json", Encoding.UTF8));
        glyphs[1] = JsonUtility.FromJson<GlyphData>(File.ReadAllText(GEN + "/zh_jiaozhun.json", Encoding.UTF8));
        L("  GLYPH verts=" + glyphs[0].verts.Count + "/" + glyphs[1].verts.Count + " tris=" + glyphs[0].tris.Count + "/" + glyphs[1].tris.Count);

        // 复制原网格全部顶点属性
        var nv = new List<Vector3>(src.vertices);
        var nn = new List<Vector3>(src.normals);
        var nt = new List<Vector4>(src.tangents);
        var nu = new List<Vector2>(src.uv);
        var nu2 = new List<Vector2>(src.uv2);
        var localUp = tr.InverseTransformDirection(Vector3.up).normalized;
        var added = new List<int>();

        for (int wi = 0; wi < 2; wi++)
        {
            if (!wh[wi]) continue;
            var g = glyphs[wi];
            var b = wordBox[wi];
            // 中文字高 = 原字母高度（world Z 方向），宽度按 aspect 等比缩放，居中于原词中心
            float h = 0.0024f; // 稍放大以便清晰可读（原字母高 0.00216m）
            float w = h * (wi == 0 ? 2.04622f : 2.07627f);
            float x0 = btns[wi].x - w / 2f;
            float z0 = btns[wi].z - h / 2f;
            float y = 0.9680f; // 按钮顶面 0.96775 + 0.25mm，避免被按钮几何遮挡
            int baseIdx = nv.Count;
            foreach (var v in g.verts)
            {
                // 文字平面：glyph X -> world X，glyph Y -> world Z（向下为 -Z 或 +Z 由原词方向定）
                // Blender 输出已按高度归一化（v.x ∈ [0, aspect]，v.y ∈ [0,1]），所以两轴都乘 h
                var wp = new Vector3(x0 + v.x * h, y, z0 + v.y * h);
                nv.Add(tr.InverseTransformPoint(wp));
                nn.Add(localUp);
                nt.Add(new Vector4(1, 0, 0, 1));
                nu.Add(new Vector2(v.x, v.y));
                // uv2 取原字中心附近顶点的 uv2，保证光图采样一致
                nu2.Add(src.uv2[words[wi][0]]);
            }
            foreach (var gt in g.tris)
            {
                int a = baseIdx + gt.a, bb = baseIdx + gt.b, c = baseIdx + gt.c;
                var n = Vector3.Cross(nv[bb] - nv[a], nv[c] - nv[a]);
                if (Vector3.Dot(n, localUp) < 0f) { int tmp = bb; bb = c; c = tmp; }
                added.Add(a); added.Add(bb); added.Add(c);
            }
            L("  PLACED WORD" + wi + " w=" + w.ToString("F5") + " h=" + h.ToString("F5") + " c=(" + b.center.x.ToString("F5") + "," + y.ToString("F5") + "," + b.center.z.ToString("F5") + ")");
        }
        var finalTris = new List<int>(keep);
        finalTris.AddRange(added);

        var m = new Mesh();
        m.name = "M_E30_PrecisionBalance_ZH";
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(nv); m.SetNormals(nn); m.SetTangents(nt); m.SetUVs(0, nu); m.SetUVs(1, nu2);
        m.subMeshCount = src.subMeshCount;
        for (int s = 0; s < src.subMeshCount; s++)
        {
            if (s == textSub) m.SetTriangles(finalTris, s);
            else m.SetTriangles(src.GetTriangles(s), s);
        }
        m.RecalculateBounds();
        var path = GEN + "/M_E30_PrecisionBalance_ZH.asset";
        var oldAsset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (oldAsset != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        mf.sharedMesh = m;
        var col = bal.GetComponent<MeshCollider>();
        if (col != null) col.sharedMesh = m;
        L("  BAL REBUILT verts=" + m.vertexCount + " sub5 tris=" + finalTris.Count / 3 + " (orig " + t.Length / 3 + ")");
    }

    [MenuItem("Tools/Art/BSL2/409 Balance Text Mesh And Microscope")]
    static void Run()
    {
        sb.Length = 0;
        L("== 409 " + DateTime.Now.ToString("s"));
        try
        {
            FixBalanceText();
            FixMicroscope();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("balance_text_409", new Vector3(-1.560f, 1.12f, -0.80f), new Vector3(-1.560f, 0.963f, -0.655f), 24f, 1000, 600);
            Shot("microscope_409", new Vector3(-5.00f, 1.27f, -0.65f), new Vector3(-5.76f, 1.10f, -1.24f), 34f, 1000, 800);
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[409] done -> " + LOG);
    }
}
