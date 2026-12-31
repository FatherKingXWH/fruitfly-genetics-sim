using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Apply413
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply413.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    const string GEN = "Assets/Scene/Test/Generated/Fittings";
    const string GEN_FUR = "Assets/Scene/Test/Generated/Furniture";
    const string FBX = "Assets/Scene/Test/Models/BSL2_Lab_100m2.fbx";
    const string RACK_FBX = "Assets/Scene/Test/Models/SelfMade_Draft/M08_CultureRack_3tier.fbx";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static readonly string[] BAKED_NAMES = {
        "housing_white__R_Fit_Baked", "housing_grey__R_Fit_Baked", "housing_dark__R_Fit_Baked",
        "screen_Baked", "print_grey_Baked", "ui_white_Baked", "ui_cyan_Baked", "ui_green_Baked",
        "PlanB_status_red__R_Fit_Baked",
        "line_yellow_Baked", "sign_white__R_Fit_Baked", "grade_blue__R_Fit_Baked",
        "extinguisher_red__R_Fit_Baked", "sign_yellow_Baked", "sign_black_Baked", "sign_blue_Baked"
    };

    // 410 隐藏的 41 个独立道具（不含 CultureBottle_*，后者是培养架自己的瓶）
    static readonly string[] HIDE_PROPS = {
        "COL_E40_stand", "COL_E43_rack",
        "E40_Pipette_1_Body", "E40_Pipette_1_Ejector_Button", "E40_Pipette_1_Ejector_Sleeve", "E40_Pipette_1_Plunger",
        "E40_Pipette_2_Body", "E40_Pipette_2_Ejector_Button", "E40_Pipette_2_Ejector_Sleeve", "E40_Pipette_2_Plunger",
        "E40_Pipette_3_Body", "E40_Pipette_3_Ejector_Button", "E40_Pipette_3_Ejector_Sleeve", "E40_Pipette_3_Plunger",
        "E40_Stand_Body", "E42_#collider", "E42_Lid", "E42_TipRack", "E42_Tips",
        "E43_Error_Tube_D1_Label_Hidden", "E43_Error_Tube_D1_Label_Hidden_Glass", "E43_Rack_Frame",
        "E43_Tube_A3", "E43_Tube_A3_Glass", "E43_Tubes_Series_A", "E43_Tubes_Series_A_Glass",
        "E43_Tubes_Series_B", "E43_Tubes_Series_B_Glass", "E43_Tubes_Series_C", "E43_Tubes_Series_C_Glass",
        "E44_#collider", "E44_Glove", "E44_GloveBox", "E45_#collider", "E45_VortexMixer.001",
        "E47_#collider", "E47_Lid", "E47_SharpsContainer", "E48_#collider", "E48_Frame", "E48_Lens"
    };

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 42f, int w = 1200, int h = 800)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam413");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov; c.nearClipPlane = 0.02f; c.farClipPlane = 60f;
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

    static string TexNames(Material m)
    {
        if (m == null) return "null";
        var set = new List<string>();
        if (m.HasProperty("_BaseMap")) { var t = m.GetTexture("_BaseMap"); if (t != null) set.Add(t.name); }
        if (m.HasProperty("_MainTex")) { var t = m.GetTexture("_MainTex"); if (t != null && !set.Contains(t.name)) set.Add(t.name); }
        if (m.HasProperty("_NormalMap")) { var t = m.GetTexture("_NormalMap"); if (t != null && !set.Contains(t.name)) set.Add(t.name); }
        return set.Count == 0 ? "(纯色)" : string.Join(",", set);
    }

    static void RollbackCabinet()
    {
        var go = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
        if (go == null) { L("ERR MISSING Furniture_Benches"); return; }
        Mesh orig = null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(FBX))
        {
            if (!(o is Mesh m)) continue;
            if (m.name.Contains("Furniture_Benches") || m.vertexCount > 60000)
                L("  FBX MESH " + m.name + " verts=" + m.vertexCount);
            if (orig == null && (m.name == "Furniture_Benches_noShelf" || m.name == "Furniture_Benches") && m.vertexCount == 75361) orig = m;
        }
        if (orig == null)
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(FBX))
                if (o is Mesh m && m.vertexCount == 75361) { orig = m; break; }
        if (orig == null) { L("ERR MISSING original mesh Furniture_Benches_noShelf (75361 verts)"); return; }
        var mf = go.GetComponent<MeshFilter>();
        mf.sharedMesh = orig;
        var col = go.GetComponent<MeshCollider>();
        if (col != null) col.sharedMesh = orig;
        L("ROLLBACK Furniture_Benches -> " + orig.name + " verts=" + orig.vertexCount);

        var cut = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_IslandFront_Cut");
        if (cut != null) { UnityEngine.Object.DestroyImmediate(cut); L("REMOVED Furniture_IslandFront_Cut"); }

        var wanted = new HashSet<string>(HIDE_PROPS);
        int restored = 0;
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (wanted.Contains(t.name) && !t.gameObject.activeSelf)
                { t.gameObject.SetActive(true); restored++; }
        L("RESTORED PROPS=" + restored + "/" + HIDE_PROPS.Length);
    }

    static float FrontEdgeZ(Mesh m, Transform tr, float x0, float x1)
    {
        float maxZ = -999f;
        var vs = m.vertices;
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var t = m.GetTriangles(s);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                var wp = tr.TransformPoint(vs[t[i]]);
                if (wp.x < x0 || wp.x > x1) continue;
                if (wp.z > maxZ) maxZ = wp.z;
            }
        }
        return maxZ;
    }

    static void FixRackLegs()
    {
        AssetDatabase.ImportAsset(RACK_FBX, ImportAssetOptions.ForceUpdate);
        var rackMeshes = new List<Mesh>();
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(RACK_FBX)) if (o is Mesh m) rackMeshes.Add(m);
        L("RACK MESHES=" + rackMeshes.Count + " posts=" + rackMeshes.FindAll(m => m.name.StartsWith("Rack_Post_")).Count);

        var frameMat = AssetDatabase.LoadAssetAtPath<Material>(GEN_FUR + "/M_CultureRack_Frame.mat");
        var shelfMat = AssetDatabase.LoadAssetAtPath<Material>(GEN_FUR + "/M_CultureRack_Shelf.mat");
        if (frameMat == null) frameMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (shelfMat == null) shelfMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));

        var rawVerts = new List<Vector3>(); var rawNorms = new List<Vector3>();
        Bounds rb0 = new Bounds(); bool first = true;
        foreach (var m in rackMeshes)
            for (int i = 0; i < m.vertexCount; i++)
            {
                var v = m.vertices[i];
                var r = new Vector3(v.x, v.z, -v.y);
                rawVerts.Add(r);
                var nr = m.normals[i];
                rawNorms.Add(new Vector3(nr.x, nr.z, -nr.y));
                if (first) { rb0 = new Bounds(r, Vector3.zero); first = false; } else rb0.Encapsulate(r);
            }
        var rs = new Vector3(1.20f / Mathf.Max(0.0001f, rb0.size.x),
                             1.18f / Mathf.Max(0.0001f, rb0.size.y),
                             0.40f / Mathf.Max(0.0001f, rb0.size.z));
        var off0 = new Vector3(-rb0.center.x * rs.x, -rb0.min.y * rs.y, -rb0.center.z * rs.z);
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
            var dst = m.name.StartsWith("Rack_Shelf_") ? shelfTris : frameTris;
            foreach (var t in m.triangles) dst.Add(t + off);
        }
        var mesh = new Mesh(); mesh.name = "M_M08_CultureRack_3tier"; mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(nv); mesh.SetNormals(nn); mesh.SetTangents(nt); mesh.SetUVs(0, nu); mesh.SetUVs(1, nu2);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(frameTris, 0); mesh.SetTriangles(shelfTris, 1);
        mesh.RecalculateBounds();
        var path = GEN_FUR + "/M_M08_CultureRack_3tier.asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);

        var bench = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
        float benchFront = -999f;
        if (bench != null) benchFront = FrontEdgeZ(bench.GetComponent<MeshFilter>().sharedMesh, bench.transform, -1.70f, -0.40f);
        // 切掉区域 z∈[0.18,0.80]，架子紧贴台面前沿外侧，避免与回滚后的柜体相交
        float rackZ = 1.08f;
        L("BENCH FRONT Z(raw)=" + benchFront.ToString("F3") + " -> RACK Z=" + rackZ.ToString("F3"));

        var rackGo = GameObject.Find("CultureRack_M08");
        if (rackGo == null) { rackGo = new GameObject("CultureRack_M08"); rackGo.AddComponent<MeshFilter>(); rackGo.AddComponent<MeshRenderer>(); }
        rackGo.transform.position = new Vector3(-1.05f, 0f, rackZ);
        rackGo.GetComponent<MeshFilter>().sharedMesh = mesh;
        var rmr = rackGo.GetComponent<MeshRenderer>();
        rmr.sharedMaterials = new[] { frameMat, shelfMat };
        rmr.lightmapIndex = -1;
        L("RACK size=" + mesh.bounds.size.ToString("F3") + " tris=" + (frameTris.Count + shelfTris.Count) / 3);

        var bottles = GameObject.Find("CultureRack_Bottles");
        if (bottles != null) bottles.transform.position = rackGo.transform.position;
        L("BOTTLES=" + (bottles == null ? 0 : bottles.transform.childCount));
    }

    static void RestoreFitMaterials()
    {
        var baked = new Dictionary<string, Material>();
        foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
            if (m != null && !baked.ContainsKey(m.name)) baked[m.name] = m;
        var planBRed = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/PlanB/Materials/PlanB_status_red__R_Fit_Baked.mat");
        if (planBRed != null) baked["PlanB_status_red__R_Fit_Baked"] = planBRed;
        foreach (var name in BAKED_NAMES)
            if (!baked.ContainsKey(name)) L("MISSING BAKED MAT " + name);
        L("BAKED MAT POOL=" + baked.Count);

        int objs = 0, slots = 0;
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.gameObject.name.StartsWith("Fit_")) continue;
                var mats = r.sharedMaterials;
                bool clock = r.gameObject.name == "Fit_Clock";
                var audit = new List<string>();
                for (int i = 0; i < mats.Length; i++)
                {
                    var cur = mats[i];
                    string cn = cur != null ? cur.name : "null";
                    if (clock && i < 2) { audit.Add(cn + "=>KEEP"); continue; }
                    int idx = -1;
                    var mi = System.Text.RegularExpressions.Regex.Match(cn, @"M_FitSrc_(\d\d)");
                    if (mi.Success) idx = int.Parse(mi.Groups[1].Value);
                    else if (clock && i == 2) idx = 8;
                    if (idx >= 0 && idx < BAKED_NAMES.Length && baked.TryGetValue(BAKED_NAMES[idx], out var rep))
                    {
                        mats[i] = rep; slots++;
                        audit.Add(cn + "=>" + rep.name + "[" + TexNames(rep) + "]");
                    }
                    else audit.Add(cn + "=>UNMAPPED");
                }
                r.sharedMaterials = mats;
                objs++;
                L("  AUDIT " + r.gameObject.name + " active=" + r.gameObject.activeSelf + " | " + string.Join(" | ", audit));
            }
        }
        L("RESTORED FIT OBJS=" + objs + " SLOTS=" + slots);
    }

    static void MicroscopeFinal()
    {
        var go = GameObject.Find("Group_观察台/双目显微镜/E36_Microscope");
        if (go == null) { L("ERR MISSING microscope"); return; }
        var r = go.GetComponent<MeshRenderer>();
        var orig = r.sharedMaterials;
        var mats = new Material[orig.Length];
        for (int i = 0; i < orig.Length; i++)
        {
            var m = UnityEngine.Object.Instantiate(orig[i]);
            m.name = "M_Mic_Final_S" + i.ToString("D2");
            if (m.HasProperty("_EmissionColor"))
            {
                var bc = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                float lum = 0.2126f * bc.r + 0.7152f * bc.g + 0.0722f * bc.b;
                float k = lum < 0.20f ? 0.60f * 0.35f : 0.60f;
                if (m.shader.name.Contains("Triplanar"))
                    m.SetColor("_EmissionColor", new Color(k, k, k, 1f));
                else
                    m.SetColor("_EmissionColor", new Color(bc.r * k, bc.g * k, bc.b * k, 1f));
            }
            if (m.HasProperty("_GIWeight")) m.SetFloat("_GIWeight", 1f);
            var path = GEN + "/" + m.name + ".mat";
            var old = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (old != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            mats[i] = m;
        }
        r.sharedMaterials = mats;
        L("MICROSCOPE FINAL mats=" + mats.Length + " lm=" + r.lightmapIndex);
    }

    [MenuItem("Tools/Art/BSL2/413 Rollback Cabinet Fix Rack Materials And Microscope")]
    static void Run()
    {
        sb.Length = 0;
        L("== 413 " + DateTime.Now.ToString("s"));
        try
        {
            RollbackCabinet();
            FixRackLegs();
            RestoreFitMaterials();
            MicroscopeFinal();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("island_rollback_413", new Vector3(-1.20f, 1.55f, 2.90f), new Vector3(-1.05f, 0.95f, 0.30f), 44f);
            Shot("rack_4legs_413", new Vector3(-1.05f, 1.35f, 2.90f), new Vector3(-1.05f, 0.70f, 1.05f), 42f);
            Shot("mic_final_413", new Vector3(-4.92f, 1.32f, -0.58f), new Vector3(-5.79f, 1.10f, -1.24f), 38f);
            Shot("sign_413", new Vector3(-5.0f, 1.55f, -3.9f), new Vector3(-6.05f, 1.85f, -3.00f), 45f);
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[413] done -> " + LOG);
    }
}
