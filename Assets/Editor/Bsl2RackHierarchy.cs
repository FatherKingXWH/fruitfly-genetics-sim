// -*- coding: utf-8 -*-
// 按用户示范统一管架层级：管架 -> 标签 -> 文字；管架 -> 所属管；并翻转放反的管架
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Bsl2RackHierarchy
{
    const string GroupName = "Group_分子标记分析台";
    const string LogPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_rack_hierarchy.txt";
    const string ShotDir = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/";
    const float RedMinX = -4.90f, RedMaxX = 1.85f;
    static readonly List<string> Logs = new List<string>();
    static void Log(string s) { Logs.Add(s); }

    class RackDef
    {
        public string Rack, Label, Text;
        public string[] Tubes;
        public RackDef(string rack, string label, string text, params string[] tubes)
        { Rack = rack; Label = label; Text = text; Tubes = tubes; }
    }

    static List<RackDef> Defs()
    {
        var sampleCodes = new[] { "P-L01", "P-S01", "F1-01", "F2-01", "TC-991" };
        return new List<RackDef>
        {
            new RackDef("10-01_样本管架", "标签_样本管架 1.5mL", "文字_样本管架 1.5mL",
                "10-01_样本管", "10-02_样本管", "10-03_样本管", "10-04_样本管", "10-05_样本管",
                "10-01_裂解液管", "10-01_DNA收集管"),
            new RackDef("10-01_试剂管架", "标签_试剂管架 1.5mL", "文字_试剂管架 1.5mL",
                "10-02_DNA模板管", "10-02_引物管", "10-02_反应液管"),
            new RackDef("10-01_Marker管架", "标签_Marker管架", "文字_Marker管架",
                "10-04_DNA_Marker管", "10-04_上样染料管"),
            new RackDef("10-02_PCR管架", "标签_PCR管架 0.2mL", "文字_PCR管架 0.2mL",
                new[] { "10-02_PCR单管" }.Concat(Enumerable.Range(1, 15).Select(i => "10-02_PCR体系管_" + i.ToString("D2"))).ToArray()),
            new RackDef("10-02_DNA产物交接架", null, null,
                sampleCodes.Select(c => "10-02_DNA产物管_" + c).ToArray()),
        };
    }

    static GameObject Find(string name) => GameObject.Find(name);

    static Bounds BoundsOf(GameObject go)
    {
        var rr = go.GetComponentsInChildren<Renderer>(true)
            .Where(x => x.enabled && x.gameObject.activeInHierarchy
                && !x.gameObject.name.StartsWith("管身")
                && !x.gameObject.name.StartsWith("文字_")).ToArray();
        if (rr.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rr[0].bounds;
        for (int i = 1; i < rr.Length; i++) b.Encapsulate(rr[i].bounds);
        return b;
    }

    static void UprightTubeCodeLabels(Transform tube)
    {
        foreach (Transform child in tube)
        {
            if (!child.name.StartsWith("管身白标_") && !child.name.StartsWith("管身编号_")) continue;
            // 管随架旋转 180° 后，抵消父旋转并把弧面标签换到朝操作者(-Z)的一侧
            child.localRotation = Quaternion.Inverse(tube.rotation);
            var lp = child.localPosition;
            child.localPosition = new Vector3(-lp.x, lp.y, -lp.z);
        }
    }

    [MenuItem("Tools/Art/BSL2/940 Fix Rack Hierarchy & Flip")]
    public static void Fix()
    {
        File.WriteAllText(LogPath, "=== FIX RACK HIERARCHY & FLIP " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var group = Find(GroupName);
        if (group == null) { Log("NO GROUP"); Flush(); return; }

        foreach (var d in Defs())
        {
            var rack = Find(d.Rack);
            if (rack == null) { Log("MISSING RACK " + d.Rack); continue; }

            // 1) 先把标签/文字/管全部挂成父子（保持世界位置不变）
            GameObject label = d.Label != null ? Find(d.Label) : null;
            GameObject text = d.Text != null ? Find(d.Text) : null;
            if (label != null)
            {
                label.transform.SetParent(rack.transform, true);
                if (text != null) text.transform.SetParent(label.transform, true);
                Log("HIER " + rack.name + " -> " + label.name + " -> " + text.name);
            }
            var tubes = new List<GameObject>();
            foreach (var tn in d.Tubes)
            {
                var t = Find(tn);
                if (t == null) { Log("MISSING TUBE " + tn); continue; }
                t.transform.SetParent(rack.transform, true);
                tubes.Add(t);
            }
            Log("HIER " + rack.name + " tubes=" + tubes.Count);

            // 2) 翻转放反的管架 180°（管作为子对象随架绕中心转，仍插在原孔位）
            var oldRot = rack.transform.localRotation;
            rack.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * oldRot;
            Log("FLIP " + rack.name + " rot " + oldRot.eulerAngles + " -> " + rack.transform.localRotation.eulerAngles);

            // 3) 标签回到管架新前方并正向居中，文字随标签保持正向
            if (label != null)
            {
                var rb = BoundsOf(rack);
                var lr = label.GetComponent<Renderer>();
                float plateD = lr != null ? lr.bounds.size.z : 0.026f;
                label.transform.localRotation = Quaternion.Inverse(rack.transform.rotation);
                label.transform.position = new Vector3(rb.center.x, 0.903f + 0.001f, rb.min.z - 0.010f - plateD * 0.5f);
                if (text != null)
                    Log("LABEL " + label.name + " centerErr=" + Mathf.Abs(label.transform.position.x - rb.center.x).ToString("F5")
                        + " textParent=" + (text.transform.parent == label.transform));
            }

            // 4) 管身编号白标保持正向朝操作者
            foreach (var t in tubes) UprightTubeCodeLabels(t.transform);
        }

        // 研钵->研杵 父子核验
        var mortar = Find("10-01_瓷研钵");
        var pestle = Find("10-01_研杵");
        if (mortar != null && pestle != null)
            Log("MORTAR HIER ok=" + (pestle.transform.parent == mortar.transform));

        // 全局重叠 / 越界 / 管架归属校验
        var all = new List<KeyValuePair<string, Bounds>>();
        foreach (Transform tr in group.transform)
        {
            if (tr.name.StartsWith("标签_") || tr.name.StartsWith("文字_")) continue;
            var go = tr.gameObject;
            var rr = go.GetComponentsInChildren<Renderer>(true)
                .Where(x => x.enabled && x.gameObject.activeInHierarchy
                    && !x.gameObject.name.StartsWith("管身") && !x.gameObject.name.StartsWith("文字_")).ToArray();
            if (rr.Length == 0) continue;
            var bb = rr[0].bounds;
            for (int i = 1; i < rr.Length; i++) bb.Encapsulate(rr[i].bounds);
            all.Add(new KeyValuePair<string, Bounds>(go.name, bb));
        }
        var e19 = Find("E19_Centrifuge_Benchtop_SwingBucket");
        if (e19 != null) all.Add(new KeyValuePair<string, Bounds>(e19.name, BoundsOf(e19)));

        int overlaps = 0, outOfBox = 0;
        var outsideAllowed = new HashSet<string> { "10-04_微波炉", "10-04_防热手套" };
        foreach (var kv in all)
        {
            if (!outsideAllowed.Contains(kv.Key)
                && (kv.Value.min.x < RedMinX - 0.002f || kv.Value.max.x > RedMaxX + 0.002f))
            {
                Log("OUT OF RED BOX " + kv.Key);
                outOfBox++;
            }
        }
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
                {
                    Log("OVERLAP " + all[i].Key + " <-> " + all[j].Key + " dx=" + dx.ToString("F3") + " dz=" + dz.ToString("F3"));
                    overlaps++;
                }
            }
        Log("RESULT objects=" + all.Count + " overlaps=" + overlaps + " outOfBox=" + outOfBox);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/942 Fix Loose Tube & Overlap")]
    public static void FixLoose()
    {
        File.WriteAllText(LogPath, "=== FIX LOOSE TUBE & OVERLAP " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var rack = Find("10-01_样本管架");
        var lysisTube = Find("10-01_裂解液管");
        var refTube = Find("10-01_样本管");
        if (rack != null && lysisTube != null && refTube != null)
        {
            var lp = refTube.transform.localPosition;
            lysisTube.transform.SetParent(rack.transform, true);
            lysisTube.transform.localPosition = new Vector3(-0.048f, lp.y, -0.008f);
            lysisTube.transform.localRotation = refTube.transform.localRotation;
            Log("LYTUBE -> " + lysisTube.transform.localPosition);
        }
        var prod = Find("10-02_DNA产物交接架");
        if (prod != null)
        {
            prod.transform.position = new Vector3(prod.transform.position.x - 0.030f, prod.transform.position.y, 3.78f);
            Log("PROD RACK pos=" + prod.transform.position);
        }
        var group = Find(GroupName);
        var all = new List<KeyValuePair<string, Bounds>>();
        foreach (Transform tr in group.transform)
        {
            if (tr.name.StartsWith("标签_") || tr.name.StartsWith("文字_")) continue;
            var go = tr.gameObject;
            var rr = go.GetComponentsInChildren<Renderer>(true)
                .Where(x => x.enabled && x.gameObject.activeInHierarchy
                    && !x.gameObject.name.StartsWith("管身") && !x.gameObject.name.StartsWith("文字_")).ToArray();
            if (rr.Length == 0) continue;
            var bb = rr[0].bounds;
            for (int i = 1; i < rr.Length; i++) bb.Encapsulate(rr[i].bounds);
            all.Add(new KeyValuePair<string, Bounds>(go.name, bb));
        }
        var e19 = Find("E19_Centrifuge_Benchtop_SwingBucket");
        if (e19 != null) all.Add(new KeyValuePair<string, Bounds>(e19.name, BoundsOf(e19)));
        int overlaps = 0;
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
        Log("RESULT objects=" + all.Count + " overlaps=" + overlaps);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/941 Shot Rack Hierarchy")]
    public static void Shot()
    {
        var rack = Find("10-01_样本管架");
        float cx = rack != null ? rack.transform.position.x : -3.8f;
        Shot("rack_hierarchy_close.png", new Vector3(cx, 1.15f, 2.72f), new Vector3(cx, 0.93f, 3.42f), 34f, 1400, 800);
        Shot("rack_hierarchy_top.png", new Vector3(-1.52f, 2.72f, 1.10f), new Vector3(-1.52f, 0.90f, 3.55f), 66f, 2200, 900);
    }

    static void ShotTo(string name, Vector3 pos, Vector3 look, float fov, int w, int h)
    {
        var camGo = new GameObject("_RackHierCam");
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
    static void Shot(string name, Vector3 pos, Vector3 look, float fov, int w, int h) => ShotTo(name, pos, look, fov, w, h);
    static void Flush() { File.AppendAllLines(LogPath, Logs, System.Text.Encoding.UTF8); Logs.Clear(); }
}
