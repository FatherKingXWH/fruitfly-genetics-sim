using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Apply410
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply410.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    const string GEN = "Assets/Scene/Test/Generated/Furniture";
    const string RACK_FBX = "Assets/Scene/Test/Models/SelfMade_Draft/M08_CultureRack_3tier.fbx";
    const string BOTTLE_FBX = "Assets/Scene/Test/Models/SelfMade_Draft/M07_CultureBottle.fbx";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 42f, int w = 1200, int h = 800)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam410");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov; c.nearClipPlane = 0.02f; c.farClipPlane = 60f;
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

    static Material MakeMat(string name, Color col, float met, float sm)
    {
        var path = GEN + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.name = name;
        m.SetColor("_BaseColor", col);
        m.SetFloat("_Metallic", met);
        m.SetFloat("_Smoothness", sm);
        EditorUtility.SetDirty(m);
        return m;
    }

    // 按世界坐标要切掉的区域拆分 Furniture_Benches
    static void CutFurniture()
    {
        var go = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
        if (go == null) { L("MISSING Furniture_Benches"); return; }
        var mf = go.GetComponent<MeshFilter>();
        var r = go.GetComponent<MeshRenderer>();
        var src = mf.sharedMesh;
        var tr = go.transform;
        var vs = src.vertices;
        L("FURNITURE src=" + src.name + " verts=" + src.vertexCount + " subs=" + src.subMeshCount + " lm=" + r.lightmapIndex);
        if (src.name == "M_Furniture_Benches_IslandFrontRemoved") { L("  ALREADY CUT, SKIP"); return; }

        bool Cut(Vector3 p) => p.x > -3.20f && p.x < 1.10f && p.z > 0.18f && p.z < 0.80f && p.y > -0.05f && p.y < 1.20f;

        var keepTris = new List<int>[src.subMeshCount];
        var cutTris = new List<int>[src.subMeshCount];
        for (int s = 0; s < src.subMeshCount; s++) { keepTris[s] = new List<int>(); cutTris[s] = new List<int>(); }
        int cutCount = 0, keepCount = 0;
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var t = src.GetTriangles(s);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                var c = (tr.TransformPoint(vs[t[i]]) + tr.TransformPoint(vs[t[i + 1]]) + tr.TransformPoint(vs[t[i + 2]])) / 3f;
                var dst = Cut(c) ? cutTris[s] : keepTris[s];
                if (Cut(c)) cutCount++; else keepCount++;
                dst.Add(t[i]); dst.Add(t[i + 1]); dst.Add(t[i + 2]);
            }
        }
        L("  tris keep=" + keepCount + " cut=" + cutCount);

        var vMap = new int[src.vertexCount];
        for (int i = 0; i < src.vertexCount; i++) vMap[i] = -1;
        var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<Vector4>();
        var nu = new List<Vector2>(); var nu2 = new List<Vector2>();
        int MapV(int vi)
        {
            if (vMap[vi] >= 0) return vMap[vi];
            int id = nv.Count; vMap[vi] = id;
            nv.Add(vs[vi]); nn.Add(src.normals[vi]); nt.Add(src.tangents[vi]);
            nu.Add(src.uv[vi]); nu2.Add(src.uv2[vi]);
            return id;
        }
        Mesh Build(List<int>[] groups, string name, string asset)
        {
            var m = new Mesh(); m.name = name; m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            var list = new List<List<int>>();
            foreach (var g in groups)
            {
                var trs = new List<int>(g.Count);
                for (int k = 0; k + 2 < g.Count; k += 3)
                { trs.Add(MapV(g[k])); trs.Add(MapV(g[k + 1])); trs.Add(MapV(g[k + 2])); }
                list.Add(trs);
            }
            m.SetVertices(nv); m.SetNormals(nn); m.SetTangents(nt); m.SetUVs(0, nu); m.SetUVs(1, nu2);
            m.subMeshCount = list.Count;
            for (int i = 0; i < list.Count; i++) m.SetTriangles(list[i], i);
            m.RecalculateBounds();
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(asset);
            if (old != null) AssetDatabase.DeleteAsset(asset);
            AssetDatabase.CreateAsset(m, asset);
            return m;
        }
        // 注意：Build 会共享 vMap/nv，所以先构建的拿全部顶点；第二个重新初始化
        var kept = Build(keepTris, "M_Furniture_Benches_IslandFrontRemoved", GEN + "/M_Furniture_Benches_IslandFrontRemoved.asset");
        mf.sharedMesh = kept;
        var col = go.GetComponent<MeshCollider>();
        if (col != null) col.sharedMesh = kept;

        for (int i = 0; i < vMap.Length; i++) vMap[i] = -1;
        nv.Clear(); nn.Clear(); nt.Clear(); nu.Clear(); nu2.Clear();
        var cutMesh = Build(cutTris, "M_Furniture_IslandFront_Cut", GEN + "/M_Furniture_IslandFront_Cut.asset");
        var cutGo = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_IslandFront_Cut");
        if (cutGo != null) UnityEngine.Object.DestroyImmediate(cutGo);
        cutGo = new GameObject("Furniture_IslandFront_Cut");
        cutGo.transform.SetParent(go.transform.parent, false);
        cutGo.transform.position = go.transform.position;
        cutGo.transform.rotation = go.transform.rotation;
        cutGo.transform.localScale = go.transform.localScale;
        var cmf = cutGo.AddComponent<MeshFilter>(); cmf.sharedMesh = cutMesh;
        var cmr = cutGo.AddComponent<MeshRenderer>();
        cmr.sharedMaterials = r.sharedMaterials;
        cmr.lightmapIndex = r.lightmapIndex;
        cmr.lightmapScaleOffset = r.lightmapScaleOffset;
        cmr.shadowCastingMode = r.shadowCastingMode;
        cmr.receiveShadows = r.receiveShadows;
        cutGo.SetActive(false);
        L("  CUT GO=" + cutGo.name + " inactive, lm=" + cmr.lightmapIndex);

        // 隐藏切掉台面上的独立道具（保留显微镜/天平/观察台等其它工位）
        var scene = SceneManager.GetActiveScene();
        int hidden = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var p = mr.gameObject.transform.position;
                var b = mr.bounds.center;
                if (!mr.gameObject.activeInHierarchy) continue;
                if (mr.gameObject == go || mr.gameObject.name.StartsWith("Furniture_") ||
                    mr.gameObject.name.StartsWith("CultureBottle_") || mr.gameObject.name.StartsWith("CultureRack_")) continue;
                if (mr.gameObject.transform.parent != null && mr.gameObject.transform.parent.name == "Furniture") continue;
                if (b.x > -3.20f && b.x < 1.10f && b.z > 0.18f && b.z < 0.80f && b.y > 0.88f && b.y < 1.35f)
                {
                    L("  HIDE PROP " + mr.gameObject.name + " at " + b.ToString("F3"));
                    mr.gameObject.SetActive(false);
                    hidden++;
                }
            }
        }
        L("  HIDDEN PROPS=" + hidden);
    }

    static void PlaceCultureRack()
    {
        AssetDatabase.ImportAsset(RACK_FBX, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(BOTTLE_FBX, ImportAssetOptions.ForceUpdate);
        var rackAssets = AssetDatabase.LoadAllAssetsAtPath(RACK_FBX);
        var bottleAssets = AssetDatabase.LoadAllAssetsAtPath(BOTTLE_FBX);
        L("RACK ASSETS=" + rackAssets.Length + " BOTTLE ASSETS=" + bottleAssets.Length);
        var rackMeshes = new List<Mesh>();
        foreach (var o in rackAssets) if (o is Mesh m) rackMeshes.Add(m);
        var bottleMeshes = new List<Mesh>();
        foreach (var o in bottleAssets) if (o is Mesh m) bottleMeshes.Add(m);
        L("  rack meshes=" + rackMeshes.Count + " bottle meshes=" + bottleMeshes.Count);
        foreach (var m in rackMeshes) L("    R " + m.name + " v=" + m.vertexCount + " b=" + m.bounds.center.ToString("F3") + " s=" + m.bounds.size.ToString("F3"));
        foreach (var m in bottleMeshes) L("    B " + m.name + " v=" + m.vertexCount + " b=" + m.bounds.center.ToString("F3") + " s=" + m.bounds.size.ToString("F3"));

        // 合并培养架网格（按材质名分 2 个 submesh：框架 / 层板）
        var frameMat = MakeMat("M_CultureRack_Frame", new Color(0.74f, 0.77f, 0.80f, 1f), 0.12f, 0.32f);
        var shelfMat = MakeMat("M_CultureRack_Shelf", new Color(0.86f, 0.88f, 0.89f, 1f), 0.05f, 0.28f);
        // FBX 导入轴/单位 quirks：先旋转 Z->Y 使高度朝上，再按目标尺寸归一化到 1.20×1.18×0.40m
        var rawVerts = new List<Vector3>(); var rawNorms = new List<Vector3>();
        Bounds rb0 = new Bounds(); bool rbFirst = true;
        foreach (var m in rackMeshes)
        {
            for (int i = 0; i < m.vertexCount; i++)
            {
                var v = m.vertices[i];
                var r = new Vector3(v.x, v.z, -v.y);
                rawVerts.Add(r);
                var nr = m.normals[i];
                rawNorms.Add(new Vector3(nr.x, nr.z, -nr.y));
                if (rbFirst) { rb0 = new Bounds(r, Vector3.zero); rbFirst = false; } else rb0.Encapsulate(r);
            }
        }
        var rs = new Vector3(1.20f / Mathf.Max(0.0001f, rb0.size.x),
                             1.18f / Mathf.Max(0.0001f, rb0.size.y),
                             0.40f / Mathf.Max(0.0001f, rb0.size.z));
        var off0 = new Vector3(-rb0.center.x * rs.x, -rb0.min.y * rs.y, -rb0.center.z * rs.z);
        L("  rack raw=" + rb0.center.ToString("F3") + " s=" + rb0.size.ToString("F3") + " scale=" + rs.ToString("F3"));
        var inv = new Vector3(1f / rs.x, 1f / rs.y, 1f / rs.z);

        var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<Vector4>();
        var nu = new List<Vector2>(); var nu2 = new List<Vector2>();
        var frameTris = new List<int>(); var shelfTris = new List<int>();
        int vi = 0;
        foreach (var m in rackMeshes)
        {
            int off = nv.Count;
            for (int k = 0; k < m.vertexCount; k++, vi++)
            {
                nv.Add(Vector3.Scale(rawVerts[vi], rs) + off0);
                nn.Add(Vector3.Scale(rawNorms[vi], inv).normalized);
            }
            nt.AddRange(m.tangents);
            nu.AddRange(m.uv); nu2.AddRange(m.uv2 != null && m.uv2.Length == m.vertexCount ? m.uv2 : new Vector2[m.vertexCount]);
            bool isShelf = m.name.Contains("Shelf");
            var dst = isShelf ? shelfTris : frameTris;
            foreach (var t in m.triangles) dst.Add(t + off);
        }
        var rackMesh = new Mesh();
        rackMesh.name = "M_M08_CultureRack_3tier";
        rackMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        rackMesh.SetVertices(nv); rackMesh.SetNormals(nn); rackMesh.SetTangents(nt);
        rackMesh.SetUVs(0, nu); rackMesh.SetUVs(1, nu2);
        rackMesh.subMeshCount = 2;
        rackMesh.SetTriangles(frameTris, 0); rackMesh.SetTriangles(shelfTris, 1);
        rackMesh.RecalculateBounds();
        var rackPath = GEN + "/M_M08_CultureRack_3tier.asset";
        var oldRack = AssetDatabase.LoadAssetAtPath<Mesh>(rackPath);
        if (oldRack != null) AssetDatabase.DeleteAsset(rackPath);
        AssetDatabase.CreateAsset(rackMesh, rackPath);

        var rackGo = GameObject.Find("CultureRack_M08");
        if (rackGo != null) UnityEngine.Object.DestroyImmediate(rackGo);
        rackGo = new GameObject("CultureRack_M08");
        rackGo.transform.position = new Vector3(-1.05f, 0f, 0.44f);
        var rmf = rackGo.AddComponent<MeshFilter>(); rmf.sharedMesh = rackMesh;
        var rmr = rackGo.AddComponent<MeshRenderer>();
        rmr.sharedMaterials = new[] { frameMat, shelfMat };
        rmr.lightmapIndex = -1;
        L("RACK placed=" + rackGo.transform.position.ToString("F3") + " size=" + rackMesh.bounds.size.ToString("F3") + " tris=" + (frameTris.Count + shelfTris.Count) / 3);

        // 培养瓶：合并瓶身 + 培养基，12 只（3 层 × 4 列）
        var glassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/M_Obs_AnesthesiaGlass.mat");
        var agarMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/M_Obs_AgarMedium.mat");
        if (glassMat == null) glassMat = MakeMat("M_CultureBottle_Glass", new Color(0.78f, 0.88f, 0.94f, 0.55f), 0f, 0.2f);
        if (agarMat == null) agarMat = MakeMat("M_CultureBottle_Agar", new Color(0.82f, 0.72f, 0.48f, 1f), 0f, 0.25f);

        var bnv = new List<Vector3>(); var bnn = new List<Vector3>(); var bnt = new List<Vector4>();
        var bnu = new List<Vector2>(); var bnu2 = new List<Vector2>();
        var bodyTris = new List<int>(); var medTris = new List<int>();
        Bounds rawB = new Bounds(); bool first = true;
        foreach (var m in bottleMeshes)
            foreach (var v in m.vertices) { if (first) { rawB = new Bounds(v, Vector3.zero); first = false; } else rawB.Encapsulate(v); }
        // 瓶体高度轴若为 Z，则绕 X 旋 -90° 使高度朝 +Y
        bool rotateZtoY = rawB.size.z > rawB.size.y && rawB.size.z > rawB.size.x;
        L("  bottle rawBounds c=" + rawB.center.ToString("F3") + " s=" + rawB.size.ToString("F3") + " rotateZtoY=" + rotateZtoY);
        foreach (var m in bottleMeshes)
        {
            int off = bnv.Count;
            foreach (var v in m.vertices) bnv.Add(rotateZtoY ? new Vector3(v.x, v.z, -v.y) : v);
            foreach (var nr in m.normals) bnn.Add(rotateZtoY ? new Vector3(nr.x, nr.z, -nr.y) : nr);
            bnt.AddRange(m.tangents);
            bnu.AddRange(m.uv); bnu2.AddRange(m.uv2 != null && m.uv2.Length == m.vertexCount ? m.uv2 : new Vector2[m.vertexCount]);
            var dst = m.name.Contains("Medium") ? medTris : bodyTris;
            foreach (var t in m.triangles) dst.Add(t + off);
        }
        var bMesh = new Mesh(); bMesh.name = "M_M07_CultureBottle_WithMedium";
        bMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        bMesh.SetVertices(bnv); bMesh.SetNormals(bnn); bMesh.SetTangents(bnt);
        bMesh.SetUVs(0, bnu); bMesh.SetUVs(1, bnu2);
        bMesh.subMeshCount = 2;
        bMesh.SetTriangles(bodyTris, 0); bMesh.SetTriangles(medTris, 1);
        bMesh.RecalculateBounds();
        var fullB = bMesh.bounds;
        var bPath = GEN + "/M_M07_CultureBottle_WithMedium.asset";
        var oldB = AssetDatabase.LoadAssetAtPath<Mesh>(bPath);
        if (oldB != null) AssetDatabase.DeleteAsset(bPath);
        AssetDatabase.CreateAsset(bMesh, bPath);
        float scale = 0.104f / Mathf.Max(0.001f, fullB.size.y); // 目标瓶高 10.4cm
        L("BOTTLE mesh bounds=" + fullB.center.ToString("F3") + " s=" + fullB.size.ToString("F3") + " scale=" + scale.ToString("F4"));

        var holder = GameObject.Find("CultureRack_Bottles");
        if (holder != null) UnityEngine.Object.DestroyImmediate(holder);
        holder = new GameObject("CultureRack_Bottles");
        holder.transform.position = rackGo.transform.position;
        float[] shelfY = { 0.155f, 0.605f, 1.055f };
        float[] colX = { -0.45f, -0.15f, 0.15f, 0.45f };
        int n = 0;
        foreach (var sy in shelfY)
        foreach (var cx in colX)
        {
            var bo = new GameObject("CultureBottle_" + (++n).ToString("D2"));
            bo.transform.SetParent(holder.transform, false);
            bo.transform.localPosition = new Vector3(cx, sy - fullB.min.y * scale, 0f);
            bo.transform.localScale = Vector3.one * scale;
            var bmf = bo.AddComponent<MeshFilter>(); bmf.sharedMesh = bMesh;
            var bmr = bo.AddComponent<MeshRenderer>();
            bmr.sharedMaterials = new[] { glassMat, agarMat };
            bmr.lightmapIndex = -1;
        }
        L("BOTTLES placed=" + n);
    }

    [MenuItem("Tools/Art/BSL2/410 Cut Furniture And Place Culture Rack")]
    static void Run()
    {
        sb.Length = 0;
        L("== 410 " + DateTime.Now.ToString("s"));
        try
        {
            Directory.CreateDirectory("D:/UnityProjects/GeneticsExperiment_261216/Assets/Scene/Test/Generated/Furniture");
            CutFurniture();
            PlaceCultureRack();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("island_cut_410", new Vector3(-1.20f, 1.55f, 2.90f), new Vector3(-1.05f, 0.95f, 0.30f), 44f);
            Shot("rack_410", new Vector3(-1.05f, 1.35f, 2.10f), new Vector3(-1.05f, 0.70f, 0.44f), 40f);
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[410] done -> " + LOG);
    }
}
