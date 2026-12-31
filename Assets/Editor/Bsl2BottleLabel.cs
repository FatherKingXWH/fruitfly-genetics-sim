using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Bsl2BottleLabel
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_bottle_label.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    [MenuItem("Tools/Art/BSL2/900 Probe E50 Label")]
    public static void Probe()
    {
        sb.Length = 0;
        L("== 900 PROBE " + DateTime.Now.ToString("s"));
        var e50 = GameObject.Find("Group_培养基配制台/原料瓶/E50_MediaBottle");
        DumpObj("E50_MediaBottle", e50);
        var e50b = GameObject.Find("Group_培养基配制台/原料瓶/E50_MediaBottle/E50_MediaBottle_Glass");
        DumpObj("E50_MediaBottle_Glass", e50b);
        var cb = GameObject.Find("培养架/CultureRack_Bottles/CultureBottle_01");
        DumpObj("CultureBottle_01", cb);
        if (cb != null)
        {
            var me = cb.GetComponent<MeshFilter>().sharedMesh;
            var bands = new Dictionary<int, List<float>>();
            foreach (var v in me.vertices)
            {
                int k = Mathf.RoundToInt(v.y * 10f);
                if (!bands.TryGetValue(k, out var list)) { list = new List<float>(); bands[k] = list; }
                list.Add(Mathf.Sqrt(v.x * v.x + v.z * v.z));
            }
            foreach (var kv in bands.OrderBy(x => x.Key))
                L("  BOTTLE band y=" + (kv.Key / 10f).ToString("F2") + " rMax=" + kv.Value.Max().ToString("F4") + " rMin=" + kv.Value.Min().ToString("F4") + " n=" + kv.Value.Count);
        }
        var py = GameObject.Find("Group_培养基配制台/配养瓶");
        DumpObj("配养瓶", py);
        var rack = GameObject.Find("培养架");
        if (rack != null)
        {
            var rb = new Bounds();
            bool firstB = true;
            foreach (var r in rack.GetComponentsInChildren<Renderer>(true))
                if (r.enabled && r.gameObject.activeInHierarchy)
                { if (firstB) { rb = r.bounds; firstB = false; } else rb.Encapsulate(r.bounds); }
            L("RACK pos=" + rack.transform.position + " rot=" + rack.transform.rotation + " bounds=" + rb);
            foreach (var cb2 in GameObject.Find("培养架/CultureRack_Bottles").GetComponentsInChildren<Transform>(true))
                if (cb2.name.StartsWith("CultureBottle_"))
                    L("  bottle " + cb2.name + " worldPos=" + cb2.position + " worldRot=" + cb2.rotation
                        + " right=" + cb2.right + " up=" + cb2.up + " forward=" + cb2.forward);
        }
        if (e50 != null && e50b != null)
        {
            var lm = e50.GetComponent<MeshRenderer>().bounds.center;
            var gm = e50b.GetComponent<MeshRenderer>().bounds.center;
            var n = (lm - gm).normalized;
            L("E50 LABEL worldCenter=" + lm + " glassCenter=" + gm + " outward=" + n);
        }
        File.WriteAllText(LOG, sb.ToString(), new System.Text.UTF8Encoding(false));
        Debug.Log("[900] done");
    }

    static void DumpObj(string tag, GameObject go)
    {
        if (go == null) { L("MISSING " + tag); return; }
        var t = go.transform;
        L("--- " + tag + " path=" + GetPath(t) + " pos=" + t.position + " rot=" + t.rotation + " scale=" + t.localScale);
        var mf = t.GetComponent<MeshFilter>();
        var mr = t.GetComponent<MeshRenderer>();
        if (mf != null && mf.sharedMesh != null)
        {
            var me = mf.sharedMesh;
            L("  mesh=" + me.name + " verts=" + me.vertexCount + " subs=" + me.subMeshCount + " bounds=" + me.bounds);
            for (int s = 0; s < me.subMeshCount; s++)
                L("    sub" + s + " tris=" + me.GetTriangles(s).Length / 3);
            var uvs = me.uv;
            if (uvs != null && uvs.Length > 0)
                L("    uv0 count=" + uvs.Length + " u[" + uvs.Min(v => v.x).ToString("F3") + "," + uvs.Max(v => v.x).ToString("F3")
                    + "] v[" + uvs.Min(v => v.y).ToString("F3") + "," + uvs.Max(v => v.y).ToString("F3") + "]");
        }
        if (mr != null)
        {
            var mats = mr.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) { L("    mat" + i + " NULL"); continue; }
                var bm = m.GetTexture("_BaseMap");
                L("    mat" + i + " " + m.name + " shader=" + m.shader.name + " color=" + m.GetColor("_BaseColor")
                    + " base=" + (bm == null ? "null" : bm.name + "@" + AssetDatabase.GetAssetPath(bm)));
                foreach (var pn in m.GetTexturePropertyNames())
                {
                    var tx = m.GetTexture(pn);
                    if (tx != null) L("      texProp " + pn + "=" + tx.name + "@" + AssetDatabase.GetAssetPath(tx));
                }
                if (m.HasProperty("_EmissionColor")) L("      emission=" + m.GetColor("_EmissionColor"));
                if (mf != null && mf.sharedMesh != null && mf.sharedMesh.colors != null && mf.sharedMesh.colors.Length > 0)
                    L("      vertexColors=" + mf.sharedMesh.colors.Length);
            }
            var b = new Bounds(mr.bounds.center, mr.bounds.size);
            L("  worldBounds=" + b);
        }
    }

    static string GetPath(Transform t)
    {
        var list = new List<string>();
        while (t != null) { list.Add(t.name); t = t.parent; }
        list.Reverse();
        return string.Join("/", list);
    }

    [MenuItem("Tools/Art/BSL2/901 Shot E50 Label")]
    public static void ShotE50()
    {
        Shot("e50_label_900.png", new Vector3(-0.22f, 1.10f, -0.82f), new Vector3(-0.34f, 0.96f, -0.53f), 20f, 900, 700);
    }

    [MenuItem("Tools/Art/BSL2/902 Shot Culture Rack")]
    public static void ShotRack()
    {
        Shot("culture_rack_900.png", new Vector3(2.35f, 1.15f, -0.10f), new Vector3(1.25f, 0.60f, -0.10f), 48f, 1400, 900);
    }

    [Serializable] class V2 { public float x, y; }
    [Serializable] class Tri { public int a, b, c; }
    [Serializable] class GlyphEntry { public string text; public List<V2> verts; public List<Tri> tris; public float aspect; }
    [Serializable] class GlyphData { public List<GlyphEntry> labels; }

    const string GlyphPath = "Assets/Scene/Test/Generated/PCR/bottle_labels.json";
    const string GenDir = "Assets/Scene/Test/Generated/PCR/BottleLabels";

    static Material MakeMat(string name, Color col)
    {
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets/Scene/Test/Generated/PCR", "BottleLabels");
        var path = GenDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
        mat.SetColor("_BaseColor", col);
        mat.SetColor("_EmissionColor", Color.black);
        mat.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Mesh BuildStickerMesh()
    {
        const float R = 0.304f, y0 = 0.28f, y1 = 0.56f, halfArc = 42f * Mathf.Deg2Rad;
        int seg = 20;
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        for (int i = 0; i <= seg; i++)
        {
            float t = i / (float)seg;
            float th = -halfArc + t * 2f * halfArc;
            var n = new Vector3(Mathf.Sin(th), 0f, Mathf.Cos(th));
            verts.Add(n * R + new Vector3(0, y0, 0));
            verts.Add(n * R + new Vector3(0, y1, 0));
            norms.Add(n); norms.Add(n);
            uvs.Add(new Vector2(t, 0)); uvs.Add(new Vector2(t, 1));
        }
        var tris = new List<int>();
        for (int i = 0; i < seg; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            tris.Add(a); tris.Add(c); tris.Add(b);
            tris.Add(b); tris.Add(c); tris.Add(d);
        }
        var mesh = new Mesh { name = "M_CultureBottleLabel_Sticker" };
        mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        return mesh;
    }

    static Mesh BuildTextMesh(GlyphEntry main, GlyphEntry sub, float arcRadius)
    {
        const float h1 = 0.060f, h2 = 0.036f, gap = 0.015f, yCenter = 0.42f;
        float total = h1 + gap + h2;
        float y1 = yCenter + total * 0.5f - h1; // 主文字下缘
        float y2 = yCenter - total * 0.5f;      // 编号下缘
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var tris = new List<int>();
        Action<GlyphEntry, float, float> add = (g, h, yBase) =>
        {
            int baseIdx = verts.Count;
            foreach (var v in g.verts)
            {
                float th = -(v.x - g.aspect * 0.5f) * h / arcRadius;
                var n = new Vector3(Mathf.Sin(th), 0f, Mathf.Cos(th));
                verts.Add(n * arcRadius + new Vector3(0f, yBase + v.y * h, 0f));
                norms.Add(n);
            }
            foreach (var t in g.tris)
            {
                int a = baseIdx + t.a, b = baseIdx + t.b, c = baseIdx + t.c;
                var mid = (norms[a] + norms[b] + norms[c]).normalized;
                var nn = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
                if (Vector3.Dot(nn, mid) < 0f) { int tmp = b; b = c; c = tmp; }
                tris.Add(a); tris.Add(b); tris.Add(c);
            }
        };
        add(main, h1, y1);
        add(sub, h2, y2);
        var mesh = new Mesh { name = "M_CultureBottleLabel_Text" };
        mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetTriangles(tris, 0);
        return mesh;
    }

    [MenuItem("Tools/Art/BSL2/904 Apply Culture Bottle Labels")]
    public static void ApplyLabels()
    {
        sb.Length = 0;
        L("== 904 APPLY LABELS " + DateTime.Now.ToString("s"));
        var data = JsonUtility.FromJson<GlyphData>(File.ReadAllText(GlyphPath, Encoding.UTF8));
        var glyphs = data.labels.ToDictionary(x => x.text);
        var white = MakeMat("M_CultureBottleLabel_White", new Color(0.93f, 0.93f, 0.90f, 1f));
        white.shader = Shader.Find("Universal Render Pipeline/Unlit");
        white.SetColor("_BaseColor", new Color(0.93f, 0.93f, 0.90f, 1f));
        var ink = MakeMat("M_CultureBottleLabel_Ink", new Color(0.05f, 0.06f, 0.08f, 1f));

        var targets = new List<(Transform Tr, string Num)>();
        var rackBottles = GameObject.Find("培养架/CultureRack_Bottles");
        if (rackBottles != null)
            foreach (Transform t in rackBottles.transform)
                if (t.name.StartsWith("CultureBottle_"))
                    targets.Add((t, t.name.Substring("CultureBottle_".Length)));
        var mediaGroup = GameObject.Find("Group_培养基配制台");
        if (mediaGroup != null)
            foreach (Transform t in mediaGroup.transform)
                if (t.name.Contains("养瓶") && t.name.Length <= 4)
                    targets.Add((t, "配"));

        L("targets=" + targets.Count);
        foreach (var item in targets)
        {
            foreach (var child in item.Tr.GetComponentsInChildren<Transform>(true))
                if (child != item.Tr && child.name.StartsWith("BottleLabel_"))
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            var sm = BuildStickerMesh();
            var sgo = new GameObject("BottleLabel_White");
            sgo.transform.SetParent(item.Tr, false);
            sgo.AddComponent<MeshFilter>().sharedMesh = sm;
            sgo.AddComponent<MeshRenderer>().sharedMaterial = white;

            var main = glyphs["果蝇培养基"];
            var sub = glyphs.ContainsKey(item.Num) ? glyphs[item.Num] : glyphs["配"];
            var tm = BuildTextMesh(main, sub, 0.3055f);
            var tgo = new GameObject("BottleLabel_Text");
            tgo.transform.SetParent(item.Tr, false);
            tgo.AddComponent<MeshFilter>().sharedMesh = tm;
            tgo.AddComponent<MeshRenderer>().sharedMaterial = ink;
            // 文本包围盒必须在贴纸内（弧角 ±42°、y[0.28,0.56]），且两行块垂直居中
            float mainHalfDeg = (main.aspect * 0.060f * 0.5f / 0.3055f) * Mathf.Rad2Deg;
            float subHalfDeg = (sub.aspect * 0.036f * 0.5f / 0.3055f) * Mathf.Rad2Deg;
            float maxDeg = Mathf.Max(mainHalfDeg, subHalfDeg);
            float top = 0.42f + (0.060f + 0.015f + 0.036f) * 0.5f, bot = 0.42f - (0.060f + 0.015f + 0.036f) * 0.5f;
            float mTop = 0.56f - top, mBot = bot - 0.28f, mArc = 42f - maxDeg;
            bool pass = mTop > 0.005f && mBot > 0.005f && mArc > 3f && Mathf.Abs(mTop - mBot) < 0.0005f;
            L("  " + (pass ? "PASS" : "FAIL") + " " + item.Tr.name + " sub=" + sub.text
                + " arcDeg=" + maxDeg.ToString("F1") + "/42 marginArcDeg=" + mArc.ToString("F1")
                + " marginY=" + mTop.ToString("F4") + "/" + mBot.ToString("F4")
                + " verts=" + sm.vertexCount + "/" + tm.vertexCount);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        File.WriteAllText(LOG, sb.ToString(), new System.Text.UTF8Encoding(false));
        Debug.Log("[904] done targets=" + targets.Count);
    }

    [MenuItem("Tools/Art/BSL2/905 Shot Bottle Labels")]
    public static void ShotBottleLabels()
    {
        Shot("culture_rack_labeled_904.png", new Vector3(1.85f, 0.95f, -0.10f), new Vector3(1.25f, 0.62f, -0.10f), 42f, 1400, 900);
        Shot("culture_bottle_label_close_904.png", new Vector3(-1.80f, 1.02f, -0.55f), new Vector3(-2.02f, 0.96f, -0.55f), 20f, 900, 700);
    }

    [MenuItem("Tools/Art/BSL2/909 Create Lysis Buffer Bottle")]
    public static void CreateLysisBottle()
    {
        sb.Length = 0;
        L("== 909 CREATE LYSIS BOTTLE " + DateTime.Now.ToString("s"));
        var src = GameObject.Find("Lab_BSL2_Model/Visual/E33_MediaBottle_500mL_GL45");
        if (src == null) { L("MISSING E33"); File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8); return; }
        var group = GameObject.Find("Group_分子标记分析台");
        if (group == null) { L("MISSING GROUP"); File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8); return; }
        var old = GameObject.Find("Group_分子标记分析台/10-01_裂解液瓶");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var root = (GameObject)UnityEngine.Object.Instantiate(src);
        root.name = "10-01_裂解液瓶";
        root.transform.SetParent(group.transform, false);
        root.transform.position = new Vector3(-1.96f, 0.90f, 3.66f);
        root.transform.rotation = src.transform.rotation;
        root.transform.localScale = Vector3.one;

        // 媒体液改为无色透明（CTAB/SDS 裂解液为无色透明水溶液）
        var clearMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/M_Bsl2LiquidClear.mat");
        if (clearMat == null) { L("MISSING M_Bsl2LiquidClear"); File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8); return; }
        var lysisMat = MakeMat("M_LysisBuffer_Clear", new Color(0.90f, 0.95f, 0.98f, 0.24f));
        lysisMat.shader = clearMat.shader;
        foreach (var pn in new[] { "_Cull", "_EdgeOpacity", "_F0", "_FresnelPower", "_ReflectionStrength", "_Smoothness", "_TintBrightness", "_ZWrite" })
            lysisMat.SetFloat(pn, clearMat.GetFloat(pn));
        lysisMat.SetColor("_Tint", new Color(0.90f, 0.95f, 0.98f, 0.24f));

        int mediumChanged = 0;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name.Contains("Medium"))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = lysisMat;
                r.sharedMaterials = mats;
                mediumChanged++;
            }
            // 原白色标签朝向背面，隐藏其渲染器，保留玻璃子对象
            if (r.name == "E33_MediaBottle" && r.GetComponent<MeshFilter>() != null
                && r.GetComponent<MeshFilter>().sharedMesh != null
                && r.GetComponent<MeshFilter>().sharedMesh.name == "E33_MediaBottle")
                r.enabled = false;
        }

        // 正面（世界 -Z）白色弧形贴纸 + 「裂解液 / Lysis Buffer」黑字
        var center = new Vector3(-1.96f, 0f, 3.66f);
        const float R = 0.0465f, textR = 0.0478f, halfArc = 40f * Mathf.Deg2Rad;
        const float y0 = 0.930f, y1 = 0.990f;
        int seg = 20;
        var sv = new List<Vector3>(); var sn = new List<Vector3>(); var su = new List<Vector2>(); var st = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float t = i / (float)seg, th = -halfArc + t * 2f * halfArc;
            var n = new Vector3(Mathf.Sin(th), 0f, -Mathf.Cos(th));
            sv.Add(center + n * R + new Vector3(0, y0, 0));
            sv.Add(center + n * R + new Vector3(0, y1, 0));
            sn.Add(n); sn.Add(n);
            su.Add(new Vector2(t, 0)); su.Add(new Vector2(t, 1));
        }
        for (int i = 0; i < seg; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            st.Add(a); st.Add(b); st.Add(c);
            st.Add(b); st.Add(d); st.Add(c);
        }
        var sm = new Mesh { name = "M_LysisBottle_Label" };
        sm.SetVertices(sv); sm.SetNormals(sn); sm.SetUVs(0, su); sm.SetTriangles(st, 0);
        var white = MakeMat("M_CultureBottleLabel_White", new Color(0.93f, 0.93f, 0.90f, 1f));
        white.shader = Shader.Find("Universal Render Pipeline/Unlit");
        white.SetColor("_BaseColor", new Color(0.93f, 0.93f, 0.90f, 1f));
        var ink = MakeMat("M_CultureBottleLabel_Ink", new Color(0.05f, 0.06f, 0.08f, 1f));

        var sgo = new GameObject("BottleLabel_White");
        sgo.transform.SetParent(root.transform, true);
        sgo.transform.position = Vector3.zero; sgo.transform.rotation = Quaternion.identity;
        sgo.AddComponent<MeshFilter>().sharedMesh = sm;
        sgo.AddComponent<MeshRenderer>().sharedMaterial = white;

        var data = JsonUtility.FromJson<GlyphData>(File.ReadAllText("Assets/Scene/Test/Generated/PCR/lysis_label.json", Encoding.UTF8));
        var gMain = data.labels.First(x => x.text == "裂解液");
        var gSub = data.labels.First(x => x.text == "Lysis Buffer");
        const float h1 = 0.014f, h2 = 0.007f, gap = 0.004f, yc = (y0 + y1) * 0.5f;
        float yMain = yc + (h1 + gap + h2) * 0.5f - h1, ySub = yc - (h1 + gap + h2) * 0.5f;
        var tv = new List<Vector3>(); var tn = new List<Vector3>(); var tt = new List<int>();
        Action<GlyphEntry, float, float> add = (g, h, yb) =>
        {
            int bi = tv.Count;
            foreach (var v in g.verts)
            {
                float th = (v.x - g.aspect * 0.5f) * h / textR;
                var n = new Vector3(Mathf.Sin(th), 0f, -Mathf.Cos(th));
                tv.Add(center + n * textR + new Vector3(0f, yb + v.y * h, 0f));
                tn.Add(n);
            }
            foreach (var t in g.tris)
            {
                int a = bi + t.a, b = bi + t.b, c = bi + t.c;
                var mid = (tn[a] + tn[b] + tn[c]).normalized;
                var cr = Vector3.Cross(tv[b] - tv[a], tv[c] - tv[a]);
                if (Vector3.Dot(cr, mid) < 0f) { int tmp = b; b = c; c = tmp; }
                tt.Add(a); tt.Add(b); tt.Add(c);
            }
        };
        add(gMain, h1, yMain); add(gSub, h2, ySub);
        var tm = new Mesh { name = "M_LysisBottle_Text" };
        tm.SetVertices(tv); tm.SetNormals(tn); tm.SetTriangles(tt, 0);
        var tgo = new GameObject("BottleLabel_Text");
        tgo.transform.SetParent(root.transform, true);
        tgo.transform.position = Vector3.zero; tgo.transform.rotation = Quaternion.identity;
        tgo.AddComponent<MeshFilter>().sharedMesh = tm;
        tgo.AddComponent<MeshRenderer>().sharedMaterial = ink;

        float deg1 = (gMain.aspect * h1 * 0.5f / textR) * Mathf.Rad2Deg;
        float deg2 = (gSub.aspect * h2 * 0.5f / textR) * Mathf.Rad2Deg;
        float mTop = y1 - (yc + (h1 + gap + h2) * 0.5f), mBot = (yc - (h1 + gap + h2) * 0.5f) - y0;
        bool pass = Mathf.Max(deg1, deg2) < 40f - 3f && mTop > 0.005f && mBot > 0.005f && Mathf.Abs(mTop - mBot) < 0.0005f;
        L("  " + (pass ? "PASS" : "FAIL") + " mediumChanged=" + mediumChanged
            + " textDeg=" + deg1.ToString("F1") + "/" + deg2.ToString("F1")
            + " marginY=" + mTop.ToString("F4") + "/" + mBot.ToString("F4")
            + " bounds=" + root.GetComponentInChildren<Renderer>().bounds);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[909] done");
    }

    [MenuItem("Tools/Art/BSL2/910 Shot Lysis Bottle")]
    public static void ShotLysisBottle()
    {
        Shot("lysis_bottle_909.png", new Vector3(-1.96f, 1.05f, 3.20f), new Vector3(-1.96f, 0.98f, 3.66f), 22f, 800, 700);
    }

    [MenuItem("Tools/Art/BSL2/907 Probe E33")]
    public static void ProbeE33()
    {
        sb.Length = 0;
        L("== 907 PROBE E33 " + DateTime.Now.ToString("s"));
        var root = GameObject.Find("Lab_BSL2_Model/Visual/E33_MediaBottle_500mL_GL45");
        if (root == null) { L("MISSING E33"); }
        else
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                var me = mf != null ? mf.sharedMesh : null;
                L("  " + GetPath(r.transform) + " active=" + r.gameObject.activeInHierarchy
                    + " mesh=" + (me == null ? "null" : me.name + " verts=" + me.vertexCount)
                    + " bounds=" + r.bounds);
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null) L("    mat" + i + "=" + mats[i].name + " shader=" + mats[i].shader.name
                        + " col=" + mats[i].GetColor("_BaseColor") + " emi=" + (mats[i].HasProperty("_EmissionColor") ? mats[i].GetColor("_EmissionColor").ToString() : "n/a"));
            }
        }
        File.WriteAllText(LOG, sb.ToString(), new System.Text.UTF8Encoding(false));
        Debug.Log("[907] done");
    }

    [MenuItem("Tools/Art/BSL2/908 Shot E33")]
    public static void ShotE33()
    {
        Shot("e33_mediabottle_907.png", new Vector3(-5.70f, 1.10f, 0.55f), new Vector3(-5.97f, 0.97f, 0.80f), 24f, 800, 700);
    }

    [MenuItem("Tools/Art/BSL2/906 Shot Rack Bottle Close")]
    public static void ShotRackBottleClose()
    {
        Shot("culture_rack_bottle_close_904.png", new Vector3(1.68f, 0.70f, 0.35f), new Vector3(1.25f, 0.63f, 0.35f), 20f, 900, 700);
    }

    [MenuItem("Tools/Art/BSL2/903 Shot E50 4 Angles")]
    public static void ShotE50Angles()
    {
        var c = new Vector3(-0.34f, 0.96f, -0.53f);
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f;
            var pos = c + new Vector3(Mathf.Cos(a) * 0.28f, 0.10f, Mathf.Sin(a) * 0.28f);
            Shot("e50_angle" + i + ".png", pos, c, 26f, 600, 500);
        }
    }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov, int w, int h)
    {
        var go = new GameObject("_BottleLabelShotCam");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.75f, 0.78f, 0.80f, 1f);
        c.fieldOfView = fov; c.nearClipPlane = 0.01f; c.farClipPlane = 60f;
        go.transform.position = cam; go.transform.LookAt(look);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        c.targetTexture = rt; c.Render();
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null;
        var outDir = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件";
        File.WriteAllBytes(Path.Combine(outDir, name), tex.EncodeToPNG());
        c.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("SHOT " + name);
    }
}
