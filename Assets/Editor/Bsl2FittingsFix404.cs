using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2FittingsFix404
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_fix404.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fittings_20261230";
    const string GEN = "Assets/Scene/Test/Generated/Fittings";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); }

    static Material CloneMat(Material src, string name, Color col, float smooth, float met = 0f)
    {
        var path = GEN + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = UnityEngine.Object.Instantiate(src); m.name = name; AssetDatabase.CreateAsset(m, path); }
        m.name = name;
        m.SetColor("_BaseColor", col);
        m.SetFloat("_Metallic", met);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    // 从指定 submesh 找连通块并取顶面（法线朝 +Y）包围盒
    static List<Bounds> TopFaces(Mesh m, Transform tr, int sub)
    {
        var trs = m.GetTriangles(sub);
        var vs = m.vertices;
        var ns = m.normals;
        var res = new List<Bounds>();
        var q = new Dictionary<long, int>();
        var uf = new int[vs.Length];
        for (int i = 0; i < vs.Length; i++) uf[i] = i;
        int Find(int x) { while (uf[x] != x) { uf[x] = uf[uf[x]]; x = uf[x]; } return x; }
        void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) uf[b] = a; }
        long Key(Vector3 v) => (((long)Math.Round(v.x * 2000)) * 73856093L) ^ (((long)Math.Round(v.y * 2000)) * 19349663L) ^ (((long)Math.Round(v.z * 2000)) * 83492791L);
        for (int i = 0; i < vs.Length; i++)
        {
            long k = Key(vs[i]);
            if (q.TryGetValue(k, out int f)) Union(i, f); else q[k] = i;
        }
        for (int i = 0; i + 2 < trs.Length; i += 3) { Union(trs[i], trs[i + 1]); Union(trs[i + 1], trs[i + 2]); }
        var map = new Dictionary<int, Bounds>();
        for (int i = 0; i + 2 < trs.Length; i += 3)
        {
            int a = trs[i], b = trs[i + 1], c = trs[i + 2];
            var n = (tr.TransformDirection(ns[a]) + tr.TransformDirection(ns[b]) + tr.TransformDirection(ns[c])).normalized;
            if (n.y < 0.3f) continue;
            int r = Find(a);
            var wp = new[] { tr.TransformPoint(vs[a]), tr.TransformPoint(vs[b]), tr.TransformPoint(vs[c]) };
            if (!map.TryGetValue(r, out var box)) { box = new Bounds(wp[0], Vector3.zero); map[r] = box; }
            foreach (var p in wp) box.Encapsulate(p);
        }
        foreach (var box in map.Values)
            if (box.size.x * box.size.z > 0.00002f) res.Add(box);
        res.Sort((a, b) => b.size.x * b.size.z > a.size.x * a.size.z ? 1 : -1);
        return res;
    }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 42f, int w = 1400, int h = 900)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam404");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov; c.nearClipPlane = 0.02f; c.farClipPlane = 60f;
        c.allowHDR = true; c.allowMSAA = true;
        go.transform.position = cam; go.transform.LookAt(look);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4; c.targetTexture = rt; c.Render();
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("SHOT " + name);
    }

    // 按连通块重建钟：最大圆盘深灰，其余刻度/指针浅白，红秒针保留原色
    static void FixClock()
    {
        var go = GameObject.Find("Lab_BSL2_Model/Visual/Lab/Lab_Fittings/Fit_Clock");
        var root = GameObject.Find("Lab_BSL2_Model/Visual/Lab/Lab_Fittings");
        const string ORIG = "Assets/Scene/Test/Generated/Fittings/M_Lab_Fittings_Orig.asset";
        const string CLOCK = "Assets/Scene/Test/Generated/Fittings/M_Fit_Clock.asset";
        var src = AssetDatabase.LoadAssetAtPath<Mesh>(ORIG);
        if (go == null || src == null) { L("CLOCK FIX SKIP"); return; }
        var tr = root.transform;
        var center = new Vector3(-6.180f, 2.400f, -3.200f);
        var clockTris = new List<int[]>();
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var t = src.GetTriangles(s);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                var c = tr.TransformPoint((src.vertices[t[i]] + src.vertices[t[i + 1]] + src.vertices[t[i + 2]]) / 3f);
                if (Vector3.Distance(c, center) < 0.18f) clockTris.Add(new[] { s, t[i], t[i + 1], t[i + 2] });
            }
        }
        L("CLOCK TRIS=" + clockTris.Count);
        var uf = new int[src.vertexCount];
        for (int i = 0; i < src.vertexCount; i++) uf[i] = i;
        int Find(int x) { while (uf[x] != x) { uf[x] = uf[uf[x]]; x = uf[x]; } return x; }
        void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) uf[b] = a; }
        var q = new Dictionary<long, int>();
        long Key(Vector3 v) => (((long)Math.Round(v.x * 2000)) * 73856093L) ^ (((long)Math.Round(v.y * 2000)) * 19349663L) ^ (((long)Math.Round(v.z * 2000)) * 83492791L);
        for (int i = 0; i < src.vertexCount; i++)
        {
            long k = Key(src.vertices[i]);
            if (q.TryGetValue(k, out int f)) Union(i, f); else q[k] = i;
        }
        foreach (var tt in clockTris) { Union(tt[1], tt[2]); Union(tt[2], tt[3]); }
        var groups = new Dictionary<int, List<int[]>>();
        foreach (var tt in clockTris)
        {
            int r = Find(tt[1]);
            if (!groups.TryGetValue(r, out var list)) { list = new List<int[]>(); groups[r] = list; }
            list.Add(tt);
        }
        L("CLOCK COMPS=" + groups.Count);
        var faceDark = AssetDatabase.LoadAssetAtPath<Material>(GEN + "/M_Clock_FaceDark.mat");
        var markLight = AssetDatabase.LoadAssetAtPath<Material>(GEN + "/M_Clock_MarkLight.mat");
        var r0 = go.GetComponent<MeshRenderer>();
        var red = r0.sharedMaterials != null && r0.sharedMaterials.Length > 2 ? r0.sharedMaterials[2] : null;
        var faceT = new List<int>(); var markT = new List<int>(); var redT = new List<int>();
        // 405 诊断：sub0(572面)=钟体/盘面，sub2(12刻度+2指针=168面)、sub8(红秒针)在盘面前仅0.2mm
        foreach (var tt in clockTris)
        {
            var dst = (tt[0] == 0) ? faceT : (tt[0] == 8 ? redT : markT);
            dst.Add(tt[1]); dst.Add(tt[2]); dst.Add(tt[3]);
        }
        L("  face=" + faceT.Count / 3 + " mark=" + markT.Count / 3 + " red=" + redT.Count / 3);
        var vMap = new int[src.vertexCount];
        for (int i = 0; i < src.vertexCount; i++) vMap[i] = -1;
        var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<Vector4>();
        var nu = new List<Vector2>(); var nu2 = new List<Vector2>();
        int MapV(int vi, float dx)
        {
            if (vMap[vi] >= 0) return vMap[vi];
            int id = nv.Count; vMap[vi] = id;
            var v = src.vertices[vi]; v.x += dx; // 刻度/指针沿 +X（朝房间）前移 2mm，避免被盘面遮挡
            nv.Add(v); nn.Add(src.normals[vi]); nt.Add(src.tangents[vi]);
            nu.Add(src.uv[vi]); nu2.Add(src.uv2[vi]);
            return id;
        }
        var m = new Mesh(); m.name = "M_Fit_Clock"; m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        var all = new[] { faceT, markT, redT };
        var dxs = new[] { 0f, 0.002f, 0.0025f };
        var allTrs = new List<List<int>>();
        for (int i = 0; i < all.Length; i++)
        {
            var trs = new List<int>(all[i].Count);
            for (int k = 0; k + 2 < all[i].Count; k += 3)
            { trs.Add(MapV(all[i][k], dxs[i])); trs.Add(MapV(all[i][k + 1], dxs[i])); trs.Add(MapV(all[i][k + 2], dxs[i])); }
            allTrs.Add(trs);
        }
        m.SetVertices(nv); m.SetNormals(nn); m.SetTangents(nt); m.SetUVs(0, nu); m.SetUVs(1, nu2);
        m.subMeshCount = allTrs.Count;
        for (int i = 0; i < allTrs.Count; i++) m.SetTriangles(allTrs[i], i);
        m.RecalculateBounds();
        var mf = go.GetComponent<MeshFilter>();
        mf.sharedMesh = null;
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(CLOCK);
        if (old != null) AssetDatabase.DeleteAsset(CLOCK);
        AssetDatabase.CreateAsset(m, CLOCK);
        mf.sharedMesh = m;
        r0.sharedMaterials = new[] { faceDark, markLight, red };
        r0.lightmapIndex = -1; // 脱离旧深灰光图，纯实时光保证深灰盘面/浅白刻度对比
        var col = go.GetComponent<MeshCollider>();
        if (col != null) col.sharedMesh = m;
        L("CLOCK REBUILT");
    }

    [MenuItem("Tools/Art/BSL2/404 Fix Microscope And Balance Labels")]
    static void Run()
    {
        sb.Length = 0;
        L("== 404 " + DateTime.Now.ToString("s"));
        try
        {
            FixClock();
            // 1. 显微镜整体提亮（独占材质副本，不碰共享材质）
            var mic = GameObject.Find("Group_观察台/双目显微镜/E36_Microscope");
            if (mic != null)
            {
                var r = mic.GetComponent<MeshRenderer>();
                var mf = mic.GetComponent<MeshFilter>();
                L("MICRO lm=" + r.lightmapIndex + " subs=" + mf.sharedMesh.subMeshCount);
                var specs = new (int slot, string name, Color col, float sm, float met)[] {
                    (1, "M_Mic_HousingDark_Lit", new Color(0.48f,0.50f,0.52f,1f), 0.34f, 0f),
                    (2, "M_Mic_RubberBlack_Lit", new Color(0.28f,0.30f,0.31f,1f), 0.15f, 0f),
                    (3, "M_Mic_Turret_Lit",      new Color(0.22f,0.23f,0.25f,1f), 0.30f, 0.15f),
                    (4, "M_Mic_PrintGrey_Lit",   new Color(0.30f,0.32f,0.35f,1f), 0.40f, 0f),
                };
                foreach (var sp in specs)
                {
                    if (sp.slot >= r.sharedMaterials.Length || r.sharedMaterials[sp.slot] == null) continue;
                    var old = r.sharedMaterials[sp.slot];
                    r.sharedMaterials[sp.slot] = CloneMat(old, sp.name, sp.col, sp.sm, sp.met);
                    L("  slot" + sp.slot + " " + old.name + " -> " + sp.name + " (asset " + AssetDatabase.GetAssetPath(r.sharedMaterials[sp.slot]) + ")");
                }
                EditorUtility.SetDirty(r);
            }
            else L("MISSING microscope");

            // 2. 电子天平 TARE / CAL 按钮改中文「去皮」「校准」
            var bal = GameObject.Find("Group_培养基配制台/电子天平/E30_PrecisionBalance");
            if (bal != null)
            {
                string[] texPaths = { GEN + "/T_Button_Qupi.png", GEN + "/T_Button_Jiaozhun.png" };
                string[] names = { "Fit_Balance_Qupi", "Fit_Balance_Jiaozhun" };
                Vector3[] centers = {
                    new Vector3(-1.6170f, 0.9665f, -0.6562f),
                    new Vector3(-1.5984f, 0.9665f, -0.6562f)
                };
                for (int i = 0; i < 2; i++)
                {
                    var old = bal.transform.parent.Find(names[i]);
                    if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPaths[i]);
                    if (tex == null) { L("MISSING TEX " + texPaths[i]); continue; }
                    var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetTextureScale("_BaseMap", new Vector2(1f, -1f));
                    mat.SetTextureOffset("_BaseMap", new Vector2(0f, 1f));
                    mat.SetColor("_BaseColor", Color.white);
                    mat.SetFloat("_Metallic", 0f);
                    mat.SetFloat("_Smoothness", 0.25f);
                    var matPath = GEN + "/" + names[i] + ".mat";
                    var oldMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (oldMat != null) AssetDatabase.DeleteAsset(matPath);
                    AssetDatabase.CreateAsset(mat, matPath);
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    q.name = names[i];
                    q.transform.SetParent(bal.transform.parent, false);
                    q.transform.position = centers[i];
                    q.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                    q.transform.localScale = new Vector3(0.0155f, 0.0082f, 1f);
                    var qr = q.GetComponent<MeshRenderer>();
                    qr.sharedMaterial = mat; qr.lightmapIndex = -1;
                    qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var qc = q.GetComponent<Collider>();
                    if (qc != null) UnityEngine.Object.DestroyImmediate(qc);
                    L("  LABEL " + names[i] + " c=" + q.transform.position.ToString("F4") + " s=" + q.transform.localScale.ToString("F4"));
                }
            }
            else L("MISSING balance");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("balance_404", new Vector3(-1.593f, 1.28f, -0.98f), new Vector3(-1.593f, 0.96f, -0.60f), 38f);
            Shot("microscope_404", new Vector3(-4.95f, 1.35f, -0.55f), new Vector3(-5.79f, 1.10f, -1.24f), 40f);
            Shot("clock_404", new Vector3(-5.25f, 2.42f, -3.20f), new Vector3(-6.181f, 2.40f, -3.20f), 36f, 1000, 1000);
            Shot("extinguisher_404", new Vector3(-4.75f, 0.95f, -2.15f), new Vector3(-6.05f, 0.78f, -3.00f), 42f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[404] done -> " + LOG);
    }
}
