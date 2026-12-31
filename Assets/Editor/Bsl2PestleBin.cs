// -*- coding: utf-8 -*-
// 替换一次性研磨棒盒（16 支独立棒）+ 生物危害垃圾桶铰链盖改造
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using GeneticsLab;

public static class Bsl2PestleBin
{
    const string GroupName = "Group_分子标记分析台";
    const string LogPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_pestle_bin.txt";
    const string ShotDir = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/";
    const string FbxPath = "Assets/Scene/Test/Models/EndPointPCR/DisposablePestleBox.fbx";
    const string MatDir = "Assets/Scene/Test/Generated/PCR";
    static readonly List<string> Logs = new List<string>();
    static void Log(string s) { Logs.Add(s); }
    static void Flush() { File.AppendAllLines(LogPath, Logs, System.Text.Encoding.UTF8); Logs.Clear(); }

    static Material LitMat(string name, Color col, float smooth)
    {
        var p = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
        m.SetColor("_BaseColor", col);
        m.SetColor("_EmissionColor", Color.black);
        m.DisableKeyword("_EMISSION");
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Bounds BoundsOf(GameObject go, bool includeSticks)
    {
        var rr = go.GetComponentsInChildren<Renderer>(true)
            .Where(x => x.enabled && x.gameObject.activeInHierarchy
                && (includeSticks || !x.gameObject.name.StartsWith("Pestle_"))).ToArray();
        if (rr.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rr[0].bounds;
        for (int i = 1; i < rr.Length; i++) b.Encapsulate(rr[i].bounds);
        return b;
    }

    [MenuItem("Tools/Art/BSL2/960 Replace Mortar With Disposable Pestle Box")]
    public static void ReplaceMortar()
    {
        File.WriteAllText(LogPath, "=== REPLACE MORTAR " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var group = GameObject.Find(GroupName);
        var oldMortar = GameObject.Find("Group_分子标记分析台/10-01_瓷研钵");
        if (group == null || oldMortar == null) { Log("NO GROUP OR MORTAR"); Flush(); return; }
        var oldB = BoundsOf(oldMortar, true);
        Vector3 targetXZ = new Vector3(oldB.center.x, 0.90f, oldB.center.z);
        UnityEngine.Object.DestroyImmediate(oldMortar);

        var imp = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (imp != null && imp.materialImportMode != ModelImporterMaterialImportMode.None)
        { imp.materialImportMode = ModelImporterMaterialImportMode.None; imp.SaveAndReimport(); }
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (pf == null) { Log("MISSING FBX " + FbxPath); Flush(); return; }

        var mBox = LitMat("M_PestleBox_Plastic", new Color(0.90f, 0.92f, 0.94f), 0.42f);
        var mTray = LitMat("M_PestleBox_Tray", new Color(0.78f, 0.83f, 0.88f), 0.40f);
        var mLid = LitMat("M_PestleBox_Lid", new Color(0.30f, 0.55f, 0.78f), 0.32f);
        var mStick = LitMat("M_DisposablePestle", new Color(0.96f, 0.97f, 0.98f), 0.28f);

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        inst.name = "10-01_一次性研磨棒盒";
        inst.transform.SetParent(group.transform, false);
        var baseRot = inst.transform.localRotation;
        inst.transform.localRotation = baseRot;
        inst.transform.position = targetXZ;
        var bb = BoundsOf(inst, true);
        inst.transform.position += new Vector3(targetXZ.x - bb.center.x, 0.90f - bb.min.y, targetXZ.z - bb.center.z);

        int sticks = 0;
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            var n = r.gameObject.name;
            Material m = n.StartsWith("Pestle_") ? mStick : (n == "Lid" ? mLid : (n.StartsWith("Grid") ? mTray : mBox));
            r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
            if (n.StartsWith("Pestle_"))
            {
                r.gameObject.name = "10-01_一次性研磨棒_" + n.Substring(7);
                sticks++;
            }
            var col = r.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
        }
        var fin = BoundsOf(inst, true);
        Log("BOX " + inst.name + " sticks=" + sticks
            + " x[" + fin.min.x.ToString("F3") + "," + fin.max.x.ToString("F3") + "]"
            + " y[" + fin.min.y.ToString("F3") + "," + fin.max.y.ToString("F3") + "]"
            + " z[" + fin.min.z.ToString("F3") + "," + fin.max.z.ToString("F3") + "]");
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/961 Fix Biohazard Bin Hinge")]
    public static void FixBin()
    {
        File.WriteAllText(LogPath, "=== FIX BIN HINGE " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var bin = GameObject.Find("Group_分子标记分析台/10-01_垃圾桶");
        var lid = bin != null ? bin.transform.Find("E63_Lid") : null;
        if (bin == null || lid == null) { Log("NO BIN OR LID"); Flush(); return; }

        var lb = BoundsOf(lid.gameObject, true);
        var hingeGo = bin.transform.Find("Lid_Hinge");
        if (hingeGo == null)
        {
            hingeGo = new GameObject("Lid_Hinge").transform;
            hingeGo.SetParent(bin.transform, false);
        }
        // 铰链轴放在盖子后沿（靠墙一侧，图 4 红圈那条边）
        hingeGo.position = new Vector3(lb.center.x, lb.min.y + 0.002f, lb.max.z);
        hingeGo.localRotation = Quaternion.identity;
        lid.SetParent(hingeGo, true);

        var ctrl = bin.GetComponent<BiohazardBinLid>();
        if (ctrl == null) ctrl = bin.AddComponent<BiohazardBinLid>();
        ctrl.lidHinge = hingeGo;
        ctrl.openAngle = 100f;
        ctrl.SetOpen(true); // 交付开盖态：直接可见桶内；运行时可 Close()/Open()

        var lbOpen = BoundsOf(lid.gameObject, true);
        var body = bin.transform.Find("E63_WasteBin");
        var wb = body != null ? BoundsOf(body.gameObject, true) : new Bounds();
        Log("HINGE pos=" + hingeGo.position + " lidOpen y[" + lbOpen.min.y.ToString("F3") + "," + lbOpen.max.y.ToString("F3") + "]"
            + " z[" + lbOpen.min.z.ToString("F3") + "," + lbOpen.max.z.ToString("F3") + "]"
            + " bodyTop=" + wb.max.y.ToString("F3"));
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/963 Hollow Bin Body")]
    public static void HollowBin()
    {
        File.WriteAllText(LogPath, "=== HOLLOW BIN BODY " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var bin = GameObject.Find("Group_分子标记分析台/10-01_垃圾桶");
        var body = bin != null ? bin.transform.Find("E63_WasteBin") : null;
        if (body == null) { Log("NO BODY"); Flush(); return; }
        var mf = body.GetComponent<MeshFilter>();
        var mr = body.GetComponent<MeshRenderer>();
        var src = mf != null ? mf.sharedMesh : null;
        if (src == null) { Log("NO MESH"); Flush(); return; }

        // 复制网格，不破坏原资产
        var mesh = UnityEngine.Object.Instantiate(src);
        mesh.name = "M_E63_WasteBin_Hollow";
        var verts = new List<Vector3>(src.vertices);
        var norms = new List<Vector3>(src.normals);
        var uvs = new List<Vector2>(src.uv);
        var tris = new List<int>(src.triangles);
        var subCounts = new List<int>();
        for (int s = 0; s < src.subMeshCount; s++) subCounts.Add(src.GetTriangles(s).Length);

        // 桶体局部空间：mesh +Z 对应世界 +Y（根旋转 270X），顶面 z≈0.46
        const float R = 0.135f;        // 世界半径 5.4cm
        const float topZ = 0.455f;     // 顶面阈值
        const float bottomZ = 0.055f;  // 内底高度
        const int segs = 32;
        int removed = 0;
        int off = 0;
        for (int s = 0; s < subCounts.Count; s++)
        {
            var kept = new List<int>();
            for (int i = 0; i < subCounts[s]; i += 3)
            {
                int a = tris[off + i], b = tris[off + i + 1], c = tris[off + i + 2];
                var va = verts[a]; var vb = verts[b]; var vc = verts[c];
                float cx = (va.x + vb.x + vc.x) / 3f, cy = (va.y + vb.y + vc.y) / 3f, cz = (va.z + vb.z + vc.z) / 3f;
                bool inHole = cz > topZ && Mathf.Sqrt(cx * cx + cy * cy) < R;
                if (inHole) removed++; else kept.AddRange(new[] { a, b, c });
            }
            tris.RemoveRange(off, subCounts[s]);
            tris.InsertRange(off, kept);
            subCounts[s] = kept.Count;
            off += subCounts[s];
        }
        Log("removed top triangles=" + removed);

        // 新材质槽：深灰内衬
        var innerMat = LitMat("M_BioBin_InnerDark", new Color(0.10f, 0.11f, 0.12f), 0.65f);
        var innerTris = new List<int>();
        int innerSlot = subCounts.Count;
        // 内壁（法线朝内）
        int baseIdx = verts.Count;
        for (int i = 0; i <= segs; i++)
        {
            float th = 2f * Mathf.PI * i / segs;
            float x = R * Mathf.Cos(th), y = R * Mathf.Sin(th);
            verts.Add(new Vector3(x, y, topZ)); norms.Add(new Vector3(-Mathf.Cos(th), -Mathf.Sin(th), 0f)); uvs.Add(new Vector2(i / (float)segs, 1f));
            verts.Add(new Vector3(x, y, bottomZ)); norms.Add(new Vector3(-Mathf.Cos(th), -Mathf.Sin(th), 0f)); uvs.Add(new Vector2(i / (float)segs, 0f));
        }
        for (int i = 0; i < segs; i++)
        {
            int a = baseIdx + i * 2, b = a + 1, c = a + 2, d = a + 3;
            innerTris.AddRange(new[] { a, c, b, b, c, d });
        }
        // 内底（法线朝 +Z，即朝上）
        int botCenter = verts.Count;
        verts.Add(new Vector3(0f, 0f, bottomZ)); norms.Add(new Vector3(0f, 0f, 1f)); uvs.Add(new Vector2(0.5f, 0.5f));
        int botStart = verts.Count;
        for (int i = 0; i <= segs; i++)
        {
            float th = 2f * Mathf.PI * i / segs;
            verts.Add(new Vector3(R * Mathf.Cos(th), R * Mathf.Sin(th), bottomZ));
            norms.Add(new Vector3(0f, 0f, 1f));
            uvs.Add(new Vector2(0.5f + 0.5f * Mathf.Cos(th), 0.5f + 0.5f * Mathf.Sin(th)));
        }
        for (int i = 0; i < segs; i++)
            innerTris.AddRange(new[] { botCenter, botStart + i + 1, botStart + i });
        tris.AddRange(innerTris);
        subCounts.Add(innerTris.Count);

        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = subCounts.Count;
        int off2 = 0;
        for (int s = 0; s < subCounts.Count; s++)
        { mesh.SetTriangles(tris.GetRange(off2, subCounts[s]), s); off2 += subCounts[s]; }
        mesh.RecalculateBounds();

        var assetPath = MatDir + "/M_E63_WasteBin_Hollow.asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (old != null) AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.CreateAsset(mesh, assetPath);
        mf.sharedMesh = mesh;
        var mats = new List<Material>(mr.sharedMaterials);
        while (mats.Count <= innerSlot) mats.Add(mats[mats.Count - 1]);
        mats[innerSlot] = innerMat;
        mr.sharedMaterials = mats.ToArray();

        Log("HOLLOW mesh=" + assetPath + " slots=" + subCounts.Count + " innerTris=" + innerTris.Count);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/962 Shot Pestle & Bin")]
    public static void Shot()
    {
        var box = GameObject.Find("Group_分子标记分析台/10-01_一次性研磨棒盒");
        float x = box != null ? box.transform.position.x : -4.70f;
        ShotTo("pestle_box_close.png", new Vector3(x, 1.55f, 3.35f), new Vector3(x, 0.93f, 3.70f), 36f, 1300, 800);
        var bin = GameObject.Find("Group_分子标记分析台/10-01_垃圾桶");
        float bx = bin != null ? bin.transform.position.x : -3.84f;
        ShotTo("bio_bin_open_close.png", new Vector3(bx, 1.30f, 3.20f), new Vector3(bx, 0.99f, 3.62f), 40f, 1300, 800);
        ShotTo("bio_bin_open_top.png", new Vector3(bx, 1.60f, 3.35f), new Vector3(bx, 0.98f, 3.62f), 38f, 1200, 800);
    }

    static void ShotTo(string name, Vector3 pos, Vector3 look, float fov, int w, int h)
    {
        var camGo = new GameObject("_PestleBinCam");
        var cam = camGo.AddComponent<Camera>();
        cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov; cam.nearClipPlane = 0.02f;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        File.WriteAllBytes(ShotDir + name, tex.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(camGo);
    }
}
