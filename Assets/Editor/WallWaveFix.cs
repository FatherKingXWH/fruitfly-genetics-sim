using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WallWaveFix
{
    static StringBuilder SB;
    static string LogPath
    {
        get { return Path.Combine(Application.dataPath, "../Temp/wallwave_log.txt"); }
    }
    static void L(string s) { SB.AppendLine(s); }
    static void Flush()
    {
        try { File.WriteAllText(LogPath, SB.ToString(), new UTF8Encoding(false)); } catch { }
        Debug.Log("[WallWave]\n" + SB);
    }

    [MenuItem("Tools/Optimization/BSL2/60 Audit Wall Surfaces")]
    public static void Audit()
    {
        SB = new StringBuilder();
        try
        {
            var scene = SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            var layerHist = new Dictionary<int, int>();
            foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>())
            {
                if (r == null || !r.gameObject.scene.IsValid()) continue;
                if (!r.gameObject.activeInHierarchy || !r.enabled) continue;
                int l = r.gameObject.layer;
                layerHist[l] = layerHist.TryGetValue(l, out var c) ? c + 1 : 1;
                string nm = r.gameObject.name;
                string full = r.transform.root == null ? nm : GetPath(r.transform);
                bool show = nm.Contains("Wall") || nm.Contains("Ceil") || nm.Contains("Cove") || nm.Contains("Fittings") || nm.Contains("Shell");
                if (!show) continue;
                string mats = "";
                foreach (var m in r.sharedMaterials) mats += (m != null ? m.name : "null") + ",";
                var b = r.bounds;
                L(full + " | layer=" + l + " | LM=" + r.lightmapIndex + " | receiveGI=" + r.receiveGI
                    + " | boundsC=" + b.center.ToString("F1") + " size=" + b.size.ToString("F2")
                    + " | mats=" + mats);
            }
            L("---- layer histogram (active renderers) ----");
            foreach (var kv in layerHist) L("layer " + kv.Key + ": " + kv.Value);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    static void Toggle(string path)
    {
        SB = new StringBuilder();
        try
        {
            var go = GameObject.Find(path);
            if (go == null) { L("not found: " + path); Flush(); return; }
            go.SetActive(!go.activeSelf);
            L(path + " -> active=" + go.activeSelf);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Optimization/BSL2/61 Toggle Shell_Walls Active")]
    public static void ToggleShellWalls() { Toggle("Lab_BSL2_Model/Visual/Shell/Shell_Walls"); }

    [MenuItem("Tools/Optimization/BSL2/62 Toggle Lab_Fittings Active")]
    public static void ToggleLabFittings() { Toggle("Lab_BSL2_Model/Visual/Lab/Lab_Fittings"); }

    [MenuItem("Tools/Optimization/BSL2/63 Toggle Shell_Ceiling Active")]
    public static void ToggleShellCeiling() { Toggle("Lab_BSL2_Model/Visual/Shell/Shell_Ceiling"); }

    [MenuItem("Tools/Optimization/BSL2/64 Toggle Shell_Coves Active")]
    public static void ToggleShellCoves() { Toggle("Lab_BSL2_Model/Visual/Shell/Shell_Coves"); }

    [MenuItem("Tools/Optimization/BSL2/66 Log Lightmap Texture Stats")]
    public static void LogLightmapStats()
    {
        SB = new StringBuilder();
        try
        {
            var maps = LightmapSettings.lightmaps;
            L("lightmaps=" + maps.Length);
            for (int i = 0; i < maps.Length; i++)
            {
                var t = maps[i].lightmapColor;
                if (t == null) { L("LM" + i + " null"); continue; }
                string pth = AssetDatabase.GetAssetPath(t);
                var px = t.GetPixels();
                float mx = 0, sum = 0; int cnt = 0;
                for (int k = 0; k < px.Length; k += 97)
                {
                    float l = px[k].r * 0.2126f + px[k].g * 0.7152f + px[k].b * 0.0722f;
                    if (l > mx) mx = l;
                    sum += l; cnt++;
                }
                L("LM" + i + " " + t.name + " " + t.width + "x" + t.height + " fmt=" + t.format + " path=" + pth
                    + " sampleMean=" + (sum / cnt).ToString("F3") + " sampleMax=" + mx.ToString("F3"));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Optimization/BSL2/65 List Lightmap Usage")]
    public static void ListLightmapUsage()
    {
        SB = new StringBuilder();
        try
        {
            var byLm = new Dictionary<int, List<string>>();
            foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>())
            {
                if (r == null || !r.gameObject.scene.IsValid() || !r.gameObject.activeInHierarchy || !r.enabled) continue;
                int lm = r.lightmapIndex;
                if (!byLm.ContainsKey(lm)) byLm[lm] = new List<string>();
                byLm[lm].Add(r.name + "(" + r.sharedMaterials.Length + "m)");
            }
            foreach (var kv in byLm)
            {
                int n = Math.Min(40, kv.Value.Count);
                L("LM#" + kv.Key + " count=" + kv.Value.Count + " : " + string.Join(", ", kv.Value.GetRange(0, n)));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    static string GetPath(Transform tr)
    {
        var parts = new List<string>();
        var t = tr;
        int guard = 0;
        while (t != null && guard++ < 8)
        {
            parts.Add(t.name);
            t = t.parent;
        }
        parts.Reverse();
        return string.Join("/", parts);
    }
}
