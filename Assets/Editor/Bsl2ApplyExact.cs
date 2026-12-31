// -*- coding: utf-8 -*-
// 导入按商品图 1:1 量取轮廓的蓝色一次性研磨棒盒 + 封底瓷研钵
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Bsl2ApplyExact
{
    const string GroupName = "Group_分子标记分析台";
    const string LogPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply_exact.txt";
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

    [MenuItem("Tools/Art/BSL2/995 Apply Exact Pestles & Sealed Mortar")]
    public static void Run()
    {
        File.WriteAllText(LogPath, "=== APPLY EXACT PESTLES & SEALED MORTAR " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var group = GameObject.Find(GroupName);
        if (group == null) { Log("NO GROUP"); Flush(); return; }
        var oldBox = GameObject.Find(GroupName + "/10-01_一次性研磨棒盒");
        var boxPos = oldBox != null ? new Vector3(oldBox.transform.position.x, 0.90f, oldBox.transform.position.z)
                                    : new Vector3(-3.84f, 0.90f, 3.40f);

        // 强制重导封底 MortarBowl，场景网格引用自动更新
        LoadFbx("MortarBowl");
        var mortar = GameObject.Find(GroupName + "/10-01_瓷研钵");
        if (mortar != null)
        {
            var mf = mortar.GetComponentInChildren<MeshFilter>();
            var texM = AssetDatabase.LoadAssetAtPath<Texture2D>(Base + "/Textures/MortarPestle_CC0/mortar_diffuse.png");
            var mMortar = Lit("M_MortarBowl_Final", Color.white, 0.45f, texM);
            if (mMortar.HasProperty("_Cull")) mMortar.SetFloat("_Cull", 0f);   // 双面：碗底封口朝下也能从碗内看到
            foreach (var r in mortar.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Enumerable.Repeat(mMortar, r.sharedMaterials.Length).ToArray();
            Log("MORTAR mesh=" + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "NULL")
                + " tris=" + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0));
        }

        // 替换研磨棒盒
        if (oldBox != null) UnityEngine.Object.DestroyImmediate(oldBox);
        var mBlue = Lit("M_DisposablePestle_Blue", new Color(0.03f, 0.48f, 0.92f), 0.26f);
        var mBase = Lit("M_PestleBox_Base", new Color(0.93f, 0.90f, 0.72f), 0.40f);
        var mDeck = Lit("M_PestleBox_Deck", new Color(0.96f, 0.96f, 0.95f), 0.35f);
        var pf = LoadFbx("ReadyPestleBox");
        if (pf == null) { Log("NO ReadyPestleBox"); Flush(); return; }
        var box = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        box.name = "10-01_一次性研磨棒盒";
        box.transform.SetParent(group.transform, false);
        box.transform.position = boxPos;
        var bb = BoundsOf(box);
        box.transform.position += new Vector3(boxPos.x - bb.center.x, 0.90f - bb.min.y, boxPos.z - bb.center.z);
        int sticks = 0;
        foreach (var r in box.GetComponentsInChildren<Renderer>(true))
        {
            var n = r.gameObject.name;
            Material m = n.StartsWith("Pestle_") ? mBlue : (n.Contains("Deck") ? mDeck : mBase);
            r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
            if (n.StartsWith("Pestle_")) { r.gameObject.name = "10-01_一次性研磨棒_" + n.Substring(7); sticks++; }
        }
        // Blender +Y 掀开的盒盖经 FBX 转换落到 Unity 前方遮挡孔板，绕 Y 180° 翻到后方
        var lidOpen = box.transform.Find("asset_root/render/Lid_Open");
        if (lidOpen != null) lidOpen.localRotation = Quaternion.Euler(0f, 180f, 0f);
        foreach (var c in box.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        foreach (var t in box.transform.Cast<Transform>().Where(t => t.name == "Plane" || t.name == "Floor").ToArray())
            UnityEngine.Object.DestroyImmediate(t.gameObject);
        Log("BOX pos=" + box.transform.position + " sticks=" + sticks + " bounds=" + BoundsOf(box));

        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Bsl2SceneBin.Verify();
        SceneView.RepaintAll();
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/996 Shot Exact Pestles")]
    public static void Shot()
    {
        ShotTo("exact_pestles.png", new Vector3(-3.84f, 1.42f, 3.00f), new Vector3(-3.84f, 0.95f, 3.41f), 42f, 1200, 800);
        ShotTo("exact_mortar_bottom.png", new Vector3(-3.84f, 1.22f, 3.02f), new Vector3(-3.84f, 0.94f, 3.27f), 36f, 1000, 700);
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
}
