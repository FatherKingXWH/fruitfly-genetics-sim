using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class Bsl2ObsProps369
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_obsprops369.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8); }

    const string SRC_DISH = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/out_free_starter/deliverable/GMP_Lab_Starter/SettlePlate_90mm_TSA_Open.fbx";
    const string DST_DISH = "Assets/Scene/Test/Models/GMP_Lab_Starter/SettlePlate_90mm_TSA_Open.fbx";
    const string SRC_TWEEZ = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/out_free_starter/deliverable/Realistic_Tweezers/Tweezers_med.obj";
    const string DST_TWEEZ = "Assets/Scene/Test/Models/Realistic_Tweezers/Tweezers_med.obj";

    [MenuItem("Tools/Art/BSL2/369 Import Observation Dish Tweezers")]
    static void Run()
    {
        sb.Length = 0;
        L("== 369 import observation dish + tweezers " + DateTime.Now.ToString("s"));
        try
        {
            DumpAnchors();
            ImportOne(SRC_DISH, DST_DISH, "Obs_PetriDish");
            ImportOne(SRC_TWEEZ, DST_TWEEZ, "Obs_Tweezers");
            AssetDatabase.SaveAssets();
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[369] done -> " + LOG);
    }

    static void DumpAnchors()
    {
        L("-- anchors --");
        string[] paths = {
            "Group_观察台",
            "Group_观察台/样本瓶",
            "Group_观察台/样本瓶/E34_MediaBottle/E34_MediaBottle_Glass",
            "Lab_BSL2_Model/Visual/E36_Microscope_Upright_Routine/E36_Microscope"
        };
        foreach (var p in paths)
        {
            var go = GameObject.Find(p);
            if (go == null) { L("  MISSING " + p); continue; }
            L("  " + p + " pos=" + go.transform.position.ToString("F4") + " rot=" + go.transform.eulerAngles.ToString("F2"));
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                L("    MR " + r.name + " c=" + r.bounds.center.ToString("F4") + " s=" + r.bounds.size.ToString("F4") + " active=" + r.gameObject.activeInHierarchy);
        }
        // 找观察台台面：包含样本瓶下方 y≈0.9 的大平面
        L("-- bench candidates --");
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>())
        {
            if (!r.gameObject.activeInHierarchy) continue;
            var b = r.bounds;
            if (b.size.x > 0.8f && b.size.z > 0.5f && b.size.y < 0.15f &&
                b.center.y > 0.75f && b.center.y < 1.05f &&
                b.min.x < -5.95f && b.max.x > -5.95f && b.min.z < -0.39f && b.max.z > -0.39f)
            {
                L("  " + GetPath(r.transform) + " c=" + b.center.ToString("F4") + " s=" + b.size.ToString("F4"));
            }
        }
    }

    static void ImportOne(string src, string dst, string instName)
    {
        L("-- import " + instName + " --");
        if (!File.Exists(src)) { L("  ERR missing src: " + src); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(dst));
        File.Copy(src, dst, true);
        AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(dst);
        L("  asset root=" + (root == null ? "null" : root.name));
        if (root == null)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(dst))
                L("  loaded: " + o.GetType().Name + " " + o.name);
            return;
        }
        var grp = GameObject.Find("Group_观察台");
        var old = grp.transform.Find(instName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(root);
        inst.name = instName;
        inst.transform.SetParent(grp.transform, false);
        inst.transform.localPosition = new Vector3(-3.1f, 1.2f, 0.5f);
        foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
        {
            r.lightmapIndex = -1;
            r.lightmapScaleOffset = new Vector4(1, 1, 0, 0);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            L("  MR " + GetPath(r.transform) + " c=" + r.bounds.center.ToString("F4") + " s=" + r.bounds.size.ToString("F4"));
            foreach (var m in r.sharedMaterials)
                L("    mat=" + (m == null ? "null" : m.name) + " shader=" + (m == null ? "-" : m.shader.name));
        }
    }

    static string GetPath(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    // ================= 374 摆放培养皿与镊子到观察台 =================
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/obsprops_20261229";
    const string P_GLASS_SRC = "Assets/Scene/Test/Generated/M_Bsl2Beaker_Visible.mat";
    const string P_STEEL_SRC = "Assets/Scene/Test/Generated/M_G01_SpatulaMatteSteel.mat";
    const string P_DISH_MAT = "Assets/Scene/Test/Generated/M_Obs_PlateClear.mat";
    const string P_TWEEZ_MAT = "Assets/Scene/Test/Generated/M_Obs_TweezersSteel.mat";

    [MenuItem("Tools/Art/BSL2/374 Place Observation Dish And Tweezers")]
    static void Place()
    {
        sb.Length = 0;
        L("== 374 place observation dish + tweezers " + DateTime.Now.ToString("s"));
        try
        {
            var grp = GameObject.Find("Group_观察台");
            var dishGo = grp.transform.Find("Obs_PetriDish");
            var tweeGo = grp.transform.Find("Obs_Tweezers");
            if (dishGo == null || tweeGo == null) throw new Exception("369 import not found");

            // 独占材质：浅盘透明可见、镊子亮银哑光
            var mGlassSrc = AssetDatabase.LoadAssetAtPath<Material>(P_GLASS_SRC);
            var mSteelSrc = AssetDatabase.LoadAssetAtPath<Material>(P_STEEL_SRC);
            var mDish = AssetDatabase.LoadAssetAtPath<Material>(P_DISH_MAT);
            if (mDish == null) { mDish = new Material(mGlassSrc); AssetDatabase.CreateAsset(mDish, P_DISH_MAT); }
            mDish.SetColor("_Tint", new Color(0.92f, 0.95f, 0.97f, 0.22f));
            mDish.SetFloat("_EdgeOpacity", 0.48f);
            mDish.SetFloat("_TintBrightness", 1.35f);
            mDish.SetFloat("_FresnelPower", 3.0f);
            EditorUtility.SetDirty(mDish);

            var mTwee = AssetDatabase.LoadAssetAtPath<Material>(P_TWEEZ_MAT);
            if (mTwee == null) { mTwee = new Material(mSteelSrc); AssetDatabase.CreateAsset(mTwee, P_TWEEZ_MAT); }
            mTwee.SetColor("_BaseColor", new Color(0.86f, 0.88f, 0.91f, 1f));
            if (mTwee.HasProperty("_Color")) mTwee.SetColor("_Color", new Color(0.86f, 0.88f, 0.91f, 1f));
            mTwee.SetColor("_EmissionColor", Color.black);
            mTwee.DisableKeyword("_EMISSION");
            mTwee.SetFloat("_Metallic", 0.55f);
            mTwee.SetFloat("_Smoothness", 0.45f);
            EditorUtility.SetDirty(mTwee);
            AssetDatabase.SaveAssets();

            // 培养皿：只保留 PlateBase 浅盘，禁用琼脂、盖和碰撞体
            foreach (var r in dishGo.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool keep = r.name == "PlateBase";
                r.gameObject.SetActive(keep);
                if (!keep) continue;
                r.sharedMaterials = new Material[] { mDish };
                r.lightmapIndex = -1;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            dishGo.transform.localRotation = Quaternion.identity;
            dishGo.transform.localScale = Vector3.one * 1.80f;
            // 目标：显微镜(z=-1.24) 与 样本瓶(z=-0.39) 之间，靠近瓶子左侧
            PlaceAt(dishGo.transform, new Vector3(-5.950f, 0.9005f, -0.790f));

            // 镊子：保留 default 网格，亮银哑光，斜向放在盘子与瓶子之间
            foreach (var r in tweeGo.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool keep = r.name == "default";
                r.gameObject.SetActive(keep);
                if (!keep) continue;
                r.sharedMaterials = new Material[] { mTwee };
                r.lightmapIndex = -1;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            tweeGo.transform.localRotation = Quaternion.Euler(0f, -14f, 0f);
            tweeGo.transform.localScale = Vector3.one * 1.25f;
            PlaceAt(tweeGo.transform, new Vector3(-5.925f, 0.9005f, -0.575f));

            foreach (var go in new[] { dishGo, tweeGo })
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.gameObject.activeInHierarchy)
                        L("  " + GetPath(r.transform) + " c=" + r.bounds.center.ToString("F4") + " s=" + r.bounds.size.ToString("F4"));

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("obs_user", null, 1600, 1000);
            Shot("obs_close", (Vector3?)new Vector3(-5.00f, 1.45f, -1.45f), 1600, 1000);
            L("  SHOT obs_user / obs_close");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[374] done -> " + LOG);
    }

    static void FitBounds(Transform t, Vector3 targetSize)
    {
        t.localScale = Vector3.one;
        var rs = t.GetComponentsInChildren<MeshRenderer>(true);
        Bounds b = new Bounds();
        bool init = false;
        foreach (var r in rs)
        {
            if (!r.gameObject.activeInHierarchy) continue;
            if (!init) { b = r.bounds; init = true; }
            else b.Encapsulate(r.bounds);
        }
        if (!init || b.size.x < 1e-6f || b.size.y < 1e-6f || b.size.z < 1e-6f) return;
        var s = t.localScale;
        s.x *= targetSize.x / b.size.x;
        s.y *= targetSize.y / b.size.y;
        s.z *= targetSize.z / b.size.z;
        t.localScale = s;
    }

    static void PlaceAt(Transform t, Vector3 worldBottomCenter)
    {
        MeshRenderer mr = null;
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            if (r.gameObject.activeInHierarchy) { mr = r; break; }
        if (mr == null) return;
        var b = mr.bounds;
        t.position += new Vector3(worldBottomCenter.x - b.center.x, worldBottomCenter.y - b.min.y, worldBottomCenter.z - b.center.z);
    }

    static void Shot(string name, Vector3? forcedPos, int w, int h)
    {
        Directory.CreateDirectory(OUT);
        var sv = SceneView.lastActiveSceneView;
        Vector3 pos; Quaternion rot; float fov;
        if (!forcedPos.HasValue && sv != null && sv.camera != null)
        {
            pos = sv.camera.transform.position;
            rot = sv.camera.transform.rotation;
            fov = sv.camera.fieldOfView;
        }
        else
        {
            pos = forcedPos.Value;
            rot = Quaternion.LookRotation((new Vector3(-5.92f, 0.93f, -0.80f) - pos).normalized, Vector3.up);
            fov = 42f;
        }
        var go = new GameObject("__f374cam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 80f;
            cam.transform.position = pos; cam.transform.rotation = rot;
            var src = Camera.main;
            var sd = src != null ? src.GetComponent<UniversalAdditionalCameraData>() : null;
            var dd = go.AddComponent<UniversalAdditionalCameraData>();
            if (sd != null) { dd.renderShadows = sd.renderShadows; dd.antialiasing = sd.antialiasing; dd.antialiasingQuality = sd.antialiasingQuality; }
            dd.renderPostProcessing = true;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex); rt.Release();
            L("  SHOT " + name + " cam=" + pos.ToString("F3"));
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    // ================= 375 导入麻醉瓶 / 棉塞 / 滴管 =================
    const string SRC_JAR = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/out/_selfmade_draft/M07_CultureBottle.fbx";
    const string DST_JAR = "Assets/Scene/Test/Models/SelfMade_Draft/M07_CultureBottle.fbx";
    const string SRC_PLUG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/out/_selfmade_draft/M07_Plug.fbx";
    const string DST_PLUG = "Assets/Scene/Test/Models/SelfMade_Draft/M07_Plug.fbx";
    const string SRC_DROP = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/raw/oga_lab/extract/Lab Assets/FBX/All/bottle_dropper.fbx";
    const string DST_DROP = "Assets/Scene/Test/Models/OGA_LabAssets/bottle_dropper.fbx";

    [MenuItem("Tools/Art/BSL2/375 Import Anesthesia Jar Plug Dropper")]
    static void ImportAnesthesia()
    {
        sb.Length = 0;
        L("== 375 import anesthesia props " + DateTime.Now.ToString("s"));
        try
        {
            ImportOne(SRC_JAR, DST_JAR, "Obs_AnesthesiaBottle");
            ImportOne(SRC_PLUG, DST_PLUG, "Obs_CottonPlug");
            ImportOne(SRC_DROP, DST_DROP, "Obs_Dropper");
            AssetDatabase.SaveAssets();
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[375] done -> " + LOG);
    }

    // ================= 376 组装果蝇麻醉工位 =================
    const string P_LIT = "Assets/Scene/Test/Generated/M_Obs_Lit.mat";

    static Material MakeLit(string path, Color col, float metal, float smooth)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>(P_STEEL_SRC);
            m = new Material(src);
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        m.SetColor("_EmissionColor", Color.black);
        m.DisableKeyword("_EMISSION");
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MakeGlass(string path, float alpha, float edge, float bright)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>(P_GLASS_SRC);
            m = new Material(src);
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_Tint", new Color(0.93f, 0.96f, 0.98f, alpha));
        m.SetFloat("_EdgeOpacity", edge);
        m.SetFloat("_TintBrightness", bright);
        m.SetFloat("_FresnelPower", 2.8f);
        EditorUtility.SetDirty(m);
        return m;
    }

    [MenuItem("Tools/Art/BSL2/376 Build Anesthesia Station")]
    static void BuildAnesthesia()
    {
        sb.Length = 0;
        L("== 376 build anesthesia station " + DateTime.Now.ToString("s"));
        try
        {
            var grp = GameObject.Find("Group_观察台");
            var jar = grp.transform.Find("Obs_AnesthesiaBottle");
            var plug = grp.transform.Find("Obs_CottonPlug");
            var drop = grp.transform.Find("Obs_Dropper");
            var dish = grp.transform.Find("Obs_PetriDish");
            if (jar == null || plug == null || drop == null || dish == null)
                throw new Exception("375/369 import not found");

            // 移除上一轮误认为镊子的对象
            var twee = grp.transform.Find("Obs_Tweezers");
            if (twee != null) UnityEngine.Object.DestroyImmediate(twee.gameObject);

            var mJarGlass = MakeGlass("Assets/Scene/Test/Generated/M_Obs_AnesthesiaGlass.mat", 0.25f, 0.58f, 1.45f);
            var mDropGlass = MakeGlass("Assets/Scene/Test/Generated/M_Obs_DropperGlass.mat", 0.30f, 0.62f, 1.50f);
            var mAgar = MakeLit("Assets/Scene/Test/Generated/M_Obs_AgarMedium.mat", new Color(0.80f, 0.76f, 0.60f, 1f), 0f, 0.06f);
            var mCotton = MakeLit("Assets/Scene/Test/Generated/M_Obs_CottonPlug.mat", new Color(0.94f, 0.92f, 0.87f, 1f), 0f, 0.08f);
            var mBulb = MakeLit("Assets/Scene/Test/Generated/M_Obs_DropperBulb.mat", new Color(0.09f, 0.09f, 0.10f, 1f), 0f, 0.22f);
            AssetDatabase.SaveAssets();

            // 麻醉瓶：自建模单位是 cm，缩放为直径 0.156m / 高约 0.187m
            foreach (var r in jar.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool isBody = r.name == "Bottle_Body";
                r.gameObject.SetActive(isBody || r.name == "Bottle_Medium");
                r.sharedMaterials = new Material[] { isBody ? mJarGlass : mAgar };
                r.lightmapIndex = -1;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            jar.localRotation = Quaternion.identity;
            jar.localScale = new Vector3(0.0026f, 0.0018f, 0.0026f);
            PlaceAt(jar.transform, new Vector3(-5.950f, 0.9005f, -0.960f));
            var bodyMR = jar.transform.Find("Bottle_Body").GetComponent<MeshRenderer>();
            float jarTop = bodyMR.bounds.max.y;
            L("  jar top=" + jarTop.ToString("F4") + " s=" + bodyMR.bounds.size.ToString("F4"));

            // 棉塞：扣在麻醉瓶口，略嵌入 2cm
            foreach (var r in plug.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.sharedMaterials = new Material[] { mCotton };
                r.lightmapIndex = -1;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            plug.localRotation = Quaternion.identity;
            FitBounds(plug.transform, new Vector3(0.100f, 0.065f, 0.095f));
            PlaceAt(plug.transform, new Vector3(bodyMR.bounds.center.x, jarTop - 0.020f, bodyMR.bounds.center.z));

            // 滴管：黑色胶头 + 玻璃尖管，斜立于麻醉瓶与乙醚试剂瓶之间
            foreach (var r in drop.GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++)
                    ms[i] = r.sharedMaterials[i] != null && r.sharedMaterials[i].name.Contains("Solid - 25%") ? mDropGlass : mBulb;
                r.sharedMaterials = ms;
                r.lightmapIndex = -1;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                L("  drop MR " + r.name + " slots=" + ms.Length);
            }
            FitBounds(drop.transform, new Vector3(0.023f, 0.145f, 0.023f));
            drop.localRotation = Quaternion.Euler(0f, 0f, -32f);
            PlaceAt(drop.transform, new Vector3(-5.925f, 0.9005f, -0.680f));

            // 载物皿：移到乙醚试剂瓶右侧，提高边缘可见度
            var mDish = AssetDatabase.LoadAssetAtPath<Material>(P_DISH_MAT);
            if (mDish != null) { mDish.SetFloat("_EdgeOpacity", 0.62f); mDish.SetColor("_Tint", new Color(0.93f, 0.96f, 0.98f, 0.28f)); EditorUtility.SetDirty(mDish); AssetDatabase.SaveAssets(); }
            dish.localRotation = Quaternion.identity;
            PlaceAt(dish.transform, new Vector3(-5.950f, 0.9005f, -0.110f));

            foreach (var go in new[] { jar, plug, drop, dish })
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.gameObject.activeInHierarchy)
                        L("  " + GetPath(r.transform) + " c=" + r.bounds.center.ToString("F4") + " s=" + r.bounds.size.ToString("F4"));

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("anesthesia_user", null, 1600, 1000);
            Shot("anesthesia_close", (Vector3?)new Vector3(-4.85f, 1.42f, -1.35f), 1600, 1000);
            L("  SHOT anesthesia_user / anesthesia_close");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[376] done -> " + LOG);
    }

    // ================= 377 精修麻醉工位 + 导入果蝇 =================
    const string SRC_FLY = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/fruitfly_models/out/Fly_crowd_female_red_long_ebony.fbx";
    const string DST_FLY = "Assets/Scene/Test/Models/FlyBody/Fly_crowd_female_red_long_ebony.fbx";

    [MenuItem("Tools/Art/BSL2/377 Refine Anesthesia And Import Flies")]
    static void RefineAnesthesia()
    {
        sb.Length = 0;
        L("== 377 refine anesthesia " + DateTime.Now.ToString("s"));
        try
        {
            var grp = GameObject.Find("Group_观察台");
            var plug = grp.transform.Find("Obs_CottonPlug");
            var drop = grp.transform.Find("Obs_Dropper");
            var dish = grp.transform.Find("Obs_PetriDish");
            var jar = grp.transform.Find("Obs_AnesthesiaBottle");

            // 棉塞更白更哑光，像脱脂棉塞
            var mCotton = MakeLit("Assets/Scene/Test/Generated/M_Obs_CottonPlug.mat", new Color(0.98f, 0.97f, 0.94f, 1f), 0f, 0.03f);

            // 滴管玻璃管改为磨砂浅白 Lit，深色台面上清晰可见
            var mTube = MakeLit("Assets/Scene/Test/Generated/M_Obs_DropperTube.mat", new Color(0.92f, 0.94f, 0.96f, 1f), 0f, 0.28f);
            foreach (var r in drop.GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++)
                    ms[i] = r.sharedMaterials[i] != null && r.sharedMaterials[i].name.Contains("Solid - 25%") ? mTube : r.sharedMaterials[i];
                r.sharedMaterials = ms;
            }
            AssetDatabase.SaveAssets();

            // 滴管平放斜躺：胶头朝左上、玻璃尖朝右下，完整贴台面
            drop.localRotation = Quaternion.identity;
            FitBounds(drop.transform, new Vector3(0.023f, 0.145f, 0.023f));
            drop.localRotation = Quaternion.Euler(90f, -22f, 0f);
            PlaceAt(drop.transform, new Vector3(-5.925f, 0.9005f, -0.640f));

            // 载物皿与乙醚试剂瓶拉开距离，置于最右
            dish.localRotation = Quaternion.identity;
            PlaceAt(dish.transform, new Vector3(-5.950f, 0.9005f, 0.050f));

            // 导入 FlyBody 果蝇模型，先 dump 结构
            ImportOne(SRC_FLY, DST_FLY, "Obs_Flies");

            foreach (var go in new[] { plug, drop, dish, jar })
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.gameObject.activeInHierarchy)
                        L("  " + GetPath(r.transform) + " c=" + r.bounds.center.ToString("F4") + " s=" + r.bounds.size.ToString("F4"));

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("anesthesia2_user", null, 1600, 1000);
            Shot("anesthesia2_close", (Vector3?)new Vector3(-4.85f, 1.42f, -1.35f), 1600, 1000);
            L("  SHOT anesthesia2_user / anesthesia2_close");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[377] done -> " + LOG);
    }

    // ================= 378 收尾：滴管玻璃管、棉塞对齐、瓶内果蝇 =================
    static Bounds UnionBounds(Transform t)
    {
        Bounds b = new Bounds();
        bool init = false;
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!r.gameObject.activeInHierarchy) continue;
            if (!init) { b = r.bounds; init = true; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }

    static void StripExtraComponents(GameObject go)
    {
        // URP 附加数据依赖主组件，必须先删附加数据再删 Camera / Light
        var urp = new System.Collections.Generic.List<Component>();
        foreach (var c in go.GetComponentsInChildren<Component>(true))
            if (c != null && (c is UniversalAdditionalCameraData || c is UniversalAdditionalLightData))
                urp.Add(c);
        foreach (var c in urp) UnityEngine.Object.DestroyImmediate(c);
        var bad = new System.Collections.Generic.List<Component>();
        foreach (var c in go.GetComponentsInChildren<Component>(true))
            if (c != null && (c is Camera || c is Light || c is AudioListener || c is Collider))
                bad.Add(c);
        foreach (var c in bad) UnityEngine.Object.DestroyImmediate(c);
        // 删除 FBX 附带但已清空的 Camera / Light 空节点
        var nodes = new System.Collections.Generic.List<GameObject>();
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            if (t != go.transform && (t.name == "Camera" || t.name == "Light") && t.GetComponent<MeshRenderer>() == null)
                nodes.Add(t.gameObject);
        foreach (var n in nodes) UnityEngine.Object.DestroyImmediate(n);
    }

    [MenuItem("Tools/Art/BSL2/378 Finalize Anesthesia Station")]
    static void FinalizeAnesthesia()
    {
        sb.Length = 0;
        L("== 378 finalize anesthesia " + DateTime.Now.ToString("s"));
        try
        {
            var grp = GameObject.Find("Group_观察台");
            var jar = grp.transform.Find("Obs_AnesthesiaBottle");
            var plug = grp.transform.Find("Obs_CottonPlug");
            var drop = grp.transform.Find("Obs_Dropper");
            var flies = grp.transform.Find("Obs_Flies");
            var medium = jar.transform.Find("Bottle_Medium").GetComponent<MeshRenderer>();
            var jarTop = jar.transform.Find("Bottle_Body").GetComponent<MeshRenderer>().bounds.max.y;

            var mTube = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/M_Obs_DropperTube.mat");
            var mBulb = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/M_Obs_DropperBulb.mat");
            var mCotton = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/M_Obs_CottonPlug.mat");
            if (mTube != null) { mTube.SetColor("_BaseColor", new Color(0.96f, 0.97f, 0.98f, 1f)); mTube.SetFloat("_Smoothness", 0.40f); EditorUtility.SetDirty(mTube); }
            if (mCotton != null)
            {
                mCotton.SetColor("_BaseColor", new Color(0.98f, 0.96f, 0.92f, 1f));
                mCotton.SetColor("_EmissionColor", new Color(0.16f, 0.15f, 0.13f, 1f));
                mCotton.EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(mCotton);
            }
            foreach (var r in plug.GetComponentsInChildren<MeshRenderer>(true))
                r.sharedMaterials = new Material[] { mCotton };
            AssetDatabase.SaveAssets();
            foreach (var r in drop.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.sharedMaterials = new Material[] { mTube, mBulb };
                r.lightmapIndex = -1;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                    L("  drop slot" + i + "=" + (r.sharedMaterials[i] == null ? "null" : r.sharedMaterials[i].name));
            }
            drop.localRotation = Quaternion.identity;
            FitBounds(drop.transform, new Vector3(0.028f, 0.175f, 0.028f));
            drop.localRotation = Quaternion.Euler(90f, -22f, 0f);
            PlaceAt(drop.transform, new Vector3(-5.925f, 0.9005f, -0.640f));
            L("  drop bounds=" + UnionBounds(drop).center.ToString("F4") + " s=" + UnionBounds(drop).size.ToString("F4"));

            // 棉塞精确扣在瓶口中心，底部嵌入瓶口 1.5cm
            plug.localRotation = Quaternion.identity;
            FitBounds(plug.transform, new Vector3(0.095f, 0.055f, 0.095f));
            var pb = UnionBounds(plug.transform);
            plug.transform.position += new Vector3(
                medium.bounds.center.x - pb.center.x,
                (jarTop - 0.015f) - pb.min.y,
                medium.bounds.center.z - pb.center.z);
            L("  plug bounds=" + UnionBounds(plug).center.ToString("F4") + " s=" + UnionBounds(plug).size.ToString("F4"));

            // 清理历史重复果蝇
            var toDelete = new System.Collections.Generic.List<GameObject>();
            foreach (Transform ch in grp.transform)
                if (ch.name.StartsWith("Obs_Fly_")) toDelete.Add(ch.gameObject);
            foreach (var dgo in toDelete) UnityEngine.Object.DestroyImmediate(dgo);

            // 麻醉瓶内 3 只果蝇（真实尺寸约 3~4mm），躺在培养基表面
            StripExtraComponents(flies.gameObject);
            foreach (var f in flies.GetComponentsInChildren<MeshRenderer>(true))
            {
                f.lightmapIndex = -1;
                f.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var flyPositions = new[] {
                new Vector3(-5.970f, 0f, -0.985f),
                new Vector3(-5.930f, 0f, -0.940f),
                new Vector3(-5.975f, 0f, -0.925f)
            };
            var flyAngles = new[] { 25f, 140f, 260f };
            for (int i = 0; i < 3; i++)
            {
                var go = i == 0 ? flies.gameObject : UnityEngine.Object.Instantiate(flies.gameObject);
                if (i > 0) { go.name = "Obs_Fly_" + (i + 1); go.transform.SetParent(grp.transform, false); }
                StripExtraComponents(go);
                var tr = go.transform;
                tr.localRotation = Quaternion.identity;
                FitBounds(tr, new Vector3(0.0050f, 0.0030f, 0.0036f));
                tr.localRotation = Quaternion.Euler(0f, flyAngles[i], 0f);
                var b = UnionBounds(tr);
                tr.position += new Vector3(flyPositions[i].x - b.center.x,
                    medium.bounds.max.y - b.min.y, flyPositions[i].z - b.center.z);
                L("  fly" + (i + 1) + " c=" + UnionBounds(tr).center.ToString("F4") + " s=" + UnionBounds(tr).size.ToString("F4"));
            }

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("anesthesia3_user", null, 1600, 1000);
            Shot("anesthesia3_close", (Vector3?)new Vector3(-4.85f, 1.42f, -1.35f), 1600, 1000);
            L("  SHOT anesthesia3_user / anesthesia3_close");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[378] done -> " + LOG);
    }
}
