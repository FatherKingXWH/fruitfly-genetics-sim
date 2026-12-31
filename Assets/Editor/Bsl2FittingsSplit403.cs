using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class Bsl2FittingsSplit403
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_fittings_split403.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fittings_20261230";
    const string GEN = "Assets/Scene/Test/Generated/Fittings";
    const string FBX = "Assets/Scene/Test/Models/BSL2_Lab_100m2.fbx";
    // 钟面/刻度分色阈值（世界 x）：小于此值为凸出的刻度与指针
    const float CLOCK_MARK_X = -6.193f;
    const string MESH_CACHE = "Assets/Scene/Test/Generated/Fittings/M_Lab_Fittings_Orig.asset";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); }

    static Material[] LoadBakedMats()
    {
        Directory.CreateDirectory(GEN);
        var res = new Material[16];
        bool all = true;
        for (int i = 0; i < 16; i++)
        {
            res[i] = AssetDatabase.LoadAssetAtPath<Material>(GEN + "/M_FitSrc_" + i.ToString("D2") + ".mat");
            if (res[i] == null) all = false;
        }
        if (all) { L("MAT CACHE HIT"); return res; }
        var src = LoadOrigMats("Lab_Fittings");
        if (src == null || src.Length < 16) { L("MISSING MATS from FBX " + (src == null ? 0 : src.Length)); return null; }
        for (int i = 0; i < 16; i++)
        {
            var m = UnityEngine.Object.Instantiate(src[i]);
            m.name = "M_FitSrc_" + i.ToString("D2") + "_" + (src[i] != null ? src[i].name : "null");
            var path = GEN + "/M_FitSrc_" + i.ToString("D2") + ".mat";
            var old = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (old != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            res[i] = m;
            L("  MAT" + i.ToString("D2") + " <- " + (src[i] != null ? src[i].name : "null"));
        }
        AssetDatabase.SaveAssets();
        return res;
    }

    static Mesh LoadOrigMesh(string name, int verts)
    {
        var cached = AssetDatabase.LoadAssetAtPath<Mesh>(MESH_CACHE);
        if (cached != null && cached.vertexCount == verts) return cached;
        Mesh found = null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(FBX))
            if (o is Mesh m && m.name == name && m.vertexCount == verts) { found = m; break; }
        if (found != null)
        {
            Directory.CreateDirectory(GEN);
            var copy = UnityEngine.Object.Instantiate(found);
            copy.name = Path.GetFileNameWithoutExtension(MESH_CACHE);
            AssetDatabase.CreateAsset(copy, MESH_CACHE);
            AssetDatabase.SaveAssets();
            return copy;
        }
        return null;
    }
    static Material[] LoadOrigMats(string name)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
        if (root == null) return null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name)
            {
                var r = t.GetComponent<MeshRenderer>();
                if (r != null && r.sharedMaterials != null && r.sharedMaterials.Length > 0) return r.sharedMaterials;
            }
        return null;
    }
    class UF
    {
        public int[] p;
        public UF(int n) { p = new int[n]; for (int i = 0; i < n; i++) p[i] = i; }
        public int Find(int x) { while (p[x] != x) { p[x] = p[p[x]]; x = p[x]; } return x; }
        public void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) p[b] = a; }
    }
    static List<List<int>> Components(Mesh mesh, float quant)
    {
        int n = mesh.vertexCount;
        var vs = mesh.vertices;
        var uf = new UF(n);
        var posMap = new Dictionary<long, int>();
        long Key(Vector3 v)
        {
            long x = (long)Math.Round(v.x / quant), y = (long)Math.Round(v.y / quant), z = (long)Math.Round(v.z / quant);
            return (x * 73856093L) ^ (y * 19349663L) ^ (z * 83492791L);
        }
        for (int i = 0; i < n; i++)
        {
            long k = Key(vs[i]);
            if (posMap.TryGetValue(k, out int first)) uf.Union(i, first);
            else posMap[k] = i;
        }
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var tr = mesh.GetTriangles(s);
            for (int i = 0; i + 2 < tr.Length; i += 3) { uf.Union(tr[i], tr[i + 1]); uf.Union(tr[i + 1], tr[i + 2]); }
        }
        var map = new Dictionary<int, List<int>>();
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var tr = mesh.GetTriangles(s);
            for (int i = 0; i + 2 < tr.Length; i += 3)
            {
                int root = uf.Find(tr[i]);
                if (!map.TryGetValue(root, out var list)) { list = new List<int>(); map[root] = list; }
                list.Add(s); list.Add(tr[i]); list.Add(tr[i + 1]); list.Add(tr[i + 2]);
            }
        }
        var res = new List<List<int>>(map.Values);
        res.Sort((a, b) => b.Count.CompareTo(a.Count));
        return res;
    }
    static Bounds CompBounds(Mesh m, Transform tr, List<int> d)
    {
        var b = new Bounds(); bool ini = false;
        for (int k = 0; k + 3 < d.Count; k += 4)
            for (int t = 1; t <= 3; t++)
            { var wp = tr.TransformPoint(m.vertices[d[k + t]]); if (!ini) { b = new Bounds(wp, Vector3.zero); ini = true; } else b.Encapsulate(wp); }
        return b;
    }

    // 构建压缩材质槽的独立 Mesh，保留顶点全部属性与 UV2（光图坐标）
    static Mesh BuildMesh(Mesh src, List<int>[] subTris, Material[] srcMats, string assetName, out Material[] outMats)
    {
        var vMap = new int[src.vertexCount];
        var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<Vector4>();
        var nu = new List<Vector2>(); var nu2 = new List<Vector2>();
        for (int i = 0; i < src.vertexCount; i++) vMap[i] = -1;
        int MapV(int vi)
        {
            if (vMap[vi] >= 0) return vMap[vi];
            int id = nv.Count; vMap[vi] = id;
            nv.Add(src.vertices[vi]); nn.Add(src.normals[vi]); nt.Add(src.tangents[vi]);
            nu.Add(src.uv[vi]); nu2.Add(src.uv2[vi]);
            return id;
        }
        var kept = new List<List<int>>();
        var mats = new List<Material>();
        for (int s = 0; s < subTris.Length; s++)
        {
            var raw = subTris[s];
            if (raw.Count < 3) continue;
            var outTris = new List<int>(raw.Count);
            for (int i = 0; i + 2 < raw.Count; i += 3)
            { outTris.Add(MapV(raw[i])); outTris.Add(MapV(raw[i + 1])); outTris.Add(MapV(raw[i + 2])); }
            kept.Add(outTris);
            mats.Add(s < srcMats.Length ? srcMats[s] : null);
        }
        var m = new Mesh();
        m.name = assetName;
        m.indexFormat = IndexFormat.UInt32;
        m.SetVertices(nv); m.SetNormals(nn); m.SetTangents(nt);
        m.SetUVs(0, nu); m.SetUVs(1, nu2);
        m.subMeshCount = kept.Count;
        for (int idx = 0; idx < kept.Count; idx++) m.SetTriangles(kept[idx], idx);
        m.RecalculateBounds();
        Directory.CreateDirectory(GEN);
        var path = GEN + "/" + assetName + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        outMats = mats.ToArray();
        return m;
    }

    static Material MakeMat(string name, Color col, float smooth)
    {
        var path = GEN + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", col);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    [MenuItem("Tools/Art/BSL2/403 Split Lab Fittings Into Objects")]
    static void Split()
    {
        sb.Length = 0;
        L("== 403 split Lab_Fittings " + DateTime.Now.ToString("s"));
        try
        {
            var root = GameObject.Find("Lab_BSL2_Model/Visual/Lab/Lab_Fittings");
            if (root == null) { L("MISSING root"); Flush(); return; }
            var origR = root.GetComponent<MeshRenderer>();
            var srcMats = LoadBakedMats();
            var src = LoadOrigMesh("Lab_Fittings", 66486);
            if (src == null || srcMats == null || srcMats.Length < src.subMeshCount) { L("ERR ORIG NOT FOUND mats=" + (srcMats == null ? 0 : srcMats.Length)); Flush(); return; }
            int lmIndex = origR.lightmapIndex;
            Vector4 lmOff = origR.lightmapScaleOffset;
            L("root lm=" + lmIndex + " off=" + lmOff.ToString("F3") + " mats=" + srcMats.Length);
            Directory.CreateDirectory(GEN);

            // 清理此前拆分产物
            var toDel = new List<GameObject>();
            foreach (Transform c in root.transform) if (c.name.StartsWith("Fit_")) toDel.Add(c.gameObject);
            foreach (var g in toDel) UnityEngine.Object.DestroyImmediate(g);
            foreach (var f in Directory.GetFiles(GEN, "M_Fit_*.asset")) AssetDatabase.DeleteAsset(f.Replace("\\", "/"));

            var comps = Components(src, 0.0005f);
            int n = comps.Count;
            var boxes = new Bounds[n];
            for (int i = 0; i < n; i++) boxes[i] = CompBounds(src, root.transform, comps[i]);
            var uf = new UF(n);
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    var a = boxes[i]; a.Expand(0.012f);
                    var b = boxes[j]; b.Expand(0.012f);
                    if (a.Intersects(b)) uf.Union(i, j);
                }
            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < n; i++)
            {
                int r = uf.Find(i);
                if (!groups.TryGetValue(r, out var list)) { list = new List<int>(); groups[r] = list; }
                list.Add(i);
            }
            L("GROUPS=" + groups.Count);

            var faceDark = MakeMat("M_Clock_FaceDark", new Color(0.16f, 0.17f, 0.18f, 1f), 0.28f);
            var markLight = MakeMat("M_Clock_MarkLight", new Color(0.85f, 0.86f, 0.84f, 1f), 0.22f);

            int gi = 0, hidden = 0, clockFound = 0;
            foreach (var kv in groups)
            {
                var b = new Bounds(); bool ini = false; int tris = 0;
                foreach (int ci in kv.Value) { tris += comps[ci].Count / 4; if (!ini) { b = boxes[ci]; ini = true; } else b.Encapsulate(boxes[ci]); }
                bool isClock = b.center.x > -6.3 && b.center.x < -5.9 && b.center.z > -3.3 && b.center.z < -2.7 && b.center.y > 2.2 && b.center.y < 2.6;
                bool isExt = !isClock && b.center.x > -6.3 && b.center.x < -5.9 && b.center.z > -3.3 && b.center.z < -2.7 && b.center.y > 0.35 && b.center.y < 1.25;
                string tag = isClock ? "Clock" : isExt ? "FireExtinguisher" : "Fitting_" + gi.ToString("D3");
                var subTris = new List<int>[src.subMeshCount];
                for (int s = 0; s < src.subMeshCount; s++) subTris[s] = new List<int>();
                var clockFaceTris = new List<int>();
                var clockMarkTris = new List<int>();
                var clockRedTris = new List<int>();
                foreach (int ci in kv.Value)
                {
                    var d = comps[ci];
                    for (int k = 0; k + 3 < d.Count; k += 4)
                    {
                        int s = d[k], a = d[k + 1], c = d[k + 2], e = d[k + 3];
                        if (!isClock) { subTris[s].Add(a); subTris[s].Add(c); subTris[s].Add(e); }
                        else
                        {
                            float wx = (root.transform.TransformPoint(src.vertices[a]).x + root.transform.TransformPoint(src.vertices[c]).x + root.transform.TransformPoint(src.vertices[e]).x) / 3f;
                            var dst = (s == 8) ? clockRedTris : (wx < CLOCK_MARK_X ? clockMarkTris : clockFaceTris);
                            dst.Add(a); dst.Add(c); dst.Add(e);
                        }
                    }
                }
                Mesh mesh; Material[] mats;
                if (isClock)
                {
                    var arr = new List<int>[3]; arr[0] = clockFaceTris; arr[1] = clockMarkTris; arr[2] = clockRedTris;
                    mesh = BuildMesh(src, arr, new[] { faceDark, markLight, srcMats[8] }, "M_Fit_Clock", out mats);
                    clockFound++;
                }
                else mesh = BuildMesh(src, subTris, srcMats, "M_Fit_" + tag, out mats);
                var go = new GameObject("Fit_" + tag);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = mats;
                r.lightmapIndex = lmIndex; r.lightmapScaleOffset = lmOff;
                r.shadowCastingMode = origR.shadowCastingMode;
                r.receiveShadows = origR.receiveShadows;
                r.lightProbeUsage = origR.lightProbeUsage;
                r.reflectionProbeUsage = origR.reflectionProbeUsage;
                r.probeAnchor = origR.probeAnchor;
                var col = go.AddComponent<MeshCollider>(); col.sharedMesh = mesh;
                go.SetActive(!isExt);
                if (isExt) hidden++;
                L(string.Format("  {0} tris={1} c=({2:F3},{3:F3},{4:F3}) s=({5:F3},{6:F3},{7:F3}) active={8}",
                    tag, tris, b.center.x, b.center.y, b.center.z, b.size.x, b.size.y, b.size.z, go.activeSelf));
                if (isClock) L("    clock face=" + clockFaceTris.Count / 3 + " mark=" + clockMarkTris.Count / 3 + " red=" + clockRedTris.Count / 3);
                gi++;
            }
            // 根对象退化为纯容器，移除原合并 MeshRenderer/MeshFilter/MeshCollider
            var oldR = root.GetComponent<MeshRenderer>();
            var oldF = root.GetComponent<MeshFilter>();
            var oldC = root.GetComponent<MeshCollider>();
            if (oldR != null) UnityEngine.Object.DestroyImmediate(oldR);
            if (oldF != null) UnityEngine.Object.DestroyImmediate(oldF);
            if (oldC != null) UnityEngine.Object.DestroyImmediate(oldC);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED groups=" + gi + " hiddenExt=" + hidden + " clock=" + clockFound);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[403] done -> " + LOG);
    }
}
