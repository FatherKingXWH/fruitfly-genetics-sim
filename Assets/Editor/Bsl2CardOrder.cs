// -*- coding: utf-8 -*-
// 按《分子标记分析_流程图.drawio》卡片步骤从左到右重排 3D 模型
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Bsl2CardOrder
{
    const string GroupName = "Group_分子标记分析台";
    const string LogPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_card_order.txt";
    const string ShotDir = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/";
    const float RedMinX = -4.90f;
    const float RedMaxX = 1.85f;
    const float Gap = 0.025f;
    static readonly List<string> LogLines = new List<string>();

    static void Log(string s) { LogLines.Add(s); }

    class Station
    {
        public string Card;
        public string[] Members;
        public Station(string card, params string[] members) { Card = card; Members = members; }
    }

    // 严格按流程图卡片首次出现的 3D 对象顺序；辅助器材就近放在对应步骤内
    static List<Station> Stations()
    {
        var pcrTubes = Enumerable.Range(1, 15).Select(i => "10-02_PCR体系管_" + i.ToString("D2")).ToArray();
        var prodTubes = new[] { "P-L01", "P-S01", "F1-01", "F2-01", "TC-991" }
            .Select(c => "10-02_DNA产物管_" + c).ToArray();
        var list = new List<Station>
        {
            new Station("P31.1 选样绑定",
                "10-01_样本管架", "10-01_样本管", "10-02_样本管", "10-03_样本管", "10-04_样本管", "10-05_样本管",
                "10-01_DNA收集管", "标签_样本管架 1.5mL", "文字_样本管架 1.5mL"),
            new Station("P31.2b 研磨组织",
                "10-01_瓷研钵", "10-01_研杵"),
            new Station("P31.2c 加入裂解液",
                "10-01_裂解液瓶"),
            new Station("P32.1a/b 离心分离（卡片 E21，按用户定为 E19 开盖机）",
                "E19_Centrifuge_Benchtop_SwingBucket"),
            new Station("P33.1a/P33.2a 模板管与引物管",
                "10-01_试剂管架", "10-02_DNA模板管", "10-02_引物管", "10-02_反应液管",
                "标签_试剂管架 1.5mL", "文字_试剂管架 1.5mL"),
            new Station("P31.2c/P33 移液辅助 P200",
                "10-01_移液器P200", "10-01_吸头盒200"),
            new Station("P33.2b PCR 体系配制",
                new[] { "10-02_PCR管架", "10-02_PCR单管", "标签_PCR管架 0.2mL", "文字_PCR管架 0.2mL" }
                    .Concat(pcrTubes).ToArray()),
            new Station("P33.2b 移液辅助 P20",
                "10-02_移液器P20", "10-02_吸头盒20", "10-02_PCR试剂盒"),
            new Station("P34.1a/b PCR 仪",
                "10-03_PCR仪"),
            new Station("P35.1a 手动制胶支路",
                "10-04_琼脂糖粉瓶", "10-04_TAE缓冲液1L", "10-04_量筒500mL", "10-04_锥形瓶250mL", "10-04_称量舟与药匙"),
            new Station("P35.1b 制胶成孔",
                "10-04_制胶套件"),
            new Station("P35.1c 加入染色剂",
                "10-04_DNA染色剂滴瓶"),
            new Station("P35.2a/b 凝胶装入电泳槽",
                "10-04_电泳槽"),
            new Station("P36.1a Marker 上样",
                "10-01_Marker管架", "10-04_DNA_Marker管", "10-04_上样染料管",
                "标签_Marker管架", "文字_Marker管架"),
            new Station("P36.2a PCR 产物上样",
                new[] { "10-02_DNA产物交接架" }.Concat(prodTubes).ToArray()),
            new Station("P37.2a 电泳电源",
                "10-04_电泳电源"),
            new Station("P37.2b 凝胶成像仪",
                "10-04_凝胶成像仪"),
        };
        return list;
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

    [MenuItem("Tools/Art/BSL2/930 Reorder By Flow Cards")]
    public static void Reorder()
    {
        File.WriteAllText(LogPath, "=== REORDER BY FLOW CARDS " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var group = GameObject.Find(GroupName);
        if (group == null) { Log("NO GROUP"); Flush(); return; }

        // 研杵挂在研钵子层级下，先按 926 原始相对偏移复位，避免叠加平移误差
        var mortar = GameObject.Find("10-01_瓷研钵");
        var pestle = GameObject.Find("10-01_研杵");
        if (mortar != null && pestle != null)
        {
            pestle.transform.position = mortar.transform.position + new Vector3(0f, 0.01848f, 0.01506f);
            Log("PESTLE RESET local=" + pestle.transform.localPosition);
        }

        var stations = Stations();
        var resolved = new List<(Station St, List<GameObject> Objs, float CurCx, float Width)>();
        foreach (var st in stations)
        {
            var objs = new List<GameObject>();
            var bAll = new Bounds();
            bool first = true;
            foreach (var name in st.Members)
            {
                var go = GameObject.Find(name);
                if (go == null) { Log("MISSING " + st.Card + " :: " + name); continue; }
                objs.Add(go);
                if (!name.StartsWith("标签_") && !name.StartsWith("文字_"))
                {
                    var b = BoundsOf(go);
                    if (first) { bAll = b; first = false; } else bAll.Encapsulate(b);
                }
            }
            if (objs.Count == 0 || first) { Log("SKIP EMPTY " + st.Card); continue; }
            resolved.Add((st, objs, (bAll.min.x + bAll.max.x) * 0.5f, bAll.size.x));
        }

        // 成员集合中若存在父子嵌套（如研杵挂研钵下），只平移顶层成员，避免二次位移
        var memberIds = new HashSet<int>(resolved.SelectMany(x => x.Objs).Select(o => o.GetInstanceID()));
        Func<GameObject, bool> isTop = go => go.transform.parent == null
            || !memberIds.Contains(go.transform.parent.gameObject.GetInstanceID());

        // 依次从左到右安放，工位中心 X 严格递增
        float cursor = RedMinX + 0.02f;
        foreach (var item in resolved)
        {
            float targetCx = cursor + item.Width * 0.5f;
            float dx = targetCx - item.CurCx;
            foreach (var go in item.Objs.Where(isTop)) go.transform.position += new Vector3(dx, 0f, 0f);
            Log("STATION " + item.St.Card + " centerX=" + targetCx.ToString("F3")
                + " width=" + item.Width.ToString("F3") + " dx=" + dx.ToString("F3")
                + " objs=" + item.Objs.Count + " moved=" + item.Objs.Count(isTop));
            cursor += item.Width + Gap;
        }
        float totalW = cursor - Gap - (RedMinX + 0.02f);
        float shift = ((RedMinX + RedMaxX) * 0.5f) - ((RedMinX + 0.02f) + totalW * 0.5f);
        foreach (var item in resolved)
            foreach (var go in item.Objs.Where(isTop)) go.transform.position += new Vector3(shift, 0f, 0f);
        Log("totalWidth=" + totalW.ToString("F3") + " centerShift=" + shift.ToString("F3"));

        // 标签居中核对：标签底板中心 X 必须等于其管架实际包围盒中心 X
        var rackPairs = new[]
        {
            ("10-01_样本管架", "标签_样本管架 1.5mL"),
            ("10-01_试剂管架", "标签_试剂管架 1.5mL"),
            ("10-01_Marker管架", "标签_Marker管架"),
            ("10-02_PCR管架", "标签_PCR管架 0.2mL"),
        };
        int labelBad = 0;
        foreach (var (rackName, labelName) in rackPairs)
        {
            var rack = GameObject.Find(rackName);
            var label = GameObject.Find(labelName);
            if (rack == null || label == null) { Log("LABEL MISSING " + labelName); labelBad++; continue; }
            var rb = BoundsOf(rack);
            float err = Mathf.Abs(label.transform.position.x - rb.center.x);
            Log("LABEL " + labelName + " err=" + err.ToString("F5"));
            if (err > 0.001f) labelBad++;
        }

        // XZ 重叠与红框越界核对
        var all = new List<KeyValuePair<string, Bounds>>();
        foreach (Transform tr in group.transform)
        {
            if (tr.name.StartsWith("标签_") || tr.name.StartsWith("文字_")) continue;
            var go = tr.gameObject;
            var rr = go.GetComponentsInChildren<Renderer>(true)
                .Where(x => x.enabled && x.gameObject.activeInHierarchy && !x.gameObject.name.StartsWith("管身")).ToArray();
            if (rr.Length == 0) continue;
            var bb = rr[0].bounds;
            for (int i = 1; i < rr.Length; i++) bb.Encapsulate(rr[i].bounds);
            all.Add(new KeyValuePair<string, Bounds>(go.name, bb));
        }
        var e19 = GameObject.Find("E19_Centrifuge_Benchtop_SwingBucket");
        if (e19 != null)
        {
            var eb = BoundsOf(e19);
            all.Add(new KeyValuePair<string, Bounds>(e19.name, eb));
            Log("E19 x[" + eb.min.x.ToString("F3") + "," + eb.max.x.ToString("F3") + "] active=" + e19.activeSelf);
        }
        int overlaps = 0, outOfBox = 0;
        var outsideAllowed = new HashSet<string> { "10-04_微波炉", "10-04_防热手套" };
        foreach (var kv in all)
        {
            if (kv.Value.min.x < RedMinX - 0.002f || kv.Value.max.x > RedMaxX + 0.002f)
            {
                bool okOutside = outsideAllowed.Contains(kv.Key);
                Log((okOutside ? "OUTSIDE PRESET " : "OUT OF RED BOX ") + kv.Key
                    + " x[" + kv.Value.min.x.ToString("F3") + "," + kv.Value.max.x.ToString("F3") + "]");
                if (!okOutside) outOfBox++;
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
        Log("RESULT objects=" + all.Count + " overlaps=" + overlaps + " outOfBox=" + outOfBox + " labelBad=" + labelBad);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/931 Shot Card Order")]
    public static void ShotOrder()
    {
        Shot("card_order_top.png", new Vector3(-1.52f, 2.72f, 1.10f), new Vector3(-1.52f, 0.90f, 3.55f), 66f, 2200, 900);
        Shot("card_order_left.png", new Vector3(-3.65f, 1.95f, 2.00f), new Vector3(-3.55f, 0.94f, 3.55f), 48f, 1600, 900);
        Shot("card_order_mid.png", new Vector3(-1.70f, 1.95f, 2.00f), new Vector3(-1.65f, 0.94f, 3.55f), 48f, 1600, 900);
        Shot("card_order_right.png", new Vector3(0.55f, 1.95f, 2.00f), new Vector3(0.50f, 0.94f, 3.55f), 48f, 1600, 900);
    }

    static void Shot(string name, Vector3 camPos, Vector3 look, float fov, int w, int h)
    {
        var camGo = new GameObject("_CardOrderCam");
        var cam = camGo.AddComponent<Camera>();
        cam.transform.position = camPos;
        cam.transform.LookAt(look);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(ShotDir + name, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(camGo);
    }

    static void Flush()
    {
        File.AppendAllLines(LogPath, LogLines, System.Text.Encoding.UTF8);
        LogLines.Clear();
    }
}
