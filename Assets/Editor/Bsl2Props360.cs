using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// 360 诊断：BSC 内外材质 + 培养基配制台道具（烧杯/天平/原料瓶/加热设备）
public static class Bsl2Props360
{
    const string WORK = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work";
    const string LOG = WORK + "/bsl2_props360.txt";
    const string OUT = WORK + "/shots/props360_20261229";
    static readonly StringBuilder sb = new StringBuilder();

    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { Directory.CreateDirectory(WORK); File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }
    static string F(float v) { return v.ToString("F4", CultureInfo.InvariantCulture); }
    static string GetPath(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

    static void DumpMat(Material m, string prefix)
    {
        if (m == null) { L(prefix + "null"); return; }
        L(prefix + m.name + "  shader=" + m.shader.name + "  queue=" + m.renderQueue);
        string[] keys = { "_BaseColor", "_Color", "_Metallic", "_Smoothness", "_Glossiness", "_Alpha",
            "_Surface", "_Blend", "_Mode", "_SrcBlend", "_DstBlend", "_ZWrite", "_Cull",
            "_ReflectionStrength", "_F0", "_FresnelPower", "_GlassColor", "_EmissionColor", "_GIWeight",
            "_Tint", "_TintBrightness", "_EdgeOpacity",
            "_BaseMap", "_NormalMap", "_SmoothnessMap", "_MetallicGlossMap", "_Cutoff", "_EnvironmentReflections" };
        foreach (var k in keys)
        {
            if (!m.HasProperty(k)) continue;
            var p = m.shader.FindPropertyIndex(k);
            if (p < 0) continue;
            var type = m.shader.GetPropertyType(p);
            if (type == UnityEngine.Rendering.ShaderPropertyType.Color)
                L(prefix + "  " + k + " = " + m.GetColor(k).ToString("F3"));
            else if (type == UnityEngine.Rendering.ShaderPropertyType.Float || type == UnityEngine.Rendering.ShaderPropertyType.Range)
                L(prefix + "  " + k + " = " + F(m.GetFloat(k)));
            else if (type == UnityEngine.Rendering.ShaderPropertyType.Texture)
            {
                var tx = m.GetTexture(k);
                L(prefix + "  " + k + " = " + (tx == null ? "null" : tx.name));
            }
        }
        L(prefix + "  keywords=" + string.Join(",", m.shaderKeywords));
    }

    static void DumpRenderer(MeshRenderer r)
    {
        if (r == null) return;
        var mf = r.GetComponent<MeshFilter>();
        var mesh = mf != null ? mf.sharedMesh : null;
        L("------------------------------------------------------------");
        L("[OBJ] " + r.name + "  path=" + GetPath(r.transform) + "  active=" + r.gameObject.activeInHierarchy);
        L("  pos=" + r.transform.position.ToString("F3") + "  rot=" + r.transform.eulerAngles.ToString("F1")
            + "  scale=" + r.transform.lossyScale.ToString("F3"));
        L("  bounds c=" + r.bounds.center.ToString("F3") + " s=" + r.bounds.size.ToString("F3"));
        L("  lm=" + r.lightmapIndex + " so=" + r.lightmapScaleOffset.ToString("F5")
            + " scaleInLM=" + F(r.scaleInLightmap) + " probeUsage=" + r.reflectionProbeUsage
            + " receiveGI=" + r.receiveGI + " shadow=" + r.shadowCastingMode);
        L("  mesh=" + (mesh == null ? "null" : mesh.name + " tris=" + (mesh.triangles.Length / 3) + " sub=" + mesh.subMeshCount));
        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++) DumpMat(mats[i], "  [" + i + "] ");
    }

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov, bool post)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("__f360cam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 80f;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);
            var src = Camera.main;
            var sd = src != null ? src.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null;
            var dd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (sd != null) { dd.renderShadows = sd.renderShadows; dd.antialiasing = sd.antialiasing; dd.antialiasingQuality = sd.antialiasingQuality; }
            dd.renderPostProcessing = post;
            if (post && src != null)
            {
                var vol = src.GetComponent<UnityEngine.Rendering.Volume>();
                if (vol != null && vol.sharedProfile != null)
                {
                    var v2 = go.AddComponent<UnityEngine.Rendering.Volume>();
                    v2.sharedProfile = vol.sharedProfile; v2.weight = vol.weight; v2.priority = vol.priority;
                }
            }
            int w = 1280, h = 800;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex); rt.Release();
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    [MenuItem("Tools/Art/BSL2/360 Dump Props And BSC")]
    static void DumpAll()
    {
        sb.Length = 0;
        L("== 360 dump props and BSC " + DateTime.Now.ToString("s"));
        try
        {
            L("SCENE=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                if (r.name.Contains("E01_BSC") || r.name.Contains("E02_BSC") || r.name.Contains("G01_") || r.name.Contains("Weighing") || r.name.Contains("Spatula"))
                    DumpRenderer(r);
            }
            var grp = GameObject.Find("Group_培养基配制台");
            if (grp != null)
            {
                foreach (var r in grp.GetComponentsInChildren<MeshRenderer>(true)) DumpRenderer(r);
            }
            L("== 自定义玻璃/器皿材质资产 ==");
            var guids = AssetDatabase.FindAssets("t:Material");
            foreach (var g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                bool hit = p.IndexOf("Glass", StringComparison.OrdinalIgnoreCase) >= 0
                    || p.IndexOf("Liquid", StringComparison.OrdinalIgnoreCase) >= 0
                    || p.IndexOf("Beaker", StringComparison.OrdinalIgnoreCase) >= 0
                    || p.IndexOf("MediaBottle", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!hit) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) continue;
                L("---- " + p);
                DumpMat(m, "  ");
            }
            // 基线截图：BSC 双柜 + 配制台
            var e01 = GameObject.Find("E01_BSC_ClassII_A2_1200");
            var e02 = GameObject.Find("E02_BSC_ClassII_A2_1200");
            if (e01 != null && e02 != null)
            {
                Vector3 c = (e01.transform.position + e02.transform.position) * 0.5f + new Vector3(0, 1.25f, 0);
                Vector3 pos = c + new Vector3(2.6f, 0.55f, -3.2f);
                Shot("bsc_before", pos, c, 52f, true);
                L("SHOT bsc_before cam=" + pos.ToString("F2") + " look=" + c.ToString("F2"));
            }
            if (grp != null)
            {
                Vector3 c = grp.transform.position + new Vector3(0, 0.95f, 0);
                Vector3 pos = c + new Vector3(0.2f, 1.05f, -1.85f);
                Shot("bench_before", pos, c, 52f, true);
                L("SHOT bench_before cam=" + pos.ToString("F2") + " look=" + c.ToString("F2"));
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[360] done -> " + LOG);
    }

    static MeshRenderer FindMR(string n)
    {
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            if (r.name == n) return r;
        return null;
    }

    static void Save()
    {
        var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
    }

    // ================= 361 E01 BSC 内壁材质统一为 E02 =================
    [MenuItem("Tools/Art/BSL2/361 Unify E01 BSC Inner Mat")]
    static void UnifyBsc()
    {
        sb.Length = 0;
        L("== 361 unify E01 BSC inner material to E02 " + DateTime.Now.ToString("s"));
        try
        {
            var src = FindMR("E02_BSC_WorkZone");
            var dst = FindMR("E01_BSC_WorkZone");
            if (src == null || dst == null) { L("ERR missing WorkZone"); Flush(); return; }
            var sm = src.sharedMaterials;
            var dm = dst.sharedMaterials;
            int[] slots = { 0, 1, 2, 4 };
            foreach (int i in slots)
            {
                if (i >= sm.Length || i >= dm.Length) continue;
                L("  slot " + i + ": " + (dm[i] == null ? "null" : dm[i].name)
                    + "  ->  " + (sm[i] == null ? "null" : sm[i].name));
                dm[i] = sm[i];
            }
            dst.sharedMaterials = dm;
            Save();
            L("SAVED");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[361] done -> " + LOG);
    }

    // ================= 362 导入称量舟+药匙并摆放到配制台 =================
    const string SRC_WEIGH_FBX = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/out_endpoint_pcr/FBX/G01_WEIGH_WeighingBoat_and_Spatula/WeighingBoat_and_Spatula.fbx";
    const string DST_WEIGH_FBX = "Assets/Scene/Test/Models/G01_WEIGH_WeighingBoat_and_Spatula/WeighingBoat_and_Spatula.fbx";

    [MenuItem("Tools/Art/BSL2/362 Import Weigh Boat And Spatula")]
    static void ImportWeigh()
    {
        sb.Length = 0;
        L("== 362 import weighing boat and spatula " + DateTime.Now.ToString("s"));
        try
        {
            if (!File.Exists(SRC_WEIGH_FBX)) { L("ERR src fbx not found: " + SRC_WEIGH_FBX); Flush(); return; }
            string dir = Path.GetDirectoryName(DST_WEIGH_FBX);
            Directory.CreateDirectory(dir);
            File.Copy(SRC_WEIGH_FBX, DST_WEIGH_FBX, true);
            AssetDatabase.ImportAsset(DST_WEIGH_FBX, ImportAssetOptions.ForceUpdate);
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(DST_WEIGH_FBX);
            L("  asset root=" + (root == null ? "null" : root.name));
            if (root == null)
            {
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(DST_WEIGH_FBX))
                    L("  loaded: " + o.GetType().Name + " " + o.name);
                Flush(); return;
            }
            var grp = GameObject.Find("Group_培养基配制台");
            if (grp == null) { L("ERR group not found"); Flush(); return; }
            var old = grp.transform.Find("G01_WeighingBoat_and_Spatula");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(root);
            inst.name = "G01_WeighingBoat_and_Spatula";
            inst.transform.SetParent(grp.transform, false);
            // 放在电子天平(-1.593)与烧杯(-0.663)之间的台面空位
            inst.transform.position = new Vector3(-1.105f, 0.900f, -0.519f);
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            var rs = inst.GetComponentsInChildren<MeshRenderer>(true);
            L("  renderers=" + rs.Length + " pos=" + inst.transform.position.ToString("F3")
                + " localScale=" + inst.transform.localScale.ToString("F3"));
            foreach (var r in rs)
            {
                r.lightmapIndex = -1;
                r.lightmapScaleOffset = new Vector4(1, 1, 0, 0);
                var mf = r.GetComponent<MeshFilter>();
                var mesh = mf != null ? mf.sharedMesh : null;
                L("  [MR] " + r.name + " path=" + GetPath(r.transform));
                L("       bounds c=" + r.bounds.center.ToString("F3") + " s=" + r.bounds.size.ToString("F3"));
                L("       mesh=" + (mesh == null ? "null" : mesh.name + " tris=" + (mesh.triangles.Length / 3)));
                foreach (var m in r.sharedMaterials) DumpMat(m, "       mat ");
            }
            Save();
            L("SAVED");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[362] done -> " + LOG);
    }

    // ================= 363 烧杯/缓冲液可见度 =================
    [MenuItem("Tools/Art/BSL2/363 Fix Beaker Visibility")]
    static void FixBeaker()
    {
        sb.Length = 0;
        L("== 363 fix beaker visibility " + DateTime.Now.ToString("s"));
        try
        {
            var beaker = FindMR("E32_Beaker");
            var liquid = FindMR("E32_BufferSolution");
            if (beaker == null || liquid == null) { L("ERR missing beaker/liquid"); Flush(); return; }

            string pBeaker = "Assets/Scene/Test/Generated/M_Bsl2Beaker_Visible.mat";
            string pLiquid = "Assets/Scene/Test/Generated/M_Bsl2BufferSolution_Visible.mat";
            var srcGlass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/M_Bsl2Glass.mat");
            if (srcGlass == null) srcGlass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/M_Bsl2Glassware.mat");
            var srcLiq = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/M_Bsl2LiquidClear.mat");
            L("  srcGlass=" + (srcGlass == null ? "null" : srcGlass.name) + " srcLiq=" + (srcLiq == null ? "null" : srcLiq.name));
            if (srcGlass == null || srcLiq == null) { L("ERR missing source glass material"); Flush(); return; }

            var mBeaker = AssetDatabase.LoadAssetAtPath<Material>(pBeaker);
            if (mBeaker == null)
            {
                mBeaker = new Material(srcGlass);
                AssetDatabase.CreateAsset(mBeaker, pBeaker);
            }
            mBeaker.SetColor("_Tint", new Color(0.76f, 0.88f, 0.94f, 0.26f));
            mBeaker.SetFloat("_TintBrightness", 1.6f);
            mBeaker.SetFloat("_EdgeOpacity", 0.55f);
            mBeaker.SetFloat("_ReflectionStrength", 0.85f);
            mBeaker.SetFloat("_F0", 0.06f);
            mBeaker.SetFloat("_FresnelPower", 3.0f);
            EditorUtility.SetDirty(mBeaker);

            var mLiquid = AssetDatabase.LoadAssetAtPath<Material>(pLiquid);
            if (mLiquid == null)
            {
                mLiquid = new Material(srcLiq);
                AssetDatabase.CreateAsset(mLiquid, pLiquid);
            }
            mLiquid.SetColor("_Tint", new Color(0.62f, 0.84f, 0.95f, 0.34f));
            mLiquid.SetFloat("_TintBrightness", 1.5f);
            mLiquid.SetFloat("_EdgeOpacity", 0.42f);
            mLiquid.SetFloat("_ReflectionStrength", 0.45f);
            mLiquid.SetFloat("_F0", 0.03f);
            mLiquid.SetFloat("_FresnelPower", 3.0f);
            EditorUtility.SetDirty(mLiquid);
            AssetDatabase.SaveAssets();

            var bm = beaker.sharedMaterials; bm[0] = mBeaker; beaker.sharedMaterials = bm;
            var lm = liquid.sharedMaterials; lm[0] = mLiquid; liquid.sharedMaterials = lm;
            DumpMat(mBeaker, "  BEAKER ");
            DumpMat(mLiquid, "  LIQUID ");
            Save();
            L("SAVED");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[363] done -> " + LOG);
    }

    // ================= 364 验收截图 =================
    [MenuItem("Tools/Art/BSL2/364 Props Shots")]
    static void PropsShots()
    {
        sb.Length = 0;
        L("== 364 props shots " + DateTime.Now.ToString("s"));
        try
        {
            string tag = "after";
            string tagFile = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_props_tag.txt";
            if (File.Exists(tagFile)) tag = File.ReadAllText(tagFile).Trim();
            L("  tag=" + tag);
            Vector3 bscLook = new Vector3(-3.55f, 1.28f, -3.53f);
            Vector3 bscCam = new Vector3(-3.55f, 1.45f, -1.10f);
            Shot("bsc_" + tag, bscCam, bscLook, 58f, true);
            Vector3 bLook = new Vector3(-0.80f, 0.94f, -0.52f);
            Vector3 bCam = new Vector3(-0.85f, 1.42f, -1.95f);
            Shot("bench_" + tag, bCam, bLook, 55f, true);
            Shot("beaker_" + tag, new Vector3(-0.663f, 1.08f, 0.02f), new Vector3(-0.663f, 0.94f, -0.489f), 30f, true);
            L("  shots saved to " + OUT);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[364] done -> " + LOG);
    }

    // ================= 365 称量舟/药匙微调（顺序、离台高度、材质区分） =================
    [MenuItem("Tools/Art/BSL2/365 Tune Weigh Boat And Spatula")]
    static void TuneWeigh()
    {
        sb.Length = 0;
        L("== 365 tune weighing boat and spatula " + DateTime.Now.ToString("s"));
        try
        {
            var grp = GameObject.Find("Group_培养基配制台");
            var inst = grp != null ? grp.transform.Find("G01_WeighingBoat_and_Spatula") : null;
            if (inst == null) { L("ERR G01_WeighingBoat_and_Spatula not found"); Flush(); return; }
            // 源 FBX 为 Z-up：先绕 X -90° 放平到 XZ 台面，再绕 Y 180° 让称量舟在左、药匙在右
            inst.rotation = Quaternion.Euler(-90f, 180f, 0f);
            var p = inst.position; p.y = 0.900f; inst.position = p;
            L("  root pos=" + inst.position.ToString("F3") + " rot=" + inst.eulerAngles.ToString("F1"));

            var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/WeighingBoat_and_Spatula__baked.mat");
            if (src == null)
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.name == "WeighingBoat" && r.sharedMaterials.Length > 0 && r.sharedMaterials[0] != null)
                        { src = r.sharedMaterials[0]; break; }
            L("  src=" + (src == null ? "null" : src.name));

            string pBoat = "Assets/Scene/Test/Generated/M_G01_WeighingBoatWhite.mat";
            string pSpoon = "Assets/Scene/Test/Generated/M_G01_SpatulaMatteSteel.mat";
            var mBoat = AssetDatabase.LoadAssetAtPath<Material>(pBoat);
            if (mBoat == null) { mBoat = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mBoat, pBoat); }
            mBoat.SetColor("_BaseColor", new Color(0.90f, 0.91f, 0.90f, 1f));
            if (mBoat.HasProperty("_Color")) mBoat.SetColor("_Color", new Color(0.90f, 0.91f, 0.90f, 1f));
            mBoat.SetFloat("_Metallic", 0f);
            mBoat.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(mBoat);

            var mSpoon = AssetDatabase.LoadAssetAtPath<Material>(pSpoon);
            if (mSpoon == null) { mSpoon = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mSpoon, pSpoon); }
            mSpoon.SetColor("_BaseColor", new Color(0.58f, 0.61f, 0.64f, 1f));
            if (mSpoon.HasProperty("_Color")) mSpoon.SetColor("_Color", new Color(0.58f, 0.61f, 0.64f, 1f));
            mSpoon.SetFloat("_Metallic", 0.35f);
            mSpoon.SetFloat("_Smoothness", 0.30f);
            EditorUtility.SetDirty(mSpoon);
            AssetDatabase.SaveAssets();

            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name == "#collider_set") { r.enabled = false; L("  disabled collider renderer"); continue; }
                if (r.name == "WeighingBoat") { var ms = r.sharedMaterials; ms[0] = mBoat; r.sharedMaterials = ms; }
                else if (r.name == "Spatula_Spoon")
                {
                    var ms = r.sharedMaterials; ms[0] = mSpoon; r.sharedMaterials = ms;
                    var sp = r.transform.position; sp.y = 0.9005f; r.transform.position = sp;
                }
                L("  " + r.name + " c=" + r.bounds.center.ToString("F3") + " s=" + r.bounds.size.ToString("F3")
                    + " mat=" + (r.sharedMaterials.Length > 0 && r.sharedMaterials[0] != null ? r.sharedMaterials[0].name : "null"));
            }
            Save();
            L("SAVED");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[365] done -> " + LOG);
    }

    // ================= 366 称量舟+药匙特写诊断 =================
    [MenuItem("Tools/Art/BSL2/366 Spoon Close Shot")]
    static void SpoonClose()
    {
        sb.Length = 0;
        L("== 366 spoon close " + DateTime.Now.ToString("s"));
        try
        {
            var sp = FindMR("Spatula_Spoon");
            var bt = FindMR("WeighingBoat");
            if (sp != null)
            {
                L("  spatula pos=" + sp.transform.position.ToString("F4") + " rot=" + sp.transform.eulerAngles.ToString("F1")
                    + " scale=" + sp.transform.lossyScale.ToString("F3") + " b=" + sp.bounds.center.ToString("F4") + " s=" + sp.bounds.size.ToString("F4"));
                var mf = sp.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var vs = mf.sharedMesh.vertices;
                    float minx=99,maxx=-99,minz=99,maxz=-99;
                    foreach (var v in vs) { minx=Mathf.Min(minx,v.x); maxx=Mathf.Max(maxx,v.x); minz=Mathf.Min(minz,v.z); maxz=Mathf.Max(maxz,v.z); }
                    L("  mesh local x=[" + F(minx) + "," + F(maxx) + "] z=[" + F(minz) + "," + F(maxz) + "] verts=" + vs.Length);
                }
                DumpMat(sp.sharedMaterials[0], "  MAT ");
            }
            if (bt != null) L("  boat b=" + bt.bounds.center.ToString("F4") + " s=" + bt.bounds.size.ToString("F4"));
            // 俯视斜角特写，与用户示意图视角一致（称量舟左、药匙右）
            Shot("spoon_close", new Vector3(-1.12f, 1.06f, -0.05f), new Vector3(-1.12f, 0.90f, -0.4513f), 34f, true);
            L("  SHOT spoon_close");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[366] done -> " + LOG);
    }

    // ================= 367 药匙横放到称量舟右侧 + 去自发光 =================
    [MenuItem("Tools/Art/BSL2/367 Place Spoon Beside Boat")]
    static void PlaceSpoon()
    {
        sb.Length = 0;
        L("== 367 place spoon beside boat " + DateTime.Now.ToString("s"));
        try
        {
            var grp = GameObject.Find("Group_培养基配制台");
            var root = grp != null ? grp.transform.Find("G01_WeighingBoat_and_Spatula") : null;
            var sp = FindMR("Spatula_Spoon");
            var bt = FindMR("WeighingBoat");
            if (root == null || sp == null || bt == null) { L("ERR missing objects"); Flush(); return; }

            Vector3 boatTarget = new Vector3(-1.105f, 0.906f, -0.4513f);
            root.position += boatTarget - bt.bounds.center;
            L("  root rot=" + root.eulerAngles.ToString("F1") + " pos=" + root.position.ToString("F4"));

            // 直接设置世界朝向：长轴沿 X、圆头(局部 -X)朝右、厚度沿 +Y；局部 Y 加宽 1.8 倍让远机位可见
            sp.transform.rotation = Quaternion.Euler(-90f, 0f, 180f);
            sp.transform.localScale = new Vector3(1f, 1.8f, 1f);
            Vector3 targetCenter = bt.bounds.center + new Vector3(0.04f + 0.015f + 0.0675f, -0.0049f, 0f);
            sp.transform.position += targetCenter - sp.bounds.center;
            L("  boat c=" + bt.bounds.center.ToString("F4") + " s=" + bt.bounds.size.ToString("F4"));
            L("  spoon c=" + sp.bounds.center.ToString("F4") + " s=" + sp.bounds.size.ToString("F4"));

            // 去掉 URP Lit 默认白自发光（_EmissionColor=白 + _EMISSION 会导致纯白过曝）
            string pBoat = "Assets/Scene/Test/Generated/M_G01_WeighingBoatWhite.mat";
            string pSpoon = "Assets/Scene/Test/Generated/M_G01_SpatulaMatteSteel.mat";
            string pPowder = "Assets/Scene/Test/Generated/M_G01_AgarosePowder.mat";
            var mBoat = AssetDatabase.LoadAssetAtPath<Material>(pBoat);
            var mSpoon = AssetDatabase.LoadAssetAtPath<Material>(pSpoon);
            if (mBoat != null)
            {
                mBoat.SetColor("_BaseColor", new Color(0.98f, 0.98f, 0.96f, 1f));
                if (mBoat.HasProperty("_Color")) mBoat.SetColor("_Color", new Color(0.98f, 0.98f, 0.96f, 1f));
                mBoat.SetColor("_EmissionColor", new Color(0.04f, 0.04f, 0.04f, 1f));
                mBoat.SetFloat("_Metallic", 0f);
                mBoat.SetFloat("_Smoothness", 0.30f);
                EditorUtility.SetDirty(mBoat);
                L("  boat fixed");
            }
            if (mSpoon != null)
            {
                mSpoon.SetColor("_BaseColor", new Color(0.97f, 0.98f, 0.99f, 1f));
                if (mSpoon.HasProperty("_Color")) mSpoon.SetColor("_Color", new Color(0.97f, 0.98f, 0.99f, 1f));
                mSpoon.SetColor("_EmissionColor", new Color(0.03f, 0.03f, 0.03f, 1f));
                mSpoon.SetFloat("_Metallic", 0.12f);
                mSpoon.SetFloat("_Smoothness", 0.45f);
                EditorUtility.SetDirty(mSpoon);
                L("  spoon fixed");
            }
            // 给柄末端补椭圆勺头（原 FBX 药匙末端只有圆角、无勺头，远机位看不清）
            if (mSpoon != null)
            {
                var oldBowl = sp.transform.Find("Spatula_Bowl");
                if (oldBowl != null) UnityEngine.Object.DestroyImmediate(oldBowl.gameObject);
                var bowl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bowl.name = "Spatula_Bowl";
                bowl.transform.SetParent(sp.transform, false);
                bowl.transform.localPosition = new Vector3(-0.178f, 0f, 0.0018f);
                bowl.transform.localScale = new Vector3(0.036f, 0.018f, 0.0035f);
                var br = bowl.GetComponent<MeshRenderer>();
                br.sharedMaterials = new Material[] { mSpoon };
                br.lightmapIndex = -1;
                br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var col = bowl.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                L("  bowl c=" + br.bounds.center.ToString("F4") + " s=" + br.bounds.size.ToString("F4"));
            }
            // 琼脂粉独占象牙白哑光材质，避免默认白自发光变成发光圆点
            var powder = FindMR("WeighingBoat_Agarose_1g");
            if (powder != null && mBoat != null)
            {
                var mp = AssetDatabase.LoadAssetAtPath<Material>(pPowder);
                if (mp == null) { mp = new Material(mBoat); AssetDatabase.CreateAsset(mp, pPowder); }
                mp.SetColor("_BaseColor", new Color(0.93f, 0.91f, 0.85f, 1f));
                if (mp.HasProperty("_Color")) mp.SetColor("_Color", new Color(0.93f, 0.91f, 0.85f, 1f));
                mp.SetColor("_EmissionColor", Color.black);
                mp.DisableKeyword("_EMISSION");
                mp.SetFloat("_Metallic", 0f);
                mp.SetFloat("_Smoothness", 0.05f);
                EditorUtility.SetDirty(mp);
                var arr = powder.sharedMaterials; arr[0] = mp; powder.sharedMaterials = arr;
                L("  powder mat=" + mp.name);
            }
            AssetDatabase.SaveAssets();
            Save();
            L("SAVED");
            Shot("spoon_fixed", new Vector3(-1.12f, 1.06f, -0.90f), new Vector3(-1.12f, 0.90f, -0.4513f), 34f, true);
            Shot("bench_spoon_fixed", new Vector3(-0.85f, 1.42f, -1.95f), new Vector3(-0.80f, 0.94f, -0.52f), 55f, true);
            L("  SHOT spoon_fixed / bench_spoon_fixed");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[367] done -> " + LOG);
    }
}
