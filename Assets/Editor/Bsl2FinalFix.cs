// -*- coding: utf-8 -*-
// 恢复写实瓷研钵 + 替换为现成写实黄色开盖生物危害垃圾桶（带内袋）
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using GeneticsLab;

public static class Bsl2FinalFix
{
    const string GroupName = "Group_分子标记分析台";
    const string LogPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_final_fix.txt";
    const string Base = "Assets/Scene/Test/Models/EndPointPCR";
    const string MatDir = "Assets/Scene/Test/Generated/PCR";
    const string ShotDir = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件";
    static readonly List<string> Logs = new List<string>();
    static void Log(string s) { Logs.Add(s); }
    static void Flush() { File.AppendAllLines(LogPath, Logs, System.Text.Encoding.UTF8); Logs.Clear(); }

    static Material Lit(string name, Color col, float smooth, Texture2D tex = null)
    {
        var p = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
        m.SetColor("_BaseColor", tex != null ? Color.white : col);
        m.SetColor("_EmissionColor", Color.black);
        m.DisableKeyword("_EMISSION");
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        else if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rr = go.GetComponentsInChildren<Renderer>(true)
            .Where(x => x.enabled && x.gameObject.activeInHierarchy).ToArray();
        if (rr.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rr[0].bounds;
        for (int i = 1; i < rr.Length; i++) b.Encapsulate(rr[i].bounds);
        return b;
    }

    static GameObject LoadFbx(string name)
    {
        var path = Base + "/" + name + ".fbx";
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp != null && imp.materialImportMode != ModelImporterMaterialImportMode.None)
        { imp.materialImportMode = ModelImporterMaterialImportMode.None; imp.SaveAndReimport(); }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    static void StripColliders(GameObject go)
    {
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    }

    static void KillHelpers(GameObject go)
    {
        foreach (var t in go.transform.Cast<Transform>().ToArray())
        {
            var n = t.name.ToLower();
            if (n == "floor" || n == "plane" || n == "cam" || n == "camera" || n == "tgt" || n == "target" || n == "l" || n == "light")
                UnityEngine.Object.DestroyImmediate(t.gameObject);
        }
    }

    [MenuItem("Tools/Art/BSL2/980 Restore Mortar & Yellow Bio Bin")]
    public static void Run()
    {
        File.WriteAllText(LogPath, "=== FINAL FIX " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var group = GameObject.Find(GroupName);
        if (group == null) { Log("NO GROUP"); Flush(); return; }

        // ---- 1. 恢复写实瓷研钵（现成 MortarBowl.fbx + 瓷釉贴图，实心底） ----
        var oldMortar = GameObject.Find(GroupName + "/10-01_瓷研钵");
        if (oldMortar != null) UnityEngine.Object.DestroyImmediate(oldMortar);
        var texM = AssetImporter.GetAtPath(Base + "/Textures/MortarPestle_CC0/mortar_diffuse.png") as TextureImporter;
        if (texM != null) { texM.sRGBTexture = true; texM.SaveAndReimport(); }
        var diffM = AssetDatabase.LoadAssetAtPath<Texture2D>(Base + "/Textures/MortarPestle_CC0/mortar_diffuse.png");
        var mMortar = Lit("M_MortarBowl_Final", Color.white, 0.45f, diffM);
        var pfMortar = LoadFbx("MortarBowl");
        if (pfMortar == null) { Log("NO MortarBowl FBX"); Flush(); return; }
        var mortar = (GameObject)PrefabUtility.InstantiatePrefab(pfMortar);
        mortar.name = "10-01_瓷研钵";
        mortar.transform.SetParent(group.transform, false);
        var mPos = new Vector3(-3.84f, 0.90f, 3.27f);   // 研磨棒盒前排同工位，避开垃圾桶/样本架
        mortar.transform.position = mPos;
        var mb = BoundsOf(mortar);
        mortar.transform.position += new Vector3(mPos.x - mb.center.x, 0.90f - mb.min.y, mPos.z - mb.center.z);
        foreach (var r in mortar.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterials = Enumerable.Repeat(mMortar, r.sharedMaterials.Length).ToArray();
        StripColliders(mortar);
        Log("MORTAR pos=" + mortar.transform.position + " bounds=" + BoundsOf(mortar));

        // ---- 2. 替换为现成写实黄色开盖垃圾桶（mint.gg CC0 19k 面 + 铰链盖 + 内袋） ----
        var oldBin = GameObject.Find(GroupName + "/10-01_垃圾桶");
        var binPos = new Vector3(-3.84f, 0.90f, 3.67f);   // 固定工位，避免沿用上次对齐后的原点高度
        if (oldBin != null) UnityEngine.Object.DestroyImmediate(oldBin);
        var texPath = Base + "/Textures/bio_bin_yellow_basecolor.png";
        var timp = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (timp != null) { timp.sRGBTexture = true; timp.SaveAndReimport(); }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        var mYellow = Lit("M_BioBin_YellowTex", Color.white, 0.42f, tex);
        var mInner = Lit("M_BioBin_InnerDark", new Color(0.35f, 0.28f, 0.12f), 0.55f);
        var mBag = Lit("M_BiohazardBag", new Color(1.0f, 0.82f, 0.14f), 0.22f);
        var pfBin = LoadFbx("ReadyBioBin_Yellow");
        if (pfBin == null) { Log("NO ReadyBioBin_Yellow FBX"); Flush(); return; }
        var bin = (GameObject)PrefabUtility.InstantiatePrefab(pfBin);
        bin.name = "10-01_垃圾桶";
        bin.transform.SetParent(group.transform, false);
        bin.transform.position = binPos;
        bin.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);  // 生物危害标志/脚踏朝操作者(-Z)，铰链朝后(+Z)
        KillHelpers(bin);
        StripColliders(bin);
        var bb = BoundsOf(bin);
        bin.transform.position += new Vector3(binPos.x - bb.center.x, 0.90f - bb.min.y, binPos.z - bb.center.z);
        int bagCount = 0, lidCount = 0;
        foreach (var r in bin.GetComponentsInChildren<Renderer>(true))
        {
            var n = r.gameObject.name;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var mn = mats[i] != null ? mats[i].name : "";
                if (n.Contains("Bag") || mn.Contains("Bag")) { mats[i] = mBag; bagCount++; }
                else if (mn.Contains("InnerDark")) mats[i] = mInner;
                else mats[i] = mYellow;
            }
            r.sharedMaterials = mats;   // sharedMaterials 是副本，必须整体写回
            if (n.Contains("Lid") && !n.Contains("Hinge")) lidCount++;
        }
        // 铰链：LidHinge 位于桶口后沿，自动选向上掀开角度
        var hinge = bin.transform.Cast<Transform>().FirstOrDefault(t => t.name.Contains("LidHinge"));
        float openAng = 82f;   // Blender 后沿铰链 +82° -> Unity 绕 +X 向上向后掀开
        if (hinge != null)
        {
            var closed = hinge.localRotation;   // FBX 已按合盖态导出
            hinge.localRotation = closed;       // 保存态合盖，运行时 SetOpen(true) 掀开
            var ctrl = bin.AddComponent<BiohazardBinLid>();
            ctrl.lidHinge = hinge;
            ctrl.openAngle = openAng;
            ctrl.isOpen = false;
            Log("HINGE=" + hinge.name + " pos=" + hinge.localPosition + " openAngle=" + openAng);
        }
        else Log("HINGE NOT FOUND");
        Log("BIN pos=" + bin.transform.position + " bounds=" + BoundsOf(bin) + " bagSlots=" + bagCount + " lids=" + lidCount);

        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Verify();
        SceneView.RepaintAll();
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/981 Shot Final Fix")]
    public static void Shot()
    {
        var bin = GameObject.Find(GroupName + "/10-01_垃圾桶");
        var ctrl = bin != null ? bin.GetComponent<BiohazardBinLid>() : null;
        if (ctrl != null) ctrl.SetOpen(true);
        ShotTo("final_fix_bin_open.png", new Vector3(-3.84f, 1.22f, 3.10f), new Vector3(-3.84f, 0.98f, 3.62f), 36f, 1200, 800);
        ShotTo("final_fix_mortar_bin.png", new Vector3(-3.84f, 1.50f, 2.85f), new Vector3(-3.84f, 0.93f, 3.48f), 46f, 1400, 900);
        if (ctrl != null) ctrl.SetOpen(false);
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

    [MenuItem("Tools/Art/BSL2/982 Verify Final Fix")]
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
        if (e19 != null) all.Add(new KeyValuePair<string, Bounds>(e19.name, BoundsOf(e19)));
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
