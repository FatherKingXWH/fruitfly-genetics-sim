// -*- coding: utf-8 -*-
// 使用场景原有写实 E63 黄色医疗废物桶：隐藏 E63_Lid，桶内套黄色塑料袋
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Bsl2SceneBin
{
    const string GroupName = "Group_分子标记分析台";
    const string Source = "Lab_BSL2_Model/Visual/E63_InfectiousWasteBin_Yellow";
    const string LogPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_scene_bin.txt";
    const string ShotDir = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件";
    const string MeshPath = "Assets/Scene/Test/Generated/PCR/M_E63_BioBinBag.asset";
    const string MatPath = "Assets/Scene/Test/Generated/PCR/M_E63_BioBinBag.mat";
    static readonly List<string> Logs = new List<string>();
    static void Log(string s) { Logs.Add(s); }
    static void Flush() { File.AppendAllLines(LogPath, Logs, System.Text.Encoding.UTF8); Logs.Clear(); }

    static Bounds BoundsOf(GameObject go)
    {
        var rr = go.GetComponentsInChildren<Renderer>(true)
            .Where(x => x.enabled && x.gameObject.activeInHierarchy).ToArray();
        if (rr.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rr[0].bounds;
        for (int i = 1; i < rr.Length; i++) b.Encapsulate(rr[i].bounds);
        return b;
    }

    static Mesh BuildBagMesh(Mesh src)
    {
        var verts = src.vertices;
        var tris = new List<int>();
        // 合并全部子网格三角形
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var t = src.GetTriangles(s);
            for (int i = 0; i < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                Vector3 va = verts[a], vb = verts[b], vc = verts[c];
                float topY = Mathf.Max(va.y, vb.y, vc.y);
                // 删除桶口顶部封口面，露出桶内
                float ny = Vector3.Cross(vb - va, vc - va).y;
                if (topY > src.bounds.max.y - 0.025f && Mathf.Abs(ny) > 1e-7f && ny > 0f) continue;
                tris.Add(a); tris.Add(c); tris.Add(b);   // 翻转绕序：内壁朝内可见
            }
        }
        float cx = (src.bounds.min.x + src.bounds.max.x) * 0.5f;
        float cz = (src.bounds.min.z + src.bounds.max.z) * 0.5f;
        float top = src.bounds.max.y;
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i];
            bool nearRim = v.y > top - 0.030f;
            float k = nearRim ? 1.040f : 0.952f;   // 内衬贴内壁，桶口外翻搭在桶沿
            v.x = cx + (v.x - cx) * k;
            v.z = cz + (v.z - cz) * k;
            v.y = v.y + (nearRim ? 0.004f : -0.004f);
            verts[i] = v;
        }
        var me = new Mesh();
        me.name = "M_E63_BioBinBag";
        me.indexFormat = tris.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        me.vertices = verts;
        me.triangles = tris.ToArray();
        me.RecalculateNormals();
        me.RecalculateBounds();
        return me;
    }

    [MenuItem("Tools/Art/BSL2/990 Use Scene E63 Bin + Plastic Bag")]
    public static void Run()
    {
        File.WriteAllText(LogPath, "=== SCENE E63 BIN + BAG " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var group = GameObject.Find(GroupName);
        var src = GameObject.Find(Source);
        if (group == null || src == null) { Log("NO GROUP OR SOURCE"); Flush(); return; }
        var srcBody = src.transform.Find("E63_WasteBin");
        if (srcBody == null) { Log("NO E63_WasteBin"); Flush(); return; }

        var old = GameObject.Find(GroupName + "/10-01_垃圾桶");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var bin = UnityEngine.Object.Instantiate(src);
        bin.name = "10-01_垃圾桶";
        bin.transform.SetParent(group.transform, false);
        bin.SetActive(true);
        var target = new Vector3(-3.84f, 0.90f, 3.67f);
        bin.transform.position = target;
        bin.transform.localScale = Vector3.one * 0.50f;  // 原 E63 为地面桶(44cm)，缩到桌面尺寸(22cm)
        bin.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // E63 丝印在局部 +Z，转 180° 朝操作者(-Z)
        var lid = bin.transform.Find("E63_Lid");
        if (lid != null) lid.gameObject.SetActive(false);   // 按要求隐藏 lid
        var body = bin.transform.Find("E63_WasteBin");
        if (body == null) { Log("NO BODY IN COPY"); Flush(); return; }
        var bb = BoundsOf(body.gameObject);
        bin.transform.position += new Vector3(target.x - bb.center.x, 0.90f - bb.min.y, target.z - bb.center.z);
        foreach (var c in bin.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);

        // 黄色塑料袋（由桶自身网格衍生，双面可见内壁）
        var mf = body.GetComponent<MeshFilter>();
        var bagMesh = BuildBagMesh(mf.sharedMesh);
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (existing != null) AssetDatabase.DeleteAsset(MeshPath);
        AssetDatabase.CreateAsset(bagMesh, MeshPath);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, MatPath); }
        mat.SetColor("_BaseColor", new Color(0.98f, 0.76f, 0.06f));
        mat.SetColor("_EmissionColor", Color.black);
        mat.DisableKeyword("_EMISSION");
        mat.SetFloat("_Smoothness", 0.30f);
        mat.SetFloat("_Metallic", 0f);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);   // 双面渲染，内壁可见
        EditorUtility.SetDirty(mat);
        var bagGo = new GameObject("10-01_垃圾桶塑料袋");
        bagGo.transform.SetParent(body, false);
        bagGo.transform.localPosition = Vector3.zero;
        bagGo.transform.localRotation = Quaternion.identity;
        bagGo.transform.localScale = Vector3.one;
        bagGo.AddComponent<MeshFilter>().sharedMesh = bagMesh;
        bagGo.AddComponent<MeshRenderer>().sharedMaterial = mat;

        Log("BIN pos=" + bin.transform.position + " bodyBounds=" + BoundsOf(body.gameObject));
        Log("BAG verts=" + bagMesh.vertexCount + " tris=" + bagMesh.triangles.Length / 3 + " lidHidden=" + (!lid.gameObject.activeSelf));
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Verify();
        SceneView.RepaintAll();
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/991 Shot Scene E63 Bin")]
    public static void Shot()
    {
        ShotTo("scene_bin_open.png", new Vector3(-3.84f, 1.30f, 3.05f), new Vector3(-3.84f, 0.99f, 3.67f), 40f, 1200, 800);
        ShotTo("scene_bin_mortar.png", new Vector3(-3.84f, 1.58f, 2.70f), new Vector3(-3.84f, 0.95f, 3.45f), 48f, 1400, 900);
    }

    static void ShotTo(string file, Vector3 camPos, Vector3 look, float fov, int w, int h)
    {
        var camGo = new GameObject("_ShotCam");
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = fov;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.20f, 0.22f, 0.25f);
        camGo.transform.position = camPos;
        camGo.transform.LookAt(look);
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(ShotDir, file), tex.EncodeToPNG());
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(camGo);
    }

    [MenuItem("Tools/Art/BSL2/992 Verify Scene E63 Bin")]
    public static void Verify()
    {
        var group = GameObject.Find(GroupName);
        var all = new List<KeyValuePair<string, Bounds>>();
        foreach (Transform tr in group.transform)
        {
            if (tr.name.StartsWith("标签_") || tr.name.StartsWith("文字_")) continue;
            var go = tr.gameObject;
            var rr = go.GetComponentsInChildren<Renderer>(true)
                .Where(x => x.enabled && x.gameObject.activeInHierarchy
                    && !x.gameObject.name.StartsWith("管身") && !x.gameObject.name.StartsWith("文字_")).ToArray();
            if (rr.Length == 0) continue;
            var b = rr[0].bounds;
            for (int i = 1; i < rr.Length; i++) b.Encapsulate(rr[i].bounds);
            all.Add(new KeyValuePair<string, Bounds>(go.name, b));
        }
        var e19 = GameObject.Find("E19_Centrifuge_Benchtop_SwingBucket");
        if (e19 != null)
        {
            var rr = e19.GetComponentsInChildren<Renderer>(true).Where(x => x.enabled && x.gameObject.activeInHierarchy).ToArray();
            if (rr.Length > 0) { var b = rr[0].bounds; for (int i = 1; i < rr.Length; i++) b.Encapsulate(rr[i].bounds); all.Add(new KeyValuePair<string, Bounds>(e19.name, b)); }
        }
        int overlaps = 0, outBox = 0;
        var outside = new HashSet<string> { "10-04_微波炉", "10-04_防热手套" };
        foreach (var kv in all)
            if (!outside.Contains(kv.Key) && (kv.Value.min.x < -4.902f || kv.Value.max.x > 1.852f))
            { Log("OUT " + kv.Key); outBox++; }
        for (int i = 0; i < all.Count; i++)
            for (int j = i + 1; j < all.Count; j++)
            {
                var a = all[i].Value; var b = all[j].Value;
                bool expected = (a.min.y < 0.95f && b.min.y < 0.95f)
                    && (((all[i].Key.Contains("管") && all[j].Key.Contains("架")) || (all[j].Key.Contains("管") && all[i].Key.Contains("架")))
                        || (all[i].Key.Contains("研钵") && all[j].Key.Contains("研棒")) || (all[j].Key.Contains("研钵") && all[i].Key.Contains("研棒")));
                float dx = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
                float dz = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);
                if (dx > 0.002f && dz > 0.002f && !expected)
                { Log("OVERLAP " + all[i].Key + " <-> " + all[j].Key + " dx=" + dx.ToString("F3") + " dz=" + dz.ToString("F3")); overlaps++; }
            }
        Log("VERIFY objects=" + all.Count + " overlaps=" + overlaps + " outBox=" + outBox);
        Flush();
    }
}
