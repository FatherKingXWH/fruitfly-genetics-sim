using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Bsl2ModelFill
{
    const string ModelDir = "Assets/Scene/Test/Models/EndPointPCR";
    const string LogPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_model_fill.txt";

    static void Log(string s)
    {
        try { File.AppendAllText(LogPath, s + "\n", System.Text.Encoding.UTF8); }
        catch { Debug.Log("[Bsl2ModelFill] " + s); }
    }

    static Bounds GetBounds(GameObject go)
    {
        var rr = go.GetComponentsInChildren<Renderer>(true)
            .Where(x => x.enabled && x.gameObject.activeInHierarchy).ToArray();
        if (rr.Length == 0) return new Bounds();
        var b = rr[0].bounds;
        for (int i = 1; i < rr.Length; i++) b.Encapsulate(rr[i].bounds);
        return b;
    }

    [MenuItem("Tools/Art/BSL2/920 Build Mortar Prefab")]
    public static void BuildMortar()
    {
        File.WriteAllText(LogPath, "=== BUILD MORTAR " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var path = ModelDir + "/MortarPestle_CC0.fbx";
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) { Log("MISSING " + path); return; }
        var texDir = ModelDir + "/Textures/MortarPestle_CC0";
        var tguids = AssetDatabase.FindAssets("t:Texture2D", new[] { texDir });
        if (tguids.Length == 0)
        {
            try { imp.ExtractTextures(texDir); } catch (Exception e) { Log("EXTRACT ERR " + e.Message); }
            AssetDatabase.Refresh();
            tguids = AssetDatabase.FindAssets("t:Texture2D", new[] { texDir });
        }
        Log("textures=" + tguids.Length);
        Texture2D tex = null;
        foreach (var tg in tguids)
        {
            var p = AssetDatabase.GUIDToAssetPath(tg);
            Log("  tex " + Path.GetFileName(p));
            if (tex == null || p.ToLower().Contains("base") || p.ToLower().Contains("albedo")) tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        var matDir = "Assets/Scene/Test/Generated/PCR/MortarPestle_CC0";
        if (!AssetDatabase.IsValidFolder(matDir)) AssetDatabase.CreateFolder("Assets/Scene/Test/Generated/PCR", "MortarPestle_CC0");
        var matPath = matDir + "/M_MortarPestle_CC0.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetColor("_EmissionColor", Color.black);
        mat.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);

        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var inst = (GameObject)UnityEngine.Object.Instantiate(src);
        inst.name = "MortarPestle_CC0";
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
            var cr = r.GetComponent<Collider>();
            if (cr != null) UnityEngine.Object.DestroyImmediate(cr);
        }
        var pfDir = ModelDir + "/Prefabs";
        PrefabUtility.SaveAsPrefabAsset(inst, pfDir + "/MortarPestle_CC0.prefab");
        var b = GetBounds(inst);
        Log("prefab saved size=" + b.size + " minY=" + b.min.y + " center=" + b.center);
        UnityEngine.Object.DestroyImmediate(inst);
        AssetDatabase.SaveAssets();
        Log("=== END BUILD MORTAR ===");
    }

    static readonly string[] FillPrefabs = new[]
    {
        "C10_MINISPIN_MiniCentrifuge_Benchtop",
        "G01_AGAROSE_AgarosePowder_Bottle_100g", "G01_WEIGH_WeighingBoat_and_Spatula",
        "G02_CYLINDER_GraduatedCylinder_PP_500mL", "G02_ERLEN_ErlenmeyerFlask_250mL_Agarose",
        "G02_TAE_TAE_Buffer_50x_1L", "G04_MICROWAVE_MicrowaveOven_Laboratory", "G05_MITT_HeatResistantGlove",
        "C06_PCR8_PCR_Tubes_0.2mL_8Strip", "P04_PLATE_PCR_Plate_96Well_Skirted",
        "P04_SEAL_AdhesiveSealFilm_and_Applicator", "C07_COOL_CoolingBlock_96x0.2mL_12x1.5mL",
        "C02_CAROUSEL_PipetteCarousel_6Place", "C09_VORTEX_VortexMixer_Compact",
        "C08_ICE_IceBucket_4L_withLid", "C12_TIMER_LaboratoryTimer_Digital", "C13_MARKER_PermanentMarker_Fine",
        "G12_SHIELD_UV_FaceShield", "G13_EXCISION_GelExcision_Scalpel_Spatula",
        "MortarPestle_CC0",
        "C05_MT15_Microtube_1.5mL_FlipCap", "C06_PCR1_PCR_Tube_0.2mL_Single",
        "C07_RACK24_MicrotubeRack_24Place", "C07_PCRRACK_PCR_Rack_96Well_withLid"
    };

    [MenuItem("Tools/Art/BSL2/921 Probe Fill Sizes")]
    public static void ProbeSizes()
    {
        File.WriteAllText(LogPath, "=== PROBE SIZES " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        foreach (var n in FillPrefabs)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Prefabs/" + n + ".prefab");
            if (pf == null) { Log(n + " MISSING PREFAB"); continue; }
            var inst = (GameObject)UnityEngine.Object.Instantiate(pf);
            inst.transform.position = Vector3.zero;
            var b = GetBounds(inst);
            var nodes = pf.GetComponentsInChildren<Transform>(true).Select(t => t.name)
                .Where(x => x.Contains("Lid") || x.Contains("Cap") || x.Contains("Screen") || x.Contains("Gel") || x.Contains("Tubes")).Distinct().ToArray();
            Log(n + " size=" + b.size.x.ToString("F3") + "x" + b.size.y.ToString("F3") + "x" + b.size.z.ToString("F3")
                + " min=" + b.min.x.ToString("F3") + "," + b.min.y.ToString("F3") + "," + b.min.z.ToString("F3")
                + " nodes=" + string.Join(",", nodes));
            UnityEngine.Object.DestroyImmediate(inst);
        }
        Log("=== END PROBE SIZES ===");
    }

    const string GenDir = "Assets/Scene/Test/Generated/PCR";
    const float BenchY = 0.900f;
    const float RedMinX = -4.900f, RedMaxX = 1.850f;

    struct FillItem
    {
        public string Prefab, Label;
        public float X, Z, RotY;
        public bool InRedBox;
        public FillItem(string prefab, string label, float x, float z, float rotY = 0f, bool inRed = true)
        { Prefab = prefab; Label = label; X = x; Z = z; RotY = rotY; InRedBox = inRed; }
    }

    static readonly FillItem[] MissingItems = new[]
    {
        new FillItem("MortarBowl", "10-01_瓷研钵", -4.05f, 3.70f),
        new FillItem("Pestle", "10-01_研杵", -4.05f, 3.70f + 0.01506f),
        new FillItem("C07_RACK24_MicrotubeRack_24Place_Purple", "10-02_DNA产物交接架", -2.55f, 3.78f),
        new FillItem("G01_AGAROSE_AgarosePowder_Bottle_100g", "10-04_琼脂糖粉瓶", -0.88f, 3.76f),
        new FillItem("G02_TAE_TAE_Buffer_50x_1L", "10-04_TAE缓冲液1L", -0.72f, 3.76f),
        new FillItem("G02_CYLINDER_GraduatedCylinder_PP_500mL", "10-04_量筒500mL", -0.56f, 3.76f),
        new FillItem("G02_ERLEN_ErlenmeyerFlask_250mL_Agarose", "10-04_锥形瓶250mL", -0.40f, 3.76f),
        new FillItem("G01_WEIGH_WeighingBoat_and_Spatula", "10-04_称量舟与药匙", -0.62f, 3.30f),
        new FillItem("G04_MICROWAVE_MicrowaveOven_Laboratory", "10-04_微波炉", -5.45f, 3.58f, 0f, false),
        new FillItem("G05_MITT_HeatResistantGlove", "10-04_防热手套", -5.05f, 3.40f, 0f, false)
    };

    static readonly string[] SampleCodes = { "P-L01", "P-S01", "F1-01", "F2-01", "TC-991" };
    static readonly string[] SampleTubeNames = { "10-01_样本管", "10-02_样本管", "10-03_样本管", "10-04_样本管", "10-05_样本管" };
    static readonly float[] SampleHoleX = { -0.048f, -0.064f, -0.064f, -0.064f, -0.064f };
    static readonly float[] SampleHoleZ = { -0.024f, -0.024f, -0.008f, 0.008f, 0.024f };

    [Serializable] class V2 { public float x, y; }
    [Serializable] class Tri { public int a, b, c; }
    [Serializable] class Glyph { public string text; public List<V2> verts; public List<Tri> tris; public float aspect; }
    [Serializable] class GlyphFile { public List<Glyph> labels; }

    static Material SolidMat(string name, Color col)
    {
        var dir = GenDir + "/Labels";
        if (!AssetDatabase.IsValidFolder(dir))
        {
            if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets/Scene/Test/Generated", "PCR");
            AssetDatabase.CreateFolder(GenDir, "Labels");
        }
        var p = dir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, p); }
        m.SetColor("_BaseColor", col);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject PlaceBench(Transform parent, string prefab, string label, float x, float z, float rotY = 0f)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Prefabs/" + prefab + ".prefab");
        if (pf == null) { Log("MISSING " + prefab); return null; }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        inst.name = label;
        inst.transform.SetParent(parent, false);
        var baseRot = inst.transform.localRotation;
        inst.transform.localRotation = Quaternion.Euler(0f, rotY, 0f) * baseRot;
        inst.transform.position = new Vector3(x, BenchY, z);
        var b = GetBounds(inst);
        inst.transform.position += new Vector3(0f, BenchY - b.min.y, 0f);
        return inst;
    }

    static GameObject PlaceInRack(Transform parent, string prefab, string label, Transform rack, float holeX, float holeZ)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Prefabs/" + prefab + ".prefab");
        if (pf == null) { Log("MISSING " + prefab); return null; }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        inst.name = label;
        inst.transform.SetParent(parent, false);
        // 与 Bsl2PcrBench.LayOut 一致：孔位偏移只绕世界 Y 旋转，不使用含 -90°X 转换的 baseRot
        inst.transform.position = rack.position + Quaternion.identity * new Vector3(holeX, 0f, holeZ);
        inst.transform.localRotation = rack.localRotation;
        return inst;
    }

    static void AddTubeCodeLabel(Transform tube, string code, Glyph g, Material white, Material ink)
    {
        const float R = 0.0069f, y0 = 0.011f, y1 = 0.026f, arc = 1.15f;
        var c = tube.position;
        var localCancelRot = Quaternion.Inverse(tube.rotation); // 子对象抵消父旋转，顶点用世界偏移
        int n = 14;
        var sv = new List<Vector3>(); var st = new List<int>();
        for (int i = 0; i <= n; i++)
        {
            float th = -arc + 2f * arc * i / n;
            float px = R * Mathf.Sin(th), pz = -R * Mathf.Cos(th);
            sv.Add(new Vector3(px, y0, pz));
            sv.Add(new Vector3(px, y1, pz));
            if (i < n) { int k = i * 2; st.Add(k); st.Add(k + 1); st.Add(k + 2); st.Add(k + 1); st.Add(k + 3); st.Add(k + 2); }
        }
        var sm = new Mesh { name = "M_TubeWhite_" + code };
        sm.SetVertices(sv); sm.SetTriangles(st, 0); sm.RecalculateNormals(); sm.RecalculateBounds();
        var sgo = new GameObject("管身白标_" + code);
        sgo.transform.SetParent(tube, false);
        sgo.transform.localPosition = Vector3.zero; sgo.transform.localRotation = localCancelRot;
        sgo.AddComponent<MeshFilter>().sharedMesh = sm;
        sgo.AddComponent<MeshRenderer>().sharedMaterial = white;

        float h = 0.0038f, w = h * g.aspect;
        float maxTh = (w * 0.5f) / R;
        if (maxTh > arc - 0.12f) { float k = (arc - 0.12f) / maxTh; h *= k; w *= k; maxTh = arc - 0.12f; }
        float yc = (y0 + y1) * 0.5f;
        var tv = new List<Vector3>(); var tt = new List<int>();
        foreach (var p in g.verts)
        {
            float th = (p.x - 0.5f * g.aspect) * h / R;
            tv.Add(new Vector3(R * Mathf.Sin(th), yc + (p.y - 0.5f) * h, -R * Mathf.Cos(th)));
        }
        foreach (var t in g.tris) { tt.Add(t.a); tt.Add(t.c); tt.Add(t.b); }
        var tm = new Mesh { name = "M_TubeCode_" + code };
        tm.SetVertices(tv); tm.SetTriangles(tt, 0); tm.RecalculateNormals(); tm.RecalculateBounds();
        var tgo = new GameObject("管身编号_" + code);
        tgo.transform.SetParent(tube, false);
        tgo.transform.localPosition = Vector3.zero; tgo.transform.localRotation = localCancelRot;
        tgo.AddComponent<MeshFilter>().sharedMesh = tm;
        tgo.AddComponent<MeshRenderer>().sharedMaterial = ink;
    }

    static Texture2D MakePurpleRackTex()
    {
        var src = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelDir + "/Textures/C07_RACK24_MicrotubeRack_24Place/MicrotubeRack_24Place_light.png");
        if (src == null) return null;
        var dst = ModelDir + "/Textures/C07_RACK24_MicrotubeRack_24Place/MicrotubeRack_24Place_purple.png";
        if (!AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(dst))
            AssetDatabase.ImportAsset(dst);
        var dstTex = AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
        if (dstTex != null) return dstTex;
        var outTex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
        var px = src.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            Color.RGBToHSV(px[i], out float hh, out float ss, out float vv);
            if (ss > 0.06f) { hh = 0.78f; ss = Mathf.Min(1f, ss * 1.05f); }
            px[i] = Color.HSVToRGB(hh, ss, vv);
        }
        outTex.SetPixels(px); outTex.Apply();
        File.WriteAllBytes(dst, outTex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(outTex);
        AssetDatabase.ImportAsset(dst);
        var imp = AssetImporter.GetAtPath(dst) as TextureImporter;
        if (imp != null) { imp.alphaIsTransparency = true; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
    }

    static void BuildPurpleRackPrefab()
    {
        var purpleTex = MakePurpleRackTex();
        if (purpleTex == null) { Log("PURPLE TEX NULL"); return; }
        var dir = GenDir + "/C07_RACK24_MicrotubeRack_24Place_Purple";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(GenDir, "C07_RACK24_MicrotubeRack_24Place_Purple");
        var mp = dir + "/MicrotubeRack_24Place__baked.mat";
        var pmat = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (pmat == null) { pmat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(pmat, mp); }
        pmat.SetTexture("_BaseMap", purpleTex);
        pmat.SetColor("_BaseColor", Color.white);
        pmat.SetColor("_EmissionColor", Color.black);
        pmat.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(pmat);

        var basePf = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Prefabs/C07_RACK24_MicrotubeRack_24Place.prefab");
        var inst = (GameObject)UnityEngine.Object.Instantiate(basePf);
        inst.name = "C07_RACK24_MicrotubeRack_24Place_Purple";
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && mats[i].name.StartsWith("MicrotubeRack_24Place__baked")) mats[i] = pmat;
            r.sharedMaterials = mats;
        }
        PrefabUtility.SaveAsPrefabAsset(inst, ModelDir + "/Prefabs/C07_RACK24_MicrotubeRack_24Place_Purple.prefab");
        UnityEngine.Object.DestroyImmediate(inst);
        Log("PURPLE RACK PREFAB OK");
    }

    [MenuItem("Tools/Art/BSL2/922 Place Missing Models")]
    public static void PlaceMissing()
    {
        File.WriteAllText(LogPath, "=== PLACE MISSING " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        Bsl2PcrBench.LayOut();
        Bsl2BottleLabel.CreateLysisBottle();
        var lysis = GameObject.Find("Group_分子标记分析台/10-01_裂解液瓶");
        if (lysis != null) lysis.transform.position = new Vector3(-3.50f, BenchY, 3.66f);
        // 沿用场景原有开盖离心机作为 10-01 离心位（不再另导 C10）
        var e19 = GameObject.Find("Lab_BSL2_Model/Visual/E19_Centrifuge_Benchtop_SwingBucket");
        if (e19 != null)
        {
            e19.SetActive(true);
            e19.transform.position = new Vector3(-4.55f, BenchY, 3.55f);
            Log("E19 centrifuge moved to " + e19.transform.position + " active=" + e19.activeSelf);
        }
        var group = GameObject.Find("Group_分子标记分析台");
        if (group == null) { Log("NO GROUP"); return; }
        BuildPurpleRackPrefab();

        foreach (var it in MissingItems)
        {
            var go = PlaceBench(group.transform, it.Prefab, it.Label, it.X, it.Z, it.RotY);
            if (go == null) continue;
            if (it.Label == "10-01_研杵") go.transform.position += new Vector3(0f, 0.01848f, 0f);
            var b = GetBounds(go);
            Log("PLACE " + it.Label + " x[" + b.min.x.ToString("F3") + "," + b.max.x.ToString("F3")
                + "] y[" + b.min.y.ToString("F3") + "," + b.max.y.ToString("F3")
                + "] z[" + b.min.z.ToString("F3") + "," + b.max.z.ToString("F3") + "]"
                + (it.InRedBox && (b.min.x < RedMinX || b.max.x > RedMaxX) ? "  !! OUT OF RED BOX" : ""));
        }

        var sampleRack = group.transform.Find("10-01_样本管架");
        var glyphFile = JsonUtility.FromJson<GlyphFile>(File.ReadAllText(GenDir + "/tube_labels.json", System.Text.Encoding.UTF8));
        var glyphs = glyphFile.labels.ToDictionary(g => g.text);
        var white = SolidMat("M_TubeLabel_White", new Color(0.97f, 0.97f, 0.95f, 1f));
        var ink = SolidMat("M_TubeLabel_Ink", new Color(0.04f, 0.05f, 0.07f, 1f));
        if (sampleRack != null)
        {
            for (int i = 0; i < 5; i++)
            {
                var found = group.transform.Find(SampleTubeNames[i]);
                GameObject tube = found != null ? found.gameObject : null;
                if (tube == null)
                    tube = PlaceInRack(group.transform, "C05_MT15_Microtube_1.5mL_FlipCap", SampleTubeNames[i], sampleRack, SampleHoleX[i], SampleHoleZ[i]);
                else
                {
                    tube.transform.position = sampleRack.position + new Vector3(SampleHoleX[i], 0f, SampleHoleZ[i]);
                    tube.transform.localRotation = sampleRack.localRotation;
                }
                if (tube != null)
                {
                    AddTubeCodeLabel(tube.transform, SampleCodes[i], glyphs[SampleCodes[i]], white, ink);
                    Log("SAMPLE " + SampleTubeNames[i] + " -> " + SampleCodes[i]);
                }
            }
        }

        var pcrRack = group.transform.Find("10-02_PCR管架");
        if (pcrRack != null)
        {
            int idx = 0;
            for (int col = 0; col < 5; col++)
                for (int row = 0; row < 3; row++)
                {
                    idx++;
                    float hx = -0.0225f + col * 0.009f;
                    float hz = -0.0315f + row * 0.009f;
                    var t = PlaceInRack(group.transform, "C06_PCR1_PCR_Tube_0.2mL_Single",
                        "10-02_PCR体系管_" + idx.ToString("D2"), pcrRack, hx, hz);
                    if (t != null) Log("PCR TUBE " + t.name);
                }
        }

        var prodRack = group.transform.Find("10-02_DNA产物交接架");
        if (prodRack != null)
        {
            for (int i = 0; i < 5; i++)
            {
                var t = PlaceInRack(group.transform, "C05_MT15_Microtube_1.5mL_FlipCap",
                    "10-02_DNA产物管_" + SampleCodes[i], prodRack, -0.048f, -0.024f + i * 0.016f);
                if (t != null) AddTubeCodeLabel(t.transform, SampleCodes[i], glyphs[SampleCodes[i]], white, ink);
            }
            Log("PRODUCT TUBES 5");
        }

        var all = new List<KeyValuePair<string, Bounds>>();
        foreach (Transform tr in group.transform)
        {
            if (tr.name.StartsWith("标签_") || tr.name.StartsWith("文字_") || tr.name.StartsWith("管身")) continue;
            var go = tr.gameObject;
            var rr = go.GetComponentsInChildren<Renderer>(true)
                .Where(x => x.enabled && x.gameObject.activeInHierarchy && !x.gameObject.name.StartsWith("管身")).ToArray();
            if (rr.Length == 0) continue;
            var bb = rr[0].bounds;
            for (int i = 1; i < rr.Length; i++) bb.Encapsulate(rr[i].bounds);
            all.Add(new KeyValuePair<string, Bounds>(go.name, bb));
        }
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
                {
                    Log("OVERLAP " + all[i].Key + " <-> " + all[j].Key + " dx=" + dx.ToString("F3") + " dz=" + dz.ToString("F3"));
                    overlaps++;
                }
            }
        Log("total objects=" + all.Count + " overlaps=" + overlaps);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        Log("=== END PLACE MISSING ===");
    }

    [MenuItem("Tools/Art/BSL2/923 Shot Fill Models")]
    public static void ShotFill()
    {
        var outPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/model_fill_922.png";
        var camGo = new GameObject("_FillCam");
        var cam = camGo.AddComponent<Camera>();
        cam.transform.position = new Vector3(-1.60f, 2.80f, 0.40f);
        cam.transform.LookAt(new Vector3(-1.60f, 0.93f, 3.56f));
        cam.fieldOfView = 62f;
        cam.nearClipPlane = 0.05f;
        var rt = new RenderTexture(1800, 1000, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(camGo);
        Log("SHOT " + outPath);
    }

    [MenuItem("Tools/Art/BSL2/924 Shot Tube Labels Close")]
    public static void ShotTubeLabels()
    {
        ShotTo("model_fill_tube_labels.png", new Vector3(-2.23f, 0.97f, 3.12f), new Vector3(-2.25f, 0.93f, 3.40f), 26f, 1400, 900);
        ShotTo("model_fill_left_close.png", new Vector3(-4.35f, 1.35f, 2.50f), new Vector3(-4.15f, 0.94f, 3.58f), 46f, 1400, 900);
    }

    static void ShotTo(string name, Vector3 camPos, Vector3 look, float fov, int w, int h)
    {
        var outPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/" + name;
        var camGo = new GameObject("_FillCam2");
        var cam = camGo.AddComponent<Camera>();
        cam.transform.position = camPos;
        cam.transform.LookAt(look);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.02f;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(camGo);
        Log("SHOT " + outPath);
    }

    [MenuItem("Tools/Art/BSL2/925 Verify Tube Label Text")]
    public static void VerifyTubeLabel()
    {
        var tube = GameObject.Find("Group_分子标记分析台/10-01_样本管");
        if (tube == null) { Log("TUBE NOT FOUND"); return; }
        var origPos = tube.transform.position;
        var origRot = tube.transform.localRotation;
        tube.transform.position = new Vector3(-1.95f, 0.900f, 3.22f);
        tube.transform.localRotation = origRot;
        ShotTo("model_fill_tube_single.png", new Vector3(-1.95f, 0.918f, 3.08f), new Vector3(-1.95f, 0.918f, 3.22f), 16f, 1000, 700);
        tube.transform.position = origPos;
        tube.transform.localRotation = origRot;
        SceneView.RepaintAll();
    }

    [MenuItem("Tools/Art/BSL2/926 Build Split Mortar Prefabs")]
    public static void BuildSplitMortar()
    {
        File.WriteAllText(LogPath, "=== BUILD SPLIT MORTAR " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var texDir = ModelDir + "/Textures/MortarPestle_CC0";
        var dTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/mortar_diffuse.png");
        var nTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/mortar_normal.png");
        var oTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/mortar_orm.png");
        Log("tex d=" + (dTex != null) + " n=" + (nTex != null) + " o=" + (oTex != null));
        var nImp = AssetImporter.GetAtPath(texDir + "/mortar_normal.png") as TextureImporter;
        if (nImp != null && nImp.textureType != TextureImporterType.NormalMap)
        { nImp.textureType = TextureImporterType.NormalMap; nImp.SaveAndReimport(); nTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/mortar_normal.png"); }
        var oImp = AssetImporter.GetAtPath(texDir + "/mortar_orm.png") as TextureImporter;
        if (oImp != null) { oImp.sRGBTexture = false; oImp.SaveAndReimport(); oTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/mortar_orm.png"); }

        var matDir = GenDir + "/MortarPestle_CC0";
        if (!AssetDatabase.IsValidFolder(matDir)) AssetDatabase.CreateFolder(GenDir, "MortarPestle_CC0");
        foreach (var item in new[] { "MortarBowl", "Pestle" })
        {
            var mp = matDir + "/M_" + item + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, mp); }
            mat.SetTexture("_BaseMap", dTex);
            mat.SetTexture("_NormalMap", nTex);
            mat.SetFloat("_NormalScale", 0.7f);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.45f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);

            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/" + item + ".fbx");
            if (src == null) { Log("MISSING FBX " + item); continue; }
            var inst = (GameObject)UnityEngine.Object.Instantiate(src);
            inst.name = item;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                var cr = r.GetComponent<Collider>();
                if (cr != null) UnityEngine.Object.DestroyImmediate(cr);
            }
            PrefabUtility.SaveAsPrefabAsset(inst, ModelDir + "/Prefabs/" + item + ".prefab");
            var b = GetBounds(inst);
            Log(item + " size=" + b.size + " minY=" + b.min.y);
            UnityEngine.Object.DestroyImmediate(inst);
        }
        AssetDatabase.SaveAssets();
        Log("=== END BUILD SPLIT MORTAR ===");
    }

    [MenuItem("Tools/Art/BSL2/927 Shot Mortar Close")]
    public static void ShotMortar()
    {
        ShotTo("model_fill_mortar_close.png", new Vector3(-4.05f, 1.02f, 3.50f), new Vector3(-4.05f, 0.93f, 3.70f), 24f, 1000, 700);
    }
}
