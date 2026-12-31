// -*- coding: utf-8 -*-
// 一次性导入「现成资源稍作修改」的盒装一次性研磨棒与铰链临床垃圾桶
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using GeneticsLab;

public static class Bsl2ImportFinal
{
    const string GroupName = "Group_分子标记分析台";
    const string LogPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_import_final.txt";
    const string Base = "Assets/Scene/Test/Models/EndPointPCR";
    const string MatDir = "Assets/Scene/Test/Generated/PCR";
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

    [MenuItem("Tools/Art/BSL2/970 Import Final Ready Assets")]
    public static void Run()
    {
        File.WriteAllText(LogPath, "=== IMPORT FINAL READY ASSETS " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var group = GameObject.Find(GroupName);
        var oldBox = GameObject.Find("Group_分子标记分析台/10-01_一次性研磨棒盒");
        var oldBin = GameObject.Find("Group_分子标记分析台/10-01_垃圾桶");
        if (group == null) { Log("NO GROUP"); Flush(); return; }
        var boxXZ = oldBox != null ? new Vector3(oldBox.transform.position.x, 0.90f, oldBox.transform.position.z)
                                   : new Vector3(-4.70f, 0.90f, 3.70f);
        var binPos = oldBin != null ? oldBin.transform.position : new Vector3(-3.84f, 0.90f, 3.65f);
        // 研磨棒盒比原研钵宽，放在样本管架与垃圾桶之间、前排错开，保证 0 重叠且从左到右顺序成立
        boxXZ = new Vector3(-3.84f, 0.90f, 3.40f);
        if (oldBox != null) UnityEngine.Object.DestroyImmediate(oldBox);
        if (oldBin != null) UnityEngine.Object.DestroyImmediate(oldBin);
        var bad = AssetDatabase.LoadAssetAtPath<Mesh>(MatDir + "/M_E63_WasteBin_Hollow.asset");
        if (bad != null) AssetDatabase.DeleteAsset(MatDir + "/M_E63_WasteBin_Hollow.asset");

        // ---- 1. 现成吸头盒 + 16 支现成 mint.gg CC0 研杵（一次性研磨棒） ----
        var mStick = Lit("M_DisposablePestle", new Color(0.96f, 0.97f, 0.98f), 0.28f);
        var mBoxBase = Lit("M_PestleBox_Base", new Color(0.93f, 0.90f, 0.72f), 0.40f);
        var mBoxDeck = Lit("M_PestleBox_Deck", new Color(0.96f, 0.96f, 0.95f), 0.35f);
        var pfBox = LoadFbx("ReadyPestleBox");
        if (pfBox == null) { Log("NO ReadyPestleBox FBX"); Flush(); return; }
        var box = (GameObject)PrefabUtility.InstantiatePrefab(pfBox);
        box.name = "10-01_一次性研磨棒盒";
        box.transform.SetParent(group.transform, false);
        box.transform.position = boxXZ;
        var bb = BoundsOf(box);
        box.transform.position += new Vector3(boxXZ.x - bb.center.x, 0.90f - bb.min.y, boxXZ.z - bb.center.z);
        int sticks = 0;
        foreach (var r in box.GetComponentsInChildren<Renderer>(true))
        {
            var n = r.gameObject.name;
            Material m = n.StartsWith("Pestle_") ? mStick : (n.Contains("Deck") ? mBoxDeck : mBoxBase);
            r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
            if (n.StartsWith("Pestle_")) { r.gameObject.name = "10-01_一次性研磨棒_" + n.Substring(7); sticks++; }
        }
        StripColliders(box);
        foreach (var t in box.transform.Cast<Transform>().Where(t => t.name == "Plane" || t.name == "Floor").ToArray())
            UnityEngine.Object.DestroyImmediate(t.gameObject);
        Log("BOX pos=" + box.transform.position + " sticks=" + sticks + " bounds=" + BoundsOf(box));

        // ---- 2. 现成 polyfork 临床垃圾桶（自带铰链 lid 节点）改黄 + 警示标 ----
        var texPath = Base + "/Textures/bio_bin_label.png";
        var timp = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (timp != null) { timp.sRGBTexture = true; timp.SaveAndReimport(); }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        var mYellow = Lit("M_BioBin_Yellow", new Color(0.62f, 0.42f, 0.03f), 0.42f);
        var mPedal = Lit("M_BioBin_Pedal", new Color(0.22f, 0.23f, 0.25f), 0.40f);
        var mLabel = Lit("M_BioBin_Label", Color.white, 0.60f, tex);
        var pfBin = LoadFbx("ReadyClinicalBin");
        if (pfBin == null) { Log("NO ReadyClinicalBin FBX"); Flush(); return; }
        var bin = (GameObject)PrefabUtility.InstantiatePrefab(pfBin);
        bin.name = "10-01_垃圾桶";
        bin.transform.SetParent(group.transform, false);
        bin.transform.position = binPos;
        var binB = BoundsOf(bin);
        bin.transform.position += new Vector3(binPos.x - binB.center.x, 0.90f - binB.min.y, binPos.z - binB.center.z);
        foreach (var r in bin.GetComponentsInChildren<Renderer>(true))
        {
            var n = r.gameObject.name;
            Material m = n.Contains("Label") ? mLabel : (n.Contains("Mesh_2") ? mPedal : mYellow);
            r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
        }
        StripColliders(bin);
        foreach (var t in bin.transform.Cast<Transform>().Where(t => t.name == "Plane" || t.name == "Floor").ToArray())
            UnityEngine.Object.DestroyImmediate(t.gameObject);

        // 铰链盖：递归找 lid 节点，自动选向上掀开方向
        var lidT = bin.transform.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => t.name == "lid" || t.name.ToLower().Contains("lid"));
        if (lidT != null)
        {
            var closedWorld = lidT.rotation;
            float bestY = float.NegativeInfinity;
            float bestAng = 100f;
            foreach (float ang in new[] { 100f, -100f })
            {
                lidT.rotation = Quaternion.Euler(ang, 0f, 0f) * closedWorld;
                var lb = BoundsOf(lidT.gameObject);
                if (lb.max.y > bestY) { bestY = lb.max.y; bestAng = ang; }
            }
            var ctrl = bin.AddComponent<BiohazardBinLid>();
            ctrl.lidHinge = lidT;
            ctrl.openAngle = bestAng;
            ctrl.isOpen = true;
            Log("BIN lid=" + lidT.name + " openAngle=" + bestAng + " openMaxY=" + bestY.ToString("F3"));
        }
        else Log("BIN LID NODE NOT FOUND");
        Log("BIN pos=" + bin.transform.position + " bounds=" + BoundsOf(bin));
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/971 Verify Layout")]
    public static void Verify()
    {
        File.WriteAllText(LogPath, "=== VERIFY LAYOUT " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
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
                        || (all[i].Key.Contains("研钵") && all[j].Key.Contains("研杵")) || (all[j].Key.Contains("研钵") && all[i].Key.Contains("研杵")));
                float dx = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
                float dz = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);
                if (dx > 0.002f && dz > 0.002f && !expected)
                { Log("OVERLAP " + all[i].Key + " <-> " + all[j].Key + " dx=" + dx.ToString("F3") + " dz=" + dz.ToString("F3")); overlaps++; }
            }
        Log("RESULT objects=" + all.Count + " overlaps=" + overlaps + " outBox=" + outBox);
        Flush();
    }
}
