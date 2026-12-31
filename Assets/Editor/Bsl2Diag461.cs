using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class Bsl2Diag461
{
    static void L(StringBuilder sb, string s) { sb.AppendLine(s); }

    [MenuItem("Tools/Art/BSL2/461 High Bake Readiness Diagnostic")]
    static void Run()
    {
        var sb = new StringBuilder();
        L(sb, "=== SCENE / TIME ===");
        L(sb, "scene=" + SceneManager.GetActiveScene().path + " playing=" + Application.isPlaying
            + " isRunning=" + Lightmapping.isRunning + " t=" + DateTime.Now.ToString("s"));

        var ls = Lightmapping.lightingSettings;
        L(sb, "=== LIGHTING SETTINGS ===");
        L(sb, "asset=" + (ls != null ? AssetDatabase.GetAssetPath(ls) : "NULL"));
        if (ls != null)
        {
            foreach (var p in typeof(LightingSettings).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!p.CanRead) continue;
                object v = null; try { v = p.GetValue(ls, null); } catch { }
                L(sb, "  " + p.Name + " = " + v);
            }
        }

        L(sb, "=== LIGHTMAPS (runtime) ===");
        var maps = LightmapSettings.lightmaps;
        L(sb, "count=" + (maps == null ? 0 : maps.Length)
            + " mode=" + LightmapSettings.lightmapsMode
            + " probeGIZMOSize=N/A");
        if (maps != null)
        {
            for (int i = 0; i < maps.Length; i++)
            {
                var c = maps[i].lightmapColor;
                var d = maps[i].lightmapDir;
                L(sb, "  [" + i + "] color=" + (c == null ? "null" : c.name + " " + c.width + "x" + c.height + " " + c.format)
                    + " dir=" + (d == null ? "none" : d.name + " " + d.width + "x" + d.height));
            }
        }

        L(sb, "=== LIGHTS ===");
        int lb = 0, lr = 0, lm = 0;
        foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
        {
            if (!l.gameObject.activeInHierarchy) continue;
            if (l.type == LightType.Directional) lb++;
            else if (l.type == LightType.Point) lb++;
            else if (l.type == LightType.Spot) lb++;
            else if (l.type == LightType.Area) lb++;
            if (l.lightmapBakeType == LightmapBakeType.Baked) lb++;
            else if (l.lightmapBakeType == LightmapBakeType.Mixed) lm++;
            else lr++;
            L(sb, "  " + l.name + " type=" + l.type + " mode=" + l.lightmapBakeType
                + " intensity=" + l.intensity.ToString("F3") + " color=" + l.color
                + " range=" + l.range.ToString("F2") + " shadows=" + l.shadows);
        }
        L(sb, "  bakeType counts: baked=" + lb + " mixed=" + lm + " realtime=" + lr);

        L(sb, "=== MESH RENDERERS ===");
        int total = 0, lmOn = 0, lmOff = 0, noUV2 = 0, noScale = 0, contribGI = 0;
        var lmIdx = new Dictionary<int, int>();
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
        {
            if (!r.gameObject.activeInHierarchy) continue;
            total++;
            if (r.lightmapIndex >= 0) { lmOn++; if (!lmIdx.ContainsKey(r.lightmapIndex)) lmIdx[r.lightmapIndex] = 0; lmIdx[r.lightmapIndex]++; }
            else lmOff++;
            var mf = r.GetComponent<MeshFilter>();
            var mesh = mf != null ? mf.sharedMesh : null;
            if (mesh != null && mesh.uv2 == null && mesh.uv3 == null) noUV2++;
            if (r.lightmapScaleOffset == new Vector4(1, 1, 0, 0)) noScale++;
            if (r.lightProbeUsage != LightProbeUsage.Off) contribGI++;
        }
        L(sb, "  total=" + total + " lmOn=" + lmOn + " lmOff=" + lmOff + " noUV2=" + noUV2
            + " scaleIdentity=" + noScale + " probesOn=" + contribGI);
        foreach (var kv in lmIdx) L(sb, "  lm[" + kv.Key + "] = " + kv.Value + " renderers");

        L(sb, "=== POST PROCESS / REFLECTION ===");
        foreach (var v in UnityEngine.Object.FindObjectsOfType<Volume>(true))
            L(sb, "  Volume " + v.name + " sharedProfile=" + (v.sharedProfile != null ? v.sharedProfile.name : "NULL") + " weight=" + v.weight);
        foreach (var rp in UnityEngine.Object.FindObjectsOfType<ReflectionProbe>(true))
            L(sb, "  Probe " + rp.name + " mode=" + rp.mode + " intensity=" + rp.intensity + " size=" + rp.size + " res=" + rp.resolution);

        string outPath = @"D:\WorkBuddyProjects\虚仿-遗传学实验虚拟仿真实验\建模\过程文件\lab_models\work\bsl2_diag461.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Diag461] written " + outPath);
    }
}
