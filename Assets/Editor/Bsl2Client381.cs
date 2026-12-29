using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class Bsl2Client381
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client381.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/client_20261229";
    const string GEN = "Assets/Scene/Test/Generated";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8); }
    static string GetPath(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

    static void Shot(string name, Vector3? cam, Vector3? look, float fov = 52f, int w = 1600, int h = 1000)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov;
        c.nearClipPlane = 0.02f;
        c.farClipPlane = 100f;
        c.allowHDR = true;
        c.allowMSAA = true;
        Vector3 p, q;
        if (cam.HasValue) { p = cam.Value; q = look.Value; }
        else { var sv = SceneView.lastActiveSceneView; if (sv != null && sv.camera != null) { p = sv.camera.transform.position; q = p + sv.camera.transform.forward; } else { p = new Vector3(-4.6f, 1.65f, 2.9f); q = new Vector3(1.5f, 2.1f, -3.95f); } }
        go.transform.position = p;
        go.transform.LookAt(q);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        c.targetTexture = rt;
        c.Render();
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("  SHOT " + name);
    }

    // ================= 381 把灭火器从合并网格拆出来（从原始 FBX 重载，紧凑重建子网格与材质槽） =================
    const string FBX = "Assets/Scene/Test/Models/BSL2_Lab_100m2.fbx";

    static Mesh LoadOriginalMesh(string meshName, int vertexCount)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(FBX))
            if (o is Mesh mm && mm.name == meshName && mm.vertexCount == vertexCount) return mm;
        return null;
    }

    // 从原始 FBX prefab 读取该网格的原始材质槽顺序，保证重复执行 381 时幂等
    static Material[] LoadOriginalMaterials(string meshName)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
        if (root == null) return null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != meshName) continue;
            var rr = t.GetComponent<MeshRenderer>();
            if (rr != null && rr.sharedMaterials != null && rr.sharedMaterials.Length > 0) return rr.sharedMaterials;
        }
        return null;
    }

    static Mesh BuildMesh(Mesh src, List<int>[] rawSubTris, Material[] srcMats, string assetName, out Material[] outMats)
    {
        var vMap = new int[src.vertexCount];
        var nv = new List<Vector3>();
        var nn = new List<Vector3>();
        var nt = new List<Vector4>();
        var nu = new List<Vector2>();
        var nu2 = new List<Vector2>();
        for (int i = 0; i < src.vertexCount; i++) vMap[i] = -1;
        int MapV(int vi)
        {
            if (vMap[vi] >= 0) return vMap[vi];
            int id = nv.Count;
            vMap[vi] = id;
            nv.Add(src.vertices[vi]);
            nn.Add(src.normals[vi]);
            nt.Add(src.tangents[vi]);
            nu.Add(src.uv[vi]);
            nu2.Add(src.uv2[vi]);
            return id;
        }
        var kept = new List<List<int>>();
        var mats = new List<Material>();
        for (int s = 0; s < rawSubTris.Length; s++)
        {
            var raw = rawSubTris[s];
            if (raw.Count < 3) continue;
            var outTris = new List<int>(raw.Count);
            for (int i = 0; i + 2 < raw.Count; i += 3)
            {
                outTris.Add(MapV(raw[i]));
                outTris.Add(MapV(raw[i + 1]));
                outTris.Add(MapV(raw[i + 2]));
            }
            kept.Add(outTris);
            mats.Add(s < srcMats.Length ? srcMats[s] : null);
        }
        var m = new Mesh();
        m.name = assetName;
        // 65,648 顶点超过 UInt16 上限 65,535：必须显式用 UInt32，否则索引回绕产生跨房间巨型三角带
        m.indexFormat = IndexFormat.UInt32;
        m.SetVertices(nv);
        m.SetNormals(nn);
        m.SetTangents(nt);
        m.SetUVs(0, nu);
        m.SetUVs(1, nu2);
        m.subMeshCount = kept.Count;
        for (int idx = 0; idx < kept.Count; idx++) m.SetTriangles(kept[idx], idx);
        m.RecalculateBounds();
        var path = GEN + "/" + assetName + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        outMats = mats.ToArray();
        return m;
    }

    static void SplitOne(string path, string baseName, string meshName, int origVerts, bool hide)
    {
        var go = GameObject.Find(path);
        if (go == null) { L("MISSING " + path); return; }
        var r = go.GetComponent<MeshRenderer>();
        var mf = go.GetComponent<MeshFilter>();
        var mesh = LoadOriginalMesh(meshName, origVerts);
        if (mesh == null) { L("ORIGINAL MESH NOT FOUND " + meshName); return; }
        mf.sharedMesh = mesh; // 先彻底还原原始网格
        var srcMats = LoadOriginalMaterials(meshName);
        if (srcMats == null) srcMats = r.sharedMaterials;
        L("  original mats=" + srcMats.Length + " [" + string.Join(",", Array.ConvertAll(srcMats, x => x == null ? "null" : x.name)) + "]");
        int redSub = -1;
        for (int s = 0; s < srcMats.Length; s++)
            if (srcMats[s] != null && srcMats[s].name.Contains("extinguisher_red")) redSub = s;
        if (redSub < 0) { L("NO RED SUB " + path); return; }

        var tr = go.transform;
        var redTris = mesh.GetTriangles(redSub);
        var box = new Bounds();
        bool init = false;
        foreach (int vi in redTris)
        {
            var wp = tr.TransformPoint(mesh.vertices[vi]);
            if (!init) { box = new Bounds(wp, Vector3.zero); init = true; } else box.Encapsulate(wp);
        }
        box.Expand(0.035f);
        L("== " + path + " redSub=" + redSub + " extBox c=" + box.center.ToString("F4") + " s=" + box.size.ToString("F4"));

        var extSub = new List<int>[mesh.subMeshCount];
        var remSub = new List<int>[mesh.subMeshCount];
        for (int s = 0; s < mesh.subMeshCount; s++) { extSub[s] = new List<int>(); remSub[s] = new List<int>(); }
        int extractTris = 0, remainTris = 0;
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var tris = mesh.GetTriangles(s);
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                var c = tr.TransformPoint((
                    mesh.vertices[tris[i]] + mesh.vertices[tris[i + 1]] + mesh.vertices[tris[i + 2]]) / 3f);
                bool inside = box.Contains(c);
                if (inside) { extSub[s].Add(tris[i]); extSub[s].Add(tris[i + 1]); extSub[s].Add(tris[i + 2]); extractTris++; }
                else { remSub[s].Add(tris[i]); remSub[s].Add(tris[i + 1]); remSub[s].Add(tris[i + 2]); remainTris++; }
            }
        }
        L("  extractTris=" + extractTris + " remainTris=" + remainTris + " (orig=" + mesh.triangles.Length / 3 + ")");
        Material[] eMats, rMats;
        var eMesh = BuildMesh(mesh, extSub, srcMats, "M_" + baseName + "_Extinguisher", out eMats);
        var rMesh = BuildMesh(mesh, remSub, srcMats, "M_" + baseName + "_WithoutExtinguisher", out rMats);
        mf.sharedMesh = rMesh;
        r.sharedMaterials = rMats;
        L("  remain mesh sub=" + rMesh.subMeshCount + " tris=" + rMesh.triangles.Length / 3 + " mats=" + rMats.Length);
        L("  ext    mesh sub=" + eMesh.subMeshCount + " tris=" + eMesh.triangles.Length / 3 + " mats=" + eMats.Length);

        var oldExt = GameObject.Find(baseName + "_FireExtinguisher");
        if (oldExt != null) UnityEngine.Object.DestroyImmediate(oldExt);
        var ngo = new GameObject(baseName + "_FireExtinguisher");
        ngo.transform.SetParent(go.transform.parent, false);
        ngo.transform.localPosition = tr.localPosition;
        ngo.transform.localRotation = tr.localRotation;
        ngo.transform.localScale = tr.localScale;
        var nrf = ngo.AddComponent<MeshFilter>(); nrf.sharedMesh = eMesh;
        var nr = ngo.AddComponent<MeshRenderer>();
        nr.sharedMaterials = eMats;
        nr.lightmapIndex = r.lightmapIndex;
        nr.lightmapScaleOffset = r.lightmapScaleOffset;
        nr.shadowCastingMode = r.shadowCastingMode;
        nr.receiveShadows = r.receiveShadows;
        nr.lightProbeUsage = r.lightProbeUsage;
        nr.reflectionProbeUsage = r.reflectionProbeUsage;
        nr.probeAnchor = r.probeAnchor;
        ngo.SetActive(!hide);
        L("  SPLIT -> " + GetPath(ngo.transform) + " active=" + ngo.activeSelf + " bounds c=" + nr.bounds.center.ToString("F4") + " s=" + nr.bounds.size.ToString("F4"));
    }

    [MenuItem("Tools/Art/BSL2/381 Split Extinguisher")]
    static void SplitExtinguisher()
    {
        sb.Length = 0;
        L("== 381 split extinguisher " + DateTime.Now.ToString("s"));
        try
        {
            SplitOne("Lab_BSL2_Model/Visual/Lab/Lab_Fittings", "Lab", "Lab_Fittings", 66486, true);
            SplitOne("Lab_BSL2_Model/Visual/Corridor/Corridor_Fittings", "Corridor", "Corridor_Fittings", 36855, true);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("ext_hidden", null, null, 52f, 1600, 1000);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[381] done -> " + LOG);
    }

    [MenuItem("Tools/Art/BSL2/382 Toggle Extinguisher")]
    static void ToggleExtinguisher()
    {
        string tf = "D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_ext_show.txt";
        bool show = File.Exists(tf) && File.ReadAllText(tf).Trim() == "1";
        foreach (var go in UnityEngine.Object.FindObjectsOfType<GameObject>())
            if (go.name.EndsWith("_FireExtinguisher")) go.SetActive(show);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("[382] extinguisher show=" + show);
    }

    // ================= 383 导入滴管架与镊子 =================
    const string SRC_STAND = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/out_cc0_extra/GLB/ds3_lab_CC0/pipette_stand.glb";
    const string DST_STAND = "Assets/Scene/Test/Models/CC0_Extra/pipette_stand.glb";
    const string DST_TWEEZ = "Assets/Scene/Test/Models/Realistic_Tweezers/Tweezers_med.obj";

    static Bounds UnionBounds(Transform t)
    {
        Bounds b = new Bounds(); bool init = false;
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            if (r.gameObject.activeInHierarchy) { if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds); }
        return b;
    }

    static void StripExtra(GameObject go)
    {
        var urp = new List<Component>();
        foreach (var c in go.GetComponentsInChildren<Component>(true))
            if (c != null && (c is UniversalAdditionalCameraData || c is UniversalAdditionalLightData)) urp.Add(c);
        foreach (var c in urp) UnityEngine.Object.DestroyImmediate(c);
        var bad = new List<Component>();
        foreach (var c in go.GetComponentsInChildren<Component>(true))
            if (c != null && (c is Camera || c is Light || c is AudioListener || c is Collider)) bad.Add(c);
        foreach (var c in bad) UnityEngine.Object.DestroyImmediate(c);
    }

    [MenuItem("Tools/Art/BSL2/383 Import Stand And Tweezers")]
    static void ImportStand()
    {
        sb.Length = 0;
        L("== 383 import stand + tweezers " + DateTime.Now.ToString("s"));
        try
        {
            var grp = GameObject.Find("Group_观察台");
            Directory.CreateDirectory(Path.GetDirectoryName(DST_STAND));
            File.Copy(SRC_STAND, DST_STAND, true);
            AssetDatabase.ImportAsset(DST_STAND, ImportAssetOptions.ForceUpdate);
            var old = grp.transform.Find("Obs_DropperStand");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(DST_STAND);
            L("  stand asset=" + (root == null ? "null" : root.name));
            if (root != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(root);
                inst.name = "Obs_DropperStand";
                inst.transform.SetParent(grp.transform, false);
                StripExtra(inst);
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.lightmapIndex = -1;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    L("  stand MR " + r.name + " c=" + r.bounds.center.ToString("F4") + " s=" + r.bounds.size.ToString("F4") + " mats=" + string.Join(",", Array.ConvertAll(r.sharedMaterials, m => m == null ? "null" : m.name)));
                }
            }
            var oldT = grp.transform.Find("Obs_Tweezers");
            if (oldT != null) UnityEngine.Object.DestroyImmediate(oldT.gameObject);
            var tweezRoot = AssetDatabase.LoadAssetAtPath<GameObject>(DST_TWEEZ);
            L("  tweezer asset=" + (tweezRoot == null ? "null" : tweezRoot.name));
            if (tweezRoot != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(tweezRoot);
                inst.name = "Obs_Tweezers";
                inst.transform.SetParent(grp.transform, false);
                StripExtra(inst);
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.lightmapIndex = -1;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    L("  twee MR " + r.name + " c=" + r.bounds.center.ToString("F4") + " s=" + r.bounds.size.ToString("F4") + " mats=" + string.Join(",", Array.ConvertAll(r.sharedMaterials, m => m == null ? "null" : m.name)));
                }
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("stand_import", new Vector3(-4.85f, 1.42f, -1.35f), new Vector3(-5.95f, 0.96f, -0.55f), 42f, 1600, 1000);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[383] done -> " + LOG);
    }
}
