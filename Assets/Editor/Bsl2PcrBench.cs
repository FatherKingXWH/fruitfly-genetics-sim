using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Bsl2PcrBench
{
    const string ModelDir = "Assets/Scene/Test/Models/EndPointPCR";
    const string LogPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_pcr_bench.txt";

    static void Log(string s)
    {
        try { File.AppendAllText(LogPath, s + "\n", System.Text.Encoding.UTF8); }
        catch { Debug.Log("[Bsl2PcrBench] " + s); }
    }

    [MenuItem("Tools/Art/BSL2/850 Probe PCR Assets")]
    public static void Probe()
    {
        File.WriteAllText(LogPath, "=== PROBE " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var guids = AssetDatabase.FindAssets("t:Model", new[] { ModelDir });
        Log("models: " + guids.Length);
        foreach (var g in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            Log("--- " + path + " importer=" + (imp != null));
            if (imp != null)
            {
                Log("  materialImportMode=" + imp.materialImportMode + " materialLocation=" + imp.materialLocation
                    + " globalScale=" + imp.globalScale);
                try
                {
                    var p = imp.GetType().GetProperty("sourceTextureInformation",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    if (p != null)
                    {
                        var arr = p.GetValue(imp) as Array;
                        Log("  embeddedTextures=" + (arr == null ? -1 : arr.Length));
                    }
                    else Log("  sourceTextureInformation prop not found");
                }
                catch (Exception e) { Log("  embeddedTextures ERR " + e.Message); }
            }
            if (go == null) continue;
            var r = go.GetComponentInChildren<Renderer>();
            if (r != null)
            {
                var b = r.bounds;
                Log("  bounds center=" + b.center + " extents=" + b.extents);
                Log("  mats=" + string.Join(" | ", r.sharedMaterials.Select(m => m == null ? "NULL" : m.name + "(" + m.shader.name + ")")));
            }
            DumpHier(go.transform, 0, 3);
        }
        Log("=== END PROBE ===");
    }

    [MenuItem("Tools/Art/BSL2/851 Extract PCR Textures")]
    public static void ExtractTextures()
    {
        File.WriteAllText(LogPath, "=== EXTRACT " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var guids = AssetDatabase.FindAssets("t:Model", new[] { ModelDir });
        foreach (var g in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) continue;
            var name = Path.GetFileNameWithoutExtension(path);
            var texDir = ModelDir + "/Textures/" + name;
            bool ok = false;
            try { ok = imp.ExtractTextures(texDir); }
            catch (Exception e) { Log(name + " EXTRACT ERR " + e.Message); continue; }
            Log(name + " extractOk=" + ok);
        }
        AssetDatabase.Refresh();
        foreach (var g in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var name = Path.GetFileNameWithoutExtension(path);
            var texDir = ModelDir + "/Textures/" + name;
            var tguids = AssetDatabase.FindAssets("t:Texture2D", new[] { texDir });
            Log("  " + name + " textures=" + tguids.Length);
            foreach (var tg in tguids) Log("    " + Path.GetFileName(AssetDatabase.GUIDToAssetPath(tg)));
        }
        Log("=== END EXTRACT ===");
    }

    static readonly HashSet<string> AltStates = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Lid_Open", "Cycler_HeatedLid_Opened", "Screen_Run", "Cap_Open", "Caps_Open",
        "Liquid_Blue", "Pellet", "Tips_Partial", "Lid_Off", "Tubes_On_Ice",
        "Samples_Loaded", "Migration_Mid", "Migration_End", "Running_Bubbles",
        "Gel_Liquid", "Gel_Wells", "Comb15", "Door_Open", "Light_On", "Screen_Image",
        "Flask_Inside", "Screen_Time", "UV_On"
    };

    static Material MakeMat(string baseName, string matName, Texture2D tex, bool isGlass, bool isUi)
    {
        var dir = "Assets/Scene/Test/Generated/PCR/" + baseName;
        if (!AssetDatabase.IsValidFolder(dir))
        {
            var parent = "Assets/Scene/Test/Generated/PCR";
            if (!AssetDatabase.IsValidFolder(parent)) AssetDatabase.CreateFolder("Assets/Scene/Test/Generated", "PCR");
            AssetDatabase.CreateFolder(parent, baseName);
        }
        var path = dir + "/" + matName + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_BaseMap", tex);
        mat.SetTexture("_EmissionMap", tex);
        mat.SetColor("_BaseColor", Color.white);
        if (isUi)
        {
            mat.SetColor("_EmissionColor", Color.white * 1.2f);
            mat.EnableKeyword("_EMISSION");
        }
        else
        {
            mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
        }
        if (isGlass)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = 3000;
        }
        else
        {
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_ZWrite", 1f);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = 2000;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    [MenuItem("Tools/Art/BSL2/852 Build PCR Prefabs")]
    public static void BuildPrefabs()
    {
        File.WriteAllText(LogPath, "=== BUILD PREFABS " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var prefabDir = ModelDir + "/Prefabs";
        if (!AssetDatabase.IsValidFolder(prefabDir)) AssetDatabase.CreateFolder(ModelDir, "Prefabs");

        var guids = AssetDatabase.FindAssets("t:Model", new[] { ModelDir });
        foreach (var g in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var name = Path.GetFileNameWithoutExtension(path);
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) continue;
            var texDir = ModelDir + "/Textures/" + name;
            var texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { texDir });
            if (texGuids.Length == 0)
            {
                try { imp.ExtractTextures(texDir); }
                catch (Exception e) { Log(name + " EXTRACT ERR " + e.Message); continue; }
                AssetDatabase.Refresh();
                texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { texDir });
            }
            Texture2D tex = null;
            if (texGuids.Length > 0)
            {
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(texGuids[0]));
                if (tex != null)
                {
                    var timp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) as TextureImporter;
                    if (timp != null && !timp.alphaIsTransparency)
                    {
                        timp.alphaIsTransparency = true;
                        timp.SaveAndReimport();
                    }
                }
            }
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null) { Log(name + " load null"); continue; }
            var inst = (GameObject)UnityEngine.Object.Instantiate(src);
            inst.name = name;
            var matMap = new Dictionary<string, Material>();
            int changed = 0;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    if (m.name == "collider") continue;
                    if (!matMap.TryGetValue(m.name, out var nm))
                    {
                        bool isGlass = m.name.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0;
                        bool isUi = m.name.StartsWith("ui_", StringComparison.OrdinalIgnoreCase);
                        nm = MakeMat(name, m.name, tex, isGlass, isUi);
                        matMap[m.name] = nm;
                    }
                    mats[i] = nm;
                    changed++;
                }
                r.sharedMaterials = mats;
            }
            int hidden = 0;
            foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
            {
                bool isCol = t.name == "colliders" || t.name.StartsWith("#collider_", StringComparison.OrdinalIgnoreCase);
                if (AltStates.Contains(t.name) || isCol) { t.gameObject.SetActive(false); hidden++; }
                var cr = t.GetComponent<Collider>();
                if (cr != null) UnityEngine.Object.DestroyImmediate(cr);
            }
            var rr = inst.GetComponentsInChildren<Renderer>(true).Where(x => x.enabled && x.gameObject.activeInHierarchy).ToArray();
            Bounds b = new Bounds();
            bool first = true;
            foreach (var x in rr)
            {
                if (first) { b = x.bounds; first = false; }
                else b.Encapsulate(x.bounds);
            }
            var ppath = prefabDir + "/" + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(inst, ppath);
            UnityEngine.Object.DestroyImmediate(inst);
            Log(name + " tex=" + (tex == null ? "NULL" : tex.name) + " mats=" + matMap.Count
                + " slots=" + changed + " hidden=" + hidden
                + " size=" + (first ? "none" : (b.size.x.ToString("F3") + "x" + b.size.y.ToString("F3") + "x" + b.size.z.ToString("F3")))
                + " minY=" + (first ? "none" : b.min.y.ToString("F3")));
        }
        AssetDatabase.SaveAssets();
        Log("=== END BUILD PREFABS ===");
    }

    class Placement
    {
        public string Prefab, Label, HostRack = null;
        public float X, Y, Z, RotY, Pitch, HoleX, HoleZ;
        public Placement(string prefab, string label, float x, float z, float rotY = 0f, float y = 0.90f, float pitch = 0f)
        { Prefab = prefab; Label = label; X = x; Y = y; Z = z; RotY = rotY; Pitch = pitch; }
        //  seated tube: hole offset relative to its host rack origin
        public Placement(string prefab, string label, string hostRack, float holeX, float holeZ)
        { Prefab = prefab; Label = label; HostRack = hostRack; HoleX = holeX; HoleZ = holeZ; Y = 0.90f; }
    }

    static Placement[] BenchLayout()
    {
        return new[]
        {
            // 长红框 X≈[-4.9,+1.85]，按 10-01→10-04 流程从左往右舒展
            // 10-01 DNA 提取：三个 24 孔管架前后竖排（z=3.38/3.52/3.66），教学管全部插孔，架前各一块居中中文标签
            new Placement("C07_RACK24_MicrotubeRack_24Place", "10-01_样本管架", -3.90f, 3.38f),
            new Placement("C05_MT15_Microtube_1.5mL_FlipCap", "10-01_样本管", "10-01_样本管架", -0.048f, -0.024f),
            new Placement("C05_MT15_Microtube_1.5mL_FlipCap", "10-01_裂解液管", "10-01_样本管架", -0.048f, -0.008f),
            new Placement("C05_MT15_Microtube_1.5mL_FlipCap", "10-01_DNA收集管", "10-01_样本管架", -0.048f, 0.008f),
            new Placement("C07_RACK24_MicrotubeRack_24Place_Blue", "10-01_试剂管架", -3.90f, 3.52f),
            new Placement("C05_MT15_Microtube_1.5mL_FlipCap", "10-02_DNA模板管", "10-01_试剂管架", -0.048f, -0.024f),
            new Placement("C05_MT15_Microtube_1.5mL_FlipCap", "10-02_引物管", "10-01_试剂管架", -0.048f, -0.008f),
            new Placement("C05_MT15_Microtube_1.5mL_FlipCap", "10-02_反应液管", "10-01_试剂管架", -0.048f, 0.008f),
            new Placement("C07_RACK24_MicrotubeRack_24Place_Orange", "10-01_Marker管架", -3.90f, 3.66f),
            new Placement("C05_MT15_Microtube_1.5mL_FlipCap", "10-04_DNA_Marker管", "10-01_Marker管架", -0.048f, -0.008f),
            new Placement("C05_MT15_Microtube_1.5mL_FlipCap", "10-04_上样染料管", "10-01_Marker管架", -0.048f, 0.008f),
            // 10-01 辅助工位：前后分排
            new Placement("C01_P200_Micropipette_P200_FilterTip", "10-01_移液器P200", -3.30f, 3.34f, 0f, 0.918f, 90f),
            new Placement("C04_T200_FilterTipRack_96x200uL", "10-01_吸头盒200", -3.25f, 3.58f),
            // 10-02 PCR 体系配制：96 孔 PCR 管架（单管入孔）
            new Placement("C07_PCRRACK_PCR_Rack_96Well_withLid", "10-02_PCR管架", -2.90f, 3.52f),
            new Placement("C06_PCR1_PCR_Tube_0.2mL_Single", "10-02_PCR单管", "10-02_PCR管架", 0.0225f, -0.0315f),
            new Placement("C01_P20_Micropipette_P20_FilterTip", "10-02_移液器P20", -2.40f, 3.34f, 0f, 0.918f, 90f),
            new Placement("C04_T20_FilterTipRack_96x20uL", "10-02_吸头盒20", -2.35f, 3.58f),
            new Placement("P03_KIT_PCR_ReagentKit_Box", "10-02_PCR试剂盒", -1.95f, 3.70f),
            // 10-03 PCR 程序设置
            new Placement("P02_CYCLER_ThermalCycler_96Well", "10-03_PCR仪", -1.30f, 3.56f, 180f),
            // 10-04 凝胶电泳
            new Placement("G06_STAIN_DNA_GelStain_DropperBottle", "10-04_DNA染色剂滴瓶", -0.30f, 3.34f),
            new Placement("G07_CASTING_GelCastingSet_Tray_Combs", "10-04_制胶套件", -0.18f, 3.68f),
            new Placement("G08_TANK_GelElectrophoresisTank_Horizontal", "10-04_电泳槽", 0.22f, 3.48f, 180f),
            new Placement("G09_POWER_ElectrophoresisPowerSupply_300V", "10-04_电泳电源", 0.70f, 3.62f, 180f),
            new Placement("G11_GELDOC_GelDocumentationSystem_BlueLight", "10-04_凝胶成像仪", 1.25f, 3.50f, 180f, 0.900f)
        };
    }

    static readonly Dictionary<string, string> RackLabelTexts = new Dictionary<string, string>
    {
        { "10-01_样本管架", "样本管架 1.5mL" },
        { "10-01_试剂管架", "试剂管架 1.5mL" },
        { "10-01_Marker管架", "Marker管架" },
        { "10-02_PCR管架", "PCR管架 0.2mL" }
    };

    [Serializable] class V2 { public float x, y; }
    [Serializable] class Tri { public int a, b, c; }
    [Serializable] class LabelEntry { public string text; public List<V2> verts; public List<Tri> tris; public float aspect; }
    [Serializable] class LabelData { public List<LabelEntry> labels; }

    static Material MakeSolidMat(string name, Color col)
    {
        var dir = "Assets/Scene/Test/Generated/PCR/Labels";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Scene/Test/Generated/PCR", "Labels");
        var path = dir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
        mat.SetColor("_BaseColor", col);
        mat.SetColor("_EmissionColor", Color.black);
        mat.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Bounds AddRackLabel(Transform group, string rackLabel, float cx, float rackFrontZ,
        Dictionary<string, LabelEntry> glyphs, Material plateMat, Material textMat, ref int labelOverlaps)
    {
        if (!RackLabelTexts.TryGetValue(rackLabel, out var text)) return new Bounds();
        if (!glyphs.TryGetValue(text, out var g)) { Log("MISSING GLYPH " + text); return new Bounds(); }
        const float textH = 0.016f, padX = 0.008f, padZ = 0.005f, plateThick = 0.0020f;
        float textW = textH * g.aspect;
        float plateW = textW + padX * 2f, plateD = textH + padZ * 2f;
        float cz = rackFrontZ - 0.010f - plateD * 0.5f; // 管架前方留 10mm 间隙
        var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plate.name = "标签_" + text;
        plate.transform.SetParent(group, false);
        plate.transform.position = new Vector3(cx, 0.903f + plateThick * 0.5f, cz);
        plate.transform.localScale = new Vector3(plateW, plateThick, plateD);
        var pc = plate.GetComponent<Collider>();
        if (pc != null) UnityEngine.Object.DestroyImmediate(pc);
        plate.GetComponent<Renderer>().sharedMaterial = plateMat;

        var verts = new List<Vector3>(g.verts.Count);
        foreach (var v in g.verts)
            verts.Add(new Vector3(cx - textW * 0.5f + v.x * textH, 0.9054f, cz - textH * 0.5f + v.y * textH));
        var tris = new List<int>(g.tris.Count * 3);
        foreach (var t in g.tris)
        {
            int a = t.a, b = t.b, c = t.c;
            var n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (n.y < 0f) { int tmp = b; b = c; c = tmp; }
            tris.Add(a); tris.Add(b); tris.Add(c);
        }
        var mesh = new Mesh { name = "M_Label_" + rackLabel };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        var textGo = new GameObject("文字_" + text);
        textGo.transform.SetParent(group, false);
        textGo.AddComponent<MeshFilter>().sharedMesh = mesh;
        textGo.AddComponent<MeshRenderer>().sharedMaterial = textMat;
        // 几何自检：文字包围盒必须严格位于底板内，且垂直居中
        var tb = new Bounds(verts[0], Vector3.zero);
        foreach (var v in verts) tb.Encapsulate(v);
        float mx = Mathf.Min(tb.min.x - (cx - plateW * 0.5f), (cx + plateW * 0.5f) - tb.max.x);
        float mz = Mathf.Min(tb.min.z - (cz - plateD * 0.5f), (cz + plateD * 0.5f) - tb.max.z);
        float centerErr = Mathf.Abs((tb.min.z + tb.max.z) * 0.5f - cz);
        if (mx < 0.002f || mz < 0.002f || centerErr > 0.0005f) labelOverlaps++;
        Log("LABEL " + text + " centerX=" + cx.ToString("F4") + " centerZ=" + cz.ToString("F4")
            + " rackFrontZ=" + rackFrontZ.ToString("F4")
            + " plate=" + plateW.ToString("F4") + "x" + plateD.ToString("F4")
            + " text=" + textW.ToString("F4") + "x" + textH.ToString("F4")
            + " marginX=" + mx.ToString("F4") + " marginZ=" + mz.ToString("F4") + " centerErr=" + centerErr.ToString("F5"));
        return new Bounds(new Vector3(cx, 0.9040f, cz), new Vector3(plateW, plateThick, plateD));
    }

    [MenuItem("Tools/Art/BSL2/853 Lay Out PCR Bench")]
    public static void LayOut()
    {
        File.WriteAllText(LogPath, "=== LAY OUT " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var groupName = "Group_分子标记分析台";
        var old = GameObject.Find(groupName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var group = new GameObject(groupName);
        group.transform.position = Vector3.zero;
        var prefabDir = ModelDir + "/Prefabs";
        var boxes = new List<(string Name, string Host, Bounds Box)>();
        var rackPos = new Dictionary<string, Vector3>();
        var rackRot = new Dictionary<string, Quaternion>();
        var rackYaw = new Dictionary<string, float>();
        var placedLabels = new List<(string Name, float Cx, float FrontZ)>();
        int ok = 0, fail = 0;
        foreach (var p in BenchLayout())
        {
            var pp = prefabDir + "/" + p.Prefab + ".prefab";
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(pp);
            if (pf == null) { Log("MISSING " + pp); fail++; continue; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            inst.name = p.Label;
            inst.transform.SetParent(group.transform, false);
            var baseRot = inst.transform.localRotation;
            var rot = Quaternion.Euler(0f, p.RotY, p.Pitch) * baseRot;
            if (p.HostRack != null)
            {
                if (!rackPos.TryGetValue(p.HostRack, out var hp)) { Log("MISSING HOST " + p.HostRack); fail++; UnityEngine.Object.DestroyImmediate(inst); continue; }
                inst.transform.position = hp + Quaternion.Euler(0f, rackYaw[p.HostRack], 0f) * new Vector3(p.HoleX, 0f, p.HoleZ);
                inst.transform.localRotation = rackRot[p.HostRack];
            }
            else
            {
                inst.transform.position = new Vector3(p.X, p.Y, p.Z);
                inst.transform.localRotation = rot;
                rackPos[p.Label] = inst.transform.position;
                rackRot[p.Label] = rot;
                rackYaw[p.Label] = p.RotY;
            }
            Undo.RegisterCreatedObjectUndo(inst, "PCR bench place");
            var rr = inst.GetComponentsInChildren<Renderer>(true)
                .Where(x => x.enabled && x.gameObject.activeInHierarchy).ToArray();
            if (rr.Length > 0)
            {
                var b = rr[0].bounds;
                for (int i = 1; i < rr.Length; i++) b.Encapsulate(rr[i].bounds);
                boxes.Add((p.Label, p.HostRack, b));
                if (RackLabelTexts.ContainsKey(p.Label)) placedLabels.Add((p.Label, b.center.x, b.min.z));
            }
            ok++;
        }
        // 重叠检查（XZ 投影，允许 1mm 容差；管内插孔与其宿主管架属预期包含）
        int overlaps = 0;
        for (int i = 0; i < boxes.Count; i++)
            for (int j = i + 1; j < boxes.Count; j++)
            {
                var a = boxes[i].Box; var b = boxes[j].Box;
                float dx = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
                float dz = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);
                if (dx > 0.001f && dz > 0.001f)
                {
                    bool expected = boxes[i].Host == boxes[j].Name || boxes[j].Host == boxes[i].Name
                        || (boxes[i].Host != null && boxes[i].Host == boxes[j].Host);
                    Log((expected ? "HOSTED " : "OVERLAP ") + boxes[i].Name + " <-> " + boxes[j].Name
                        + " dx=" + dx.ToString("F3") + " dz=" + dz.ToString("F3"));
                    if (!expected) overlaps++;
                }
            }
        // 管架前方中文标签
        var jsonPath = "Assets/Scene/Test/Generated/PCR/labels.json";
        var data = JsonUtility.FromJson<LabelData>(File.ReadAllText(jsonPath, System.Text.Encoding.UTF8));
        var glyphs = data.labels.ToDictionary(x => x.text);
        var plateMat = MakeSolidMat("M_Label_Plate", new Color(0.98f, 0.98f, 0.96f, 1f));
        plateMat.shader = Shader.Find("Universal Render Pipeline/Unlit");
        plateMat.SetColor("_BaseColor", new Color(0.98f, 0.98f, 0.96f, 1f));
        var textMat = MakeSolidMat("M_Label_Text", new Color(0.03f, 0.04f, 0.06f, 1f));
        textMat.shader = Shader.Find("Universal Render Pipeline/Unlit");
        textMat.SetColor("_BaseColor", new Color(0.03f, 0.04f, 0.06f, 1f));
        int labelBad = 0;
        foreach (var kv in placedLabels)
        {
            var lb = AddRackLabel(group.transform, kv.Name, kv.Cx, kv.FrontZ, glyphs, plateMat, textMat, ref labelBad);
            boxes.Add(("标签_" + kv.Name, null, lb));
        }
        Log("placed=" + ok + " fail=" + fail + " overlaps=" + overlaps + " labels=" + placedLabels.Count + " labelBad=" + labelBad);
        foreach (var kv in boxes)
            Log("  " + kv.Name + " x[" + kv.Box.min.x.ToString("F3") + "," + kv.Box.max.x.ToString("F3")
                + "] y[" + kv.Box.min.y.ToString("F3") + "," + kv.Box.max.y.ToString("F3")
                + "] z[" + kv.Box.min.z.ToString("F3") + "," + kv.Box.max.z.ToString("F3") + "]");
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        Log("=== END LAY OUT ===");
    }

    [MenuItem("Tools/Art/BSL2/858 Build Colored Racks")]
    public static void BuildColoredRacks()
    {
        File.WriteAllText(LogPath, "=== BUILD COLORED RACKS " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        const string baseName = "C07_RACK24_MicrotubeRack_24Place";
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Prefabs/" + baseName + ".prefab");
        if (pf == null) { Log("MISSING BASE PREFAB"); return; }
        var texDir = ModelDir + "/Textures/" + baseName;
        foreach (var col in new[] { "Blue", "Orange" })
        {
            var texPath = texDir + "/MicrotubeRack_24Place_" + col.ToLower() + ".png";
            var timp = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (timp != null && !timp.alphaIsTransparency)
            {
                timp.alphaIsTransparency = true;
                timp.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null) { Log("MISSING TEX " + texPath); continue; }
            var mat = MakeMat(baseName, "MicrotubeRack_24Place_" + col + "__baked", tex, false, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            int changed = 0;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name.StartsWith("MicrotubeRack_24Place__baked")) { mats[i] = mat; changed++; }
                r.sharedMaterials = mats;
            }
            var ppath = ModelDir + "/Prefabs/" + baseName + "_" + col + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(inst, ppath);
            UnityEngine.Object.DestroyImmediate(inst);
            Log("BUILT " + ppath + " mat=" + mat.name + " changed=" + changed);
        }
        AssetDatabase.SaveAssets();
        Log("=== END BUILD COLORED RACKS ===");
    }

    [MenuItem("Tools/Art/BSL2/854 PCR Bench Shot")]
    public static void BenchShot()
    {
        var camGo = new GameObject("_PCRBenchShotCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.75f, 0.78f, 0.80f, 1f);
        cam.transform.position = new Vector3(-0.45f, 1.42f, 0.10f);
        cam.transform.LookAt(new Vector3(-0.45f, 1.02f, 3.55f));
        cam.fieldOfView = 62f;
        cam.nearClipPlane = 0.05f;
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        var outPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/pcr_bench_after_20261231.png";
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(camGo);
        Log("SHOT " + outPath);
    }

    [MenuItem("Tools/Art/BSL2/855 PCR Bench Closeup Shot")]
    public static void BenchCloseup()
    {
        var camGo = new GameObject("_PCRBenchCloseupCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.75f, 0.78f, 0.80f, 1f);
        cam.transform.position = new Vector3(-0.30f, 1.30f, 1.85f);
        cam.transform.LookAt(new Vector3(-0.30f, 0.96f, 3.55f));
        cam.fieldOfView = 58f;
        cam.nearClipPlane = 0.05f;
        var rt = new RenderTexture(2200, 760, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        var outPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/pcr_bench_closeup_20261231.png";
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(camGo);
        Log("SHOT " + outPath);
    }

    [MenuItem("Tools/Art/BSL2/856 Probe Rack Geometry")]
    public static void ProbeRackGeometry()
    {
        File.WriteAllText(LogPath, "=== PROBE RACK GEOMETRY " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        var names = new[] {
            "C07_RACK24_MicrotubeRack_24Place", "C07_PCRRACK_PCR_Rack_96Well_withLid",
            "C05_MT15_Microtube_1.5mL_FlipCap", "C06_PCR1_PCR_Tube_0.2mL_Single",
            "G10_LADDER_DNA_Ladder_and_LoadingDye_Tubes", "C04_T200_FilterTipRack_96x200uL"
        };
        foreach (var n in names)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Prefabs/" + n + ".prefab");
            if (pf == null) { Log("MISSING " + n); continue; }
            var inst = (GameObject)UnityEngine.Object.Instantiate(pf);
            inst.transform.position = Vector3.zero;
            Log("--- " + n + " rootRot=" + inst.transform.localRotation);
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                var r = t.GetComponent<Renderer>();
                string bstr = "";
                if (r != null && r.enabled && t.gameObject.activeInHierarchy)
                {
                    var b = r.bounds;
                    bstr = " B[" + b.min.ToString("F4") + " .. " + b.max.ToString("F4") + "] mats=" +
                        string.Join(",", r.sharedMaterials.Select(m => m == null ? "NULL" : m.name));
                }
                Log("  " + t.name + " lp=" + t.localPosition.ToString("F4") + " rot=" + t.localRotation + bstr);
            }
            UnityEngine.Object.DestroyImmediate(inst);
        }
        Log("=== END PROBE RACK GEOMETRY ===");
    }

    [MenuItem("Tools/Art/BSL2/857 Probe Tube Holes")]
    public static void ProbeTubeHoles()
    {
        File.WriteAllText(LogPath, "=== PROBE TUBE HOLES " + DateTime.Now + " ===\n", System.Text.Encoding.UTF8);
        foreach (var n in new[] { "C07_RACK24_MicrotubeRack_24Place", "C07_PCRRACK_PCR_Rack_96Well_withLid", "G10_LADDER_DNA_Ladder_and_LoadingDye_Tubes" })
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Prefabs/" + n + ".prefab");
            if (pf == null) continue;
            var inst = (GameObject)UnityEngine.Object.Instantiate(pf);
            inst.transform.position = Vector3.zero;
            Log("--- " + n);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var me = mf.sharedMesh;
                var verts = me.vertices;
                var m = r.transform.localToWorldMatrix;
                var pts = new List<Vector3>();
                for (int i = 0; i < verts.Length; i++) pts.Add(m.MultiplyPoint3x4(verts[i]));
                float ymin = pts.Min(p => p.y), ymax = pts.Max(p => p.y);
                Log("  " + r.name + " verts=" + verts.Length + " y[" + ymin.ToString("F4") + "," + ymax.ToString("F4") + "]");
                // 靠近底面的顶点做 XZ 聚类（管底圆）
                var low = pts.Where(p => p.y < ymin + 0.0015f).ToList();
                var clusters = new List<List<Vector3>>();
                foreach (var p in low)
                {
                    List<Vector3> hit = null;
                    foreach (var c in clusters)
                        if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(c[0].x, c[0].z)) < 0.0025f) { hit = c; break; }
                    if (hit == null) { hit = new List<Vector3>(); clusters.Add(hit); }
                    hit.Add(p);
                }
                Log("    lowClusters=" + clusters.Count);
                foreach (var c in clusters.Take(40))
                    Log("      (" + c.Average(p => p.x).ToString("F4") + ", " + c.Average(p => p.z).ToString("F4") + ") n=" + c.Count);
            }
            UnityEngine.Object.DestroyImmediate(inst);
        }
        Log("=== END PROBE TUBE HOLES ===");
    }

    [MenuItem("Tools/Art/BSL2/859 Rack Labels Shot")]
    public static void RackLabelsShot()
    {
        var camGo = new GameObject("_RackLabelsShotCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.75f, 0.78f, 0.80f, 1f);
        cam.transform.position = new Vector3(-1.20f, 1.26f, 2.36f);
        cam.transform.LookAt(new Vector3(-1.20f, 0.92f, 3.48f));
        cam.fieldOfView = 50f;
        cam.nearClipPlane = 0.05f;
        var rt = new RenderTexture(2200, 700, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        var outPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/pcr_rack_labels_20261231.png";
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(camGo);
        Log("SHOT " + outPath);
    }

    [MenuItem("Tools/Art/BSL2/860 Rack Hole Check Shot")]
    public static void RackHoleCheckShot()
    {
        var camGo = new GameObject("_RackHoleCheckCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.75f, 0.78f, 0.80f, 1f);
        cam.transform.position = new Vector3(-2.224f, 2.10f, 3.10f);
        cam.transform.LookAt(new Vector3(-2.224f, 0.90f, 3.52f));
        cam.fieldOfView = 34f;
        cam.nearClipPlane = 0.05f;
        var rt = new RenderTexture(1000, 900, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        var outPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/pcr_rack_hole_check_20261231.png";
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(camGo);
        Log("SHOT " + outPath);
    }

    [MenuItem("Tools/Art/BSL2/861 Right Racks Shot")]
    public static void RightRacksShot()
    {
        var camGo = new GameObject("_RightRacksCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.75f, 0.78f, 0.80f, 1f);
        cam.transform.position = new Vector3(0.18f, 1.22f, 2.55f);
        cam.transform.LookAt(new Vector3(0.18f, 0.94f, 3.50f));
        cam.fieldOfView = 52f;
        cam.nearClipPlane = 0.05f;
        var rt = new RenderTexture(2200, 600, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        var outPath = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件/pcr_right_racks_20261231.png";
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(camGo);
        Log("SHOT " + outPath);
    }

    static void DumpHier(Transform t, int depth, int maxDepth)
    {
        if (depth > maxDepth) return;
        var r = t.GetComponent<Renderer>();
        string extra = "";
        if (r != null)
        {
            var mats = r.sharedMaterials;
            var names = new List<string>();
            foreach (var m in mats)
            {
                if (m == null) { names.Add("NULL"); continue; }
                var bm = m.GetTexture("_BaseMap");
                var em = m.GetTexture("_EmissionMap");
                names.Add(m.name + "/" + m.shader.name + "/base=" + (bm == null ? "null" : bm.name) + "/emi=" + (em == null ? "null" : em.name));
            }
            extra = " [R: " + string.Join(" ; ", names) + "]";
        }
        Log(new string(' ', depth * 2) + t.name + extra);
        foreach (Transform c in t) DumpHier(c, depth + 1, maxDepth);
    }
}
